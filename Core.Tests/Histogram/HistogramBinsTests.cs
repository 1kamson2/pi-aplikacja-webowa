using Core.Histogram;
using Xunit;

namespace Core.Tests.Histogram;

public class HistogramBinsTests
{
    [Fact]
    public void BoundaryValuesAreCorrectlyAssignedToBins()
    {
        int[] counts = new int[256];
        counts[0] = 2;
        counts[7] = 3;
        counts[8] = 4;
        counts[247] = 5;
        counts[248] = 6;
        counts[255] = 7;

        int[] bins = HistogramBins.Group(counts, 32);

        Assert.Equal(5, bins[0]);
        Assert.Equal(4, bins[1]);
        Assert.Equal(5, bins[30]);
        Assert.Equal(13, bins[31]);
    }

    [Theory]
    [InlineData(32)]
    [InlineData(64)]
    [InlineData(128)]
    [InlineData(256)]
    public void AssigningToBinsPreservesPixelCount(int binCount)
    {
        int[] counts = Enumerable.Range(0, 256).ToArray();
        int[] bins = HistogramBins.Group(counts, binCount);

        Assert.Equal(binCount, bins.Length);
        Assert.Equal(32640, bins.Sum());
        Assert.Equal(Enumerable.Range(0, 256), counts);
    }

    [Fact]
    public void FullResolutionKeepsEveryValueSeparate()
    {
        int[] counts = Enumerable.Range(0, 256).ToArray();
        Assert.Equal(counts, HistogramBins.Group(counts, 256));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(33)]
    public void InvalidBinCountIsRejected(int count) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => HistogramBins.Group(new int[256], count));
}
