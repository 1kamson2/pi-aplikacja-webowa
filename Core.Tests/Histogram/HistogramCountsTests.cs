using Core.Histogram;
using Xunit;

namespace Core.Tests.Histogram;

public class HistogramCountsTests
{
    [Fact]
    public void FromPixels_SingleColor_ReturnsZeroEntropy()
    {
        var histogram = HistogramCounts.FromPixels([255, 0, 0, 255, 255, 0, 0, 255]);

        Assert.Equal(0.0, histogram.Entropy, 10);
    }

    [Fact]
    public void FromPixels_UniformDistribution_ReturnsMaximumEntropy()
    {
        byte[] pixels = new byte[256 * 4];
        for (int i = 0; i < 256; i++)
        {
            pixels[i * 4] = (byte)i;
            pixels[i * 4 + 1] = (byte)i;
            pixels[i * 4 + 2] = (byte)i;
            pixels[i * 4 + 3] = 255;
        }

        var histogram = HistogramCounts.FromPixels(pixels);

        Assert.Equal(8.0, histogram.Entropy, 10);
    }

    [Fact]
    public void FromPixels_BlackAndWhite_ReturnsOneBitEntropy()
    {
        var histogram = HistogramCounts.FromPixels([0, 0, 0, 255, 255, 255, 255, 255]);

        Assert.Equal(1.0, histogram.Entropy, 10);
    }

    [Fact]
    public void FromPixels_EmptyArray_ReturnsZeroEntropyAndCounts()
    {
        var histogram = HistogramCounts.FromPixels([]);

        Assert.Equal(0.0, histogram.Entropy);
        Assert.Equal(0, histogram.Red.Sum());
        Assert.Equal(0, histogram.Green.Sum());
        Assert.Equal(0, histogram.Blue.Sum());
    }

    [Fact]
    public void FromPixels_RgbPixels_CountsChannelsCorrectly()
    {
        byte[] pixels = { 255, 0, 0, 255, 255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255 };

        var histogram = HistogramCounts.FromPixels(pixels);

        Assert.Equal(2, histogram.Red[255]);
        Assert.Equal(1, histogram.Green[255]);
        Assert.Equal(1, histogram.Blue[255]);
        Assert.Equal(2, histogram.Red[0]);
        Assert.Equal(3, histogram.Green[0]);
        Assert.Equal(3, histogram.Blue[0]);
    }

    [Fact]
    public void FromPixels_DifferentAlphaValues_IgnoresAlphaChannel()
    {
        var first = HistogramCounts.FromPixels([100, 150, 200, 255]);
        var second = HistogramCounts.FromPixels([100, 150, 200, 0]);

        Assert.Equal(first.Red, second.Red);
        Assert.Equal(first.Green, second.Green);
        Assert.Equal(first.Blue, second.Blue);
        Assert.Equal(first.Entropy, second.Entropy);
    }

    [Fact]
    public void FromPixels_OnlyRedChannelVaries_ReturnsAverageEntropy()
    {
        var histogram = HistogramCounts.FromPixels([0, 0, 0, 255, 255, 0, 0, 255]);

        Assert.Equal(1.0 / 3.0, histogram.Entropy, 10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(1024)]
    [InlineData(65536)]
    public void FromPixels_RandomPixels_PreservesPixelCount(int count)
    {
        byte[] pixels = new byte[count * 4];
        new Random(42).NextBytes(pixels);

        var histogram = HistogramCounts.FromPixels(pixels);

        Assert.Equal(count, histogram.Red.Sum());
        Assert.Equal(count, histogram.Green.Sum());
        Assert.Equal(count, histogram.Blue.Sum());
    }
}
