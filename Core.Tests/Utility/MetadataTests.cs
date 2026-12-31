using Core.Utility;
using Xunit;
using Units = Core.Utility.UtilityFile.SizeUnits;

namespace Core.Tests.Utility;

public class MetadataTests
{
    [Theory]
    [InlineData(1024, Units.Byte, Units.KiloByte, 1)]
    [InlineData(1024, Units.KiloByte, Units.MegaByte, 1)]
    [InlineData(1, Units.MegaByte, Units.Byte, 1048576)]
    [InlineData(5, Units.MegaByte, Units.Byte, 5242880)]
    [InlineData(512, Units.KiloByte, Units.MegaByte, 0.5f)]
    [InlineData(0, Units.Byte, Units.MegaByte, 0)]
    [InlineData(1, Units.Byte, Units.Byte, 1)]
    public void ConvertUnits_ValidSize_ReturnsConvertedSize(
        float size,
        Units from,
        Units to,
        float expected
    )
    {
        float result = UtilityFile.ConvertUnits(from, to, size);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Build_WithImageProperties_PreservesValues()
    {
        var image = new ImageMetadata.ImageMetadataBuilder()
            .WithDimensions(new ImageDimensions(13, 17))
            .WithHasAlpha()
            .WithEntropy(2.5)
            .WithKey(new DecryptionKey([1.25, 2.5]))
            .Build();

        Assert.Equal(new ImageDimensions(13, 17), image.Dimensions);
        Assert.True(image.HasAlpha);
        Assert.Equal(2.5, image.Entropy);
        Assert.Equal(new[] { 1.25, 2.5 }, image.Key?.Value);
    }

    [Fact]
    public void Build_WithoutAlpha_ReturnsFalse()
    {
        var image = new ImageMetadata.ImageMetadataBuilder().Build();
        Assert.False(image.HasAlpha);
    }

    [Fact]
    public void WithImageFormat_InvalidName_ThrowsArgumentException()
    {
        var builder = new ImageMetadata.ImageMetadataBuilder();
        Assert.Throws<ArgumentException>(() => builder.WithImageFormat("invalid"));
    }

    [Fact]
    public void FromImageMetadata_CopiesBothImages()
    {
        var image = new ImageMetadata { FiledataBlob = [1, 2], FiledataEncryptedBlob = [3, 4] };
        var file = new FileMetadata.FileMetadataBuilder().FromImageMetadata(image).Build();

        Assert.Equal(image.FiledataBlob, file.FiledataBlob);
        Assert.Equal(image.FiledataEncryptedBlob, file.FiledataEncryptedBlob);
    }
}
