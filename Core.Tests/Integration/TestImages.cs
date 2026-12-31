using Core.Utility;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Tests;

internal static class TestImages
{
    public static FileMetadata CreateTestImage(int width = 128, int height = 128)
    {
        byte[] pixels = new byte[width * height * 4];
        new Random(42).NextBytes(pixels);

        using var image = Image.LoadPixelData<Rgba32>(pixels, width, height);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return new FileMetadata { Filename = "test.png", FiledataBlob = stream.ToArray() };
    }

    public static byte[] CreatePng(int width = 10, int height = 10, Rgba32 color = default)
    {
        using var image = new Image<Rgba32>(width, height, color);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }
}
