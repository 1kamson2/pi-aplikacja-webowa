using Core.Histogram;
using Core.Utility;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Core.Tests.Histogram;

public class HistogramEntryTests
{
    [Fact]
    public void FromImage_KeepsVersionsTogetherEvenWhenFilenamesMatch()
    {
        var first = HistogramEntry.FromImage(CreateImage("first", 12, 144));
        var second = HistogramEntry.FromImage(CreateImage("second", 33, 99));

        Assert.Equal("encoded-image.png", first.Filename);
        Assert.Equal(first.Filename, second.Filename);
        Assert.Equal("first", first.ImageHash);
        Assert.Equal("second", second.ImageHash);
        Assert.Equal(4, first.Original.Red[12]);
        Assert.Equal(4, first.Result.Red[144]);
        Assert.Equal(4, second.Original.Red[33]);
        Assert.Equal(4, second.Result.Red[99]);
        Assert.Equal(4, second.Result.Green[100]);
        Assert.Equal(4, second.Result.Blue[101]);
    }

    private static ImageMetadata CreateImage(string id, byte original, byte result) =>
        new ImageMetadata.ImageMetadataBuilder()
            .WithImageHash(id)
            .WithFilename("encoded-image.png")
            .WithFiledataBlob(Png(original))
            .WithFiledataEncryptedBlob(Png(result))
            .Build();

    private static byte[] Png(byte value)
    {
        var color = new Rgba32(value, (byte)(value + 1), (byte)(value + 2));
        using var image = new Image<Rgba32>(2, 2, color);
        using var buffer = new MemoryStream();
        image.SaveAsPng(buffer);
        return buffer.ToArray();
    }
}
