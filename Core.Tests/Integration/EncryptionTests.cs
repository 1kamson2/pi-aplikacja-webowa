using Core.Algorithm;
using Core.Image.Processing;
using Core.Utility;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;
using ImageSharp = SixLabors.ImageSharp.Image;

namespace Core.Tests.Integration;

[Trait("Category", "Integration")]
public class EncryptionTests
{
    private readonly ImageProcessor _processor = new();

    private static FileMetadata CreateTestImage(int width = 128, int height = 128)
    {
        byte[] pixels = new byte[width * height * 4];
        new Random(42).NextBytes(pixels);

        using var image = ImageSharp.LoadPixelData<Rgba32>(pixels, width, height);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return new FileMetadata { Filename = "test.png", FiledataBlob = stream.ToArray() };
    }

    private static byte[] GetPixels(byte[] data)
    {
        using var image = ImageSharp.Load<Rgba32>(data);
        byte[] pixels = new byte[image.Width * image.Height * 4];
        image.CopyPixelDataTo(pixels);
        return pixels;
    }

    [Theory]
    [InlineData(AlgorithmId.ChaoticCircularShifts)]
    [InlineData(AlgorithmId.SecondAlgorithm)]
    [InlineData(AlgorithmId.ThirdAlgorithm)]
    public void EncryptThenDecrypt_RestoresOriginalImage(AlgorithmId algorithm)
    {
        var original = CreateTestImage();
        var expected = GetPixels(original.FiledataBlob!);
        var encrypted = _processor.Encrypt(original, algorithm);
        Assert.NotNull(encrypted.Key);

        var ciphertext = new FileMetadata
        {
            FiledataEncryptedBlob = encrypted.FiledataEncryptedBlob,
        };
        var decrypted = _processor.Decrypt(ciphertext, encrypted.Key.Value, algorithm);

        Assert.Equal(expected, GetPixels(decrypted.FiledataBlob!));
    }

    [Theory]
    [InlineData(AlgorithmId.ChaoticCircularShifts)]
    [InlineData(AlgorithmId.SecondAlgorithm)]
    [InlineData(AlgorithmId.ThirdAlgorithm)]
    public void Encrypt_ValidImage_ChangesPixelValues(AlgorithmId algorithm)
    {
        var original = CreateTestImage();
        var pixels = GetPixels(original.FiledataBlob!);

        var encrypted = _processor.Encrypt(original, algorithm);

        Assert.NotEqual(pixels, GetPixels(encrypted.FiledataEncryptedBlob!));
    }

    [Theory]
    [InlineData(AlgorithmId.ChaoticCircularShifts, 10)]
    [InlineData(AlgorithmId.SecondAlgorithm, 10)]
    [InlineData(AlgorithmId.ThirdAlgorithm, 7)]
    public void Encrypt_ValidImage_ReturnsCorrectKeyLength(
        AlgorithmId algorithm,
        int expectedLength
    )
    {
        var encrypted = _processor.Encrypt(CreateTestImage(), algorithm);

        Assert.NotNull(encrypted.Key);
        var key = encrypted.Key.Value;
        Assert.Equal(expectedLength, key.Value.Length);
    }

    [Theory]
    [InlineData(AlgorithmId.ChaoticCircularShifts)]
    [InlineData(AlgorithmId.SecondAlgorithm)]
    [InlineData(AlgorithmId.ThirdAlgorithm)]
    public void Encrypt_ValidImage_PreservesDimensions(AlgorithmId algorithm)
    {
        var encrypted = _processor.Encrypt(CreateTestImage(256, 128), algorithm);

        var dimensions = _processor.GetDimensions(encrypted.FiledataEncryptedBlob);

        Assert.Equal(new ImageDimensions(256, 128), dimensions);
    }

    [Theory]
    [InlineData(AlgorithmId.ChaoticCircularShifts)]
    [InlineData(AlgorithmId.SecondAlgorithm)]
    [InlineData(AlgorithmId.ThirdAlgorithm)]
    public void Encrypt_ValidImage_DoesNotModifyOriginalFile(AlgorithmId algorithm)
    {
        var original = CreateTestImage();
        var copy = original.FiledataBlob!.ToArray();

        _processor.Encrypt(original, algorithm);

        Assert.Equal(copy, original.FiledataBlob);
    }
}
