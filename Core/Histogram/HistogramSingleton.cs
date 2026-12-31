namespace Core.Histogram;

using Core.History;
using Core.Singleton;
using Core.Utility;
using SixLabors.ImageSharp.PixelFormats;
using ImageSharp = SixLabors.ImageSharp.Image;

public struct HistogramCounts
{
    public int[] Red { get; set; } = new int[256];
    public int[] Green { get; set; } = new int[256];
    public int[] Blue { get; set; } = new int[256];
    public double Entropy { get; set; } = 0;

    public HistogramCounts() { }

    public HistogramCounts(int[] red, int[] green, int[] blue) =>
        (Red, Green, Blue) = (red, green, blue);

    public void EvaluateEntropy()
    {
        double sum = 0;
        foreach (var channel in new[] { Red, Green, Blue })
        {
            double total = channel.Sum();
            if (total == 0)
            {
                continue;
            }

            double h = 0;
            foreach (var count in channel)
            {
                if (count == 0)
                {
                    continue;
                }
                double p = count / total;
                h -= p * Math.Log2(p);
            }
            sum += h;
        }
        Entropy = sum / 3;
    }

    public static HistogramCounts FromPixels(byte[] pixels)
    {
        HistogramCounts instance = new HistogramCounts();
        for (int i = 0; i < pixels.Length; i += 4)
        {
            instance.Red[pixels[i]]++;
            instance.Green[pixels[i + 1]]++;
            instance.Blue[pixels[i + 2]]++;
        }
        instance.EvaluateEntropy();
        return instance;
    }
}

public record HistogramEntry(
    string ImageHash,
    string Filename,
    string? Source,
    HistogramCounts Original,
    HistogramCounts Result
)
{
    public static HistogramEntry FromImage(ImageMetadata image)
    {
        ArgumentException.ThrowIfNullOrEmpty(image.ImageHash);
        ArgumentNullException.ThrowIfNull(image.FiledataBlob);
        ArgumentNullException.ThrowIfNull(image.FiledataEncryptedBlob);
        return new(
            image.ImageHash,
            image.Filename ?? "Bez nazwy",
            image.Path,
            CountPixels(image.FiledataBlob),
            CountPixels(image.FiledataEncryptedBlob)
        );
    }

    private static HistogramCounts CountPixels(byte[] data)
    {
        using var image = ImageSharp.Load<Rgba32>(data);
        var counts = new HistogramCounts();
        image.ProcessPixelRows(rows =>
        {
            for (int y = 0; y < rows.Height; y++)
            {
                foreach (var pixel in rows.GetRowSpan(y))
                {
                    counts.Red[pixel.R]++;
                    counts.Green[pixel.G]++;
                    counts.Blue[pixel.B]++;
                }
            }
        });
        counts.EvaluateEntropy();
        return counts;
    }
}

public class HistogramSingleton : Singleton<HistogramSingleton>, ISingletonStore<ImageMetadata>
{
    public ushort MaxEntries { get; } = ushort.MaxValue;
    private readonly List<HistogramEntry> _entries = new();
    public HistogramModel Model = new HistogramModel();

    public HistogramSingleton()
    {
        Setup();
    }

    protected override void Setup()
    {
        foreach (var image in Model.ExecuteSelect("SelectAllHistograms"))
        {
            _entries.Add(HistogramEntry.FromImage(image));
        }
    }

    public IReadOnlyList<HistogramEntry> Entries
    {
        get
        {
            lock (_lock)
                return _entries.ToList();
        }
    }

    public bool Add(ImageMetadata entry)
    {
        lock (_lock)
        {
            if (_entries.Any(e => e.ImageHash == entry.ImageHash))
                return false;

            var pair = HistogramEntry.FromImage(entry);
            Model.ExecuteInsert("InsertHistogram", entry);
            _entries.Insert(0, pair);
            return true;
        }
    }

    public bool Remove(string hash)
    {
        lock (_lock)
        {
            int index = _entries.FindIndex(e => e.ImageHash == hash);
            if (index < 0 || !Model.ExecuteDelete("DeleteHistogram", hash))
                return false;

            _entries.RemoveAt(index);
            return true;
        }
    }

    public bool Clear()
    {
        lock (_lock)
        {
            Model.ExecuteDeleteAll();
            _entries.Clear();
        }
        return true;
    }
}
