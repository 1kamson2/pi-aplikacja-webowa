namespace Core.Histogram;

using System.Security.Cryptography;
using Core.History;
using Core.Singleton;
using Core.Utility;
using SixLabors.ImageSharp.Formats.Png;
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
    string Source,
    HistogramCounts HistogramCounts
);

public class HistogramSingleton : Singleton<HistogramSingleton>, ISingletonStore<ImageMetadata>
{
    public ushort MaxEntries { get; } = ushort.MaxValue;
    private List<HistogramEntry> _entries = new();
    public HistogramModel Model = new HistogramModel();

    public HistogramSingleton()
    {
        Setup();
    }

    protected override void Setup()
    {
        List<ImageMetadata> imageMetadataBuffer = Model.ExecuteSelect("SelectAllHistograms");
        foreach (var imageMetadata in imageMetadataBuffer)
        {
            (HistogramEntry originalEntry, HistogramEntry encodedEntry) =
                FromImageMetadataToHistogramEntry(imageMetadata);
            _entries.Insert(0, originalEntry);
            _entries.Insert(0, encodedEntry);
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

    private (
        HistogramEntry OriginalImage,
        HistogramEntry EncryptedImage
    ) FromImageMetadataToHistogramEntry(ImageMetadata imageMetadata)
    {
        string originalFilename = imageMetadata.Filename;
        string encodedFilename = $"encoded-{imageMetadata.Filename}";

        string source = imageMetadata.Path;

        using var originalImg = ImageSharp.Load<Rgba32>(imageMetadata.FiledataBlob);
        using var encodedImg = ImageSharp.Load<Rgba32>(imageMetadata.FiledataEncryptedBlob);

        byte[] originalPixels = new byte[4 * originalImg.Width * originalImg.Height];
        byte[] encodedPixels = new byte[4 * encodedImg.Width * encodedImg.Height];

        originalImg.CopyPixelDataTo(originalPixels);
        encodedImg.CopyPixelDataTo(encodedPixels);

        HistogramCounts originalCounts = HistogramCounts.FromPixels(originalPixels);
        HistogramCounts encodedCounts = HistogramCounts.FromPixels(encodedPixels);

        string originalImageHash = imageMetadata.ImageHash;
        string encodedImageHash = UtilityFile.Uuid();
        return (
            new(originalImageHash, originalFilename, source, originalCounts),
            new(encodedImageHash, encodedFilename, source, encodedCounts)
        );
    }

    public bool Add(ImageMetadata entry)
    {
        lock (_lock)
        {
            (HistogramEntry originalEntry, HistogramEntry encodedEntry) =
                FromImageMetadataToHistogramEntry(entry);
            bool entryExists = _entries.Any(e => e.ImageHash == originalEntry.ImageHash);
            if (entryExists)
            {
                return false;
            }
            _entries.Insert(0, originalEntry);
            _entries.Insert(0, encodedEntry);
            Model.ExecuteInsert("InsertHistogram", entry);
        }
        return true;
    }

    public bool Remove(string hash)
    {
        lock (_lock)
        {
            HistogramEntry? target = _entries.FirstOrDefault(e => e.ImageHash == hash);
            if (target is null)
            {
                return false;
            }

            HistogramEntry originalEntry = target.Filename.StartsWith(
                "encoded-",
                StringComparison.Ordinal
            )
                ? _entries.FirstOrDefault(e =>
                    e.Source == target.Source && e.Filename == target.Filename["encoded-".Length..]
                ) ?? target
                : target;

            bool removed = Model.ExecuteDelete("DeleteHistogram", originalEntry.ImageHash);
            if (removed)
            {
                _entries.RemoveAll(e =>
                    e.ImageHash == originalEntry.ImageHash
                    || (
                        e.Source == originalEntry.Source
                        && e.Filename == $"encoded-{originalEntry.Filename}"
                    )
                );
            }
            return removed;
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
