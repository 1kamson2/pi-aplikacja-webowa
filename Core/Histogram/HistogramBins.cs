namespace Core.Histogram;

public static class HistogramBins
{
    public static int[] Group(int[] counts, int binCount)
    {
        if (counts.Length != 256)
        {
            throw new ArgumentException("Expected 256 intensity levels.", nameof(counts));
        }

        if (binCount <= 0 || counts.Length % binCount != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(binCount));
        }

        int width = counts.Length / binCount;
        int[] bins = new int[binCount];

        for (int i = 0; i < counts.Length; i++)
        {
            bins[i / width] += counts[i];
        }

        return bins;
    }
}
