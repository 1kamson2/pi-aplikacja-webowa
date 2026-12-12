using Core.Algorithm;
using Core.Image.Processing;
using Core.Utility;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Core.Tests.Image;

public class ImageProcessorTests
{
    private readonly ImageProcessor _processor = new();

    private static byte[] CreatePng(int width = 10, int height = 10)
    {
        using var image = new Image<Rgba32>(width, height);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }

    [Fact]
    public void HasCorrectSignature_PngImage_ReturnsPng()
    {
        Assert.Equal(ImageFormat.Png, _processor.HasCorrectSignature(CreatePng()));
    }

    [Fact]
    public void HasCorrectSignature_JpegImage_ReturnsJpg()
    {
        using var image = new Image<Rgba32>(10, 10);
        using var stream = new MemoryStream();
        image.SaveAsJpeg(stream);

        Assert.Equal(ImageFormat.Jpg, _processor.HasCorrectSignature(stream.ToArray()));
    }

    [Fact]
    public void HasCorrectSignature_EmptyData_ReturnsUnknown()
    {
        Assert.Equal(ImageFormat.Unknown, _processor.HasCorrectSignature([]));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(100, 100)]
    [InlineData(256, 512)]
    [InlineData(1920, 1080)]
    public void GetDimensions_ValidImage_ReturnsCorrectDimensions(int width, int height)
    {
        var dimensions = _processor.GetDimensions(CreatePng(width, height));

        Assert.Equal(new ImageDimensions((uint)width, (uint)height), dimensions);
    }

    [Fact]
    public void Encrypt_EmptyImage_ThrowsArgumentException()
    {
        var file = new FileMetadata { FiledataBlob = [] };

        Assert.Throws<ArgumentException>(() =>
            _processor.Encrypt(file, AlgorithmId.ChaoticCircularShifts)
        );
    }

    [Fact]
    public void Encrypt_InvalidAlgorithm_ThrowsArgumentException()
    {
        var file = new FileMetadata { FiledataBlob = CreatePng() };

        Assert.Throws<ArgumentException>(() => _processor.Encrypt(file, (AlgorithmId)999));
    }

    [Fact]
    public void Decrypt_EmptyImage_ThrowsArgumentException()
    {
        var file = new FileMetadata { FiledataEncryptedBlob = [] };
        var key = new DecryptionKey(new double[10]);

        Assert.Throws<ArgumentException>(() =>
            _processor.Decrypt(file, key, AlgorithmId.ChaoticCircularShifts)
        );
    }

    [Theory]
    [InlineData(AlgorithmId.ChaoticCircularShifts, 0)]
    [InlineData(AlgorithmId.ChaoticCircularShifts, 9)]
    [InlineData(AlgorithmId.ChaoticCircularShifts, 11)]
    [InlineData(AlgorithmId.SecondAlgorithm, 7)]
    [InlineData(AlgorithmId.SecondAlgorithm, 12)]
    [InlineData(AlgorithmId.ThirdAlgorithm, 6)]
    [InlineData(AlgorithmId.ThirdAlgorithm, 10)]
    public void Decrypt_InvalidKeyLength_ThrowsArgumentException(
        AlgorithmId algorithm,
        int keyLength
    )
    {
        var file = new FileMetadata { FiledataEncryptedBlob = CreatePng() };
        var key = new DecryptionKey(new double[keyLength]);

        var exception = Assert.Throws<ArgumentException>(() =>
            _processor.Decrypt(file, key, algorithm)
        );

        Assert.Contains("Key must contain", exception.Message);
    }
}
