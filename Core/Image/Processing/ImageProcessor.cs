using Core.Algorithm;
using Core.Utility;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Processing.Processors.Convolution;
using ImageSharp = SixLabors.ImageSharp.Image;

namespace Core.Image.Processing;

public class ImageProcessor
{
    private const long MaxPixelCount = 50_000_000;

    public ImageFormat HasCorrectSignature(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            return ImageFormat.Unknown;
        }

        IImageFormat? format = ImageSharp.DetectFormat(bytes);
        if (format is null)
        {
            return ImageFormat.Unknown;
        }

        return format.Name switch
        {
            "PNG" => ImageFormat.Png,
            "JPEG" => ImageFormat.Jpg,
            _ => ImageFormat.Unknown,
        };
    }

    public ImageDimensions GetDimensions(ReadOnlySpan<byte> bytes)
    {
        var information = ImageSharp.Identify(bytes);
        return new ImageDimensions((uint)information.Width, (uint)information.Height);
    }

    public virtual ImageMetadata Encrypt(FileMetadata fileMetadata, AlgorithmId algorithmId)
    {
        ImageFormat imageFormat = HasCorrectSignature(fileMetadata.FiledataBlob);
        if (imageFormat == ImageFormat.Unknown)
        {
            throw new ArgumentException("Invalid image signature.");
        }
        int keyLength = algorithmId == AlgorithmId.ThirdAlgorithm ? 7 : 10;
        DecryptionKey key = new DecryptionKey(new double[keyLength]);
        using var img = ImageSharp.Load<Rgba32>(fileMetadata.FiledataBlob);
        int pixelBufferLength = GetPixelBufferLength(img.Width, img.Height);
        byte[] encryptedPixels = new byte[pixelBufferLength];
        img.CopyPixelDataTo(encryptedPixels);
        ImageCryptoBindings.CryptoStatus status = ImageCryptoBindings.CryptoStatus.Success;
        switch (algorithmId)
        {
            case AlgorithmId.ChaoticCircularShifts:
                status = ImageCryptoBindings.Encrypt_1(
                    encryptedPixels,
                    new UIntPtr((ulong)encryptedPixels.Length),
                    (uint)img.Width,
                    (uint)img.Height,
                    ImageCryptoBindings.CryptoPixelFormat.RGBA,
                    key.Value
                );
                break;
            case AlgorithmId.ThirdAlgorithm:
                status = ImageCryptoBindings.Encrypt_3(
                    encryptedPixels,
                    new UIntPtr((ulong)encryptedPixels.Length),
                    key.Value
                );
                break;
            case AlgorithmId.SecondAlgorithm:
                status = ImageCryptoBindings.Encrypt_2(
                    encryptedPixels,
                    new UIntPtr((ulong)encryptedPixels.Length),
                    key.Value
                );
                break;
            case AlgorithmId.Blur:
            {
                using var copiedImg = img.Clone();
                // Limit the kernel radius on small images.
                int radius = Math.Min(15, Math.Min(img.Width, img.Height) - 1);
                if (radius == 0)
                    throw new ArgumentException(
                        "Rozmycie wymaga obrazu o wymiarach co najmniej 2 × 2 piksele."
                    );

                copiedImg.Mutate(x => x.ApplyProcessor(new GaussianBlurProcessor(5f, radius)));
                copiedImg.CopyPixelDataTo(encryptedPixels);
                break;
            }
            default:
                throw new ArgumentException("Invalid algorithm ID.");
        }

        EnsureCryptoSucceeded(status);

        using var imgEncrypted = ImageSharp.LoadPixelData<Rgba32>(
            encryptedPixels,
            (int)img.Width,
            (int)img.Height
        );

        using var filedataEncryptedBlob = new MemoryStream();
        imgEncrypted.Save(filedataEncryptedBlob, new PngEncoder());

        return new ImageMetadata.ImageMetadataBuilder()
            .FromFileMetadata(fileMetadata)
            .WithImageHash(UtilityFile.Uuid())
            .WithImageFormat(imageFormat)
            .WithKey(key)
            .WithFiledataEncryptedBlob(filedataEncryptedBlob.ToArray())
            .WithDimensions(new ImageDimensions((uint)img.Width, (uint)img.Height))
            .WithHasAlpha()
            .Build();
    }

    public ImageMetadata Decrypt(
        FileMetadata fileMetadata,
        DecryptionKey key,
        AlgorithmId algorithmId
    )
    {
        ImageFormat imageFormat = HasCorrectSignature(fileMetadata.FiledataEncryptedBlob);
        if (imageFormat == ImageFormat.Unknown)
        {
            throw new ArgumentException("Invalid image signature.");
        }

        using var img = ImageSharp.Load<Rgba32>(fileMetadata.FiledataEncryptedBlob);
        // file is encrypted so while decoding the file, we get the encrypted pixels
        int pixelBufferLength = GetPixelBufferLength(img.Width, img.Height);
        byte[] imgPixels = new byte[pixelBufferLength];
        // we must copy those pixels, because the decrypted pixels will be loaded into the same array
        img.CopyPixelDataTo(imgPixels);

        int expectedKeyLength = algorithmId == AlgorithmId.ThirdAlgorithm ? 7 : 10;
        if (key.Value.Length != expectedKeyLength)
        {
            throw new ArgumentException($"Key must contain exactly {expectedKeyLength} doubles.");
        }
        ImageCryptoBindings.CryptoStatus status;
        switch (algorithmId)
        {
            case AlgorithmId.ChaoticCircularShifts:
                status = ImageCryptoBindings.Decrypt_1(
                    imgPixels,
                    new UIntPtr((ulong)imgPixels.Length),
                    (uint)img.Width,
                    (uint)img.Height,
                    ImageCryptoBindings.CryptoPixelFormat.RGBA,
                    key.Value
                );
                break;
            case AlgorithmId.ThirdAlgorithm:
                status = ImageCryptoBindings.Decrypt_3(
                    imgPixels,
                    new UIntPtr((ulong)imgPixels.Length),
                    key.Value
                );
                break;
            case AlgorithmId.SecondAlgorithm:
                status = ImageCryptoBindings.Decrypt_2(
                    imgPixels,
                    new UIntPtr((ulong)imgPixels.Length),
                    key.Value
                );
                break;
            default:
                throw new ArgumentException("Invalid algorithm ID.");
        }

        EnsureCryptoSucceeded(status);

        using var imgDecrypted = ImageSharp.LoadPixelData<Rgba32>(
            imgPixels,
            (int)img.Width,
            (int)img.Height
        );

        using var filedataBlob = new MemoryStream();
        imgDecrypted.Save(filedataBlob, new PngEncoder());

        return new ImageMetadata.ImageMetadataBuilder()
            .FromFileMetadata(fileMetadata)
            .WithFiledataBlob(filedataBlob.ToArray())
            .WithImageFormat(imageFormat)
            .WithKey(key)
            .WithDimensions(new ImageDimensions((uint)img.Width, (uint)img.Height))
            .WithHasAlpha()
            .Build();
    }

    private static void EnsureCryptoSucceeded(ImageCryptoBindings.CryptoStatus status)
    {
        if (status != ImageCryptoBindings.CryptoStatus.Success)
        {
            throw new InvalidOperationException(
                $"Image cryptographic operation failed with status: {status}."
            );
        }
    }

    private static int GetPixelBufferLength(int width, int height)
    {
        long pixelCount = (long)width * height;
        if (pixelCount <= 0 || pixelCount > MaxPixelCount)
        {
            throw new ArgumentException(
                $"Image dimensions exceed the supported limit of {MaxPixelCount:N0} pixels."
            );
        }

        return checked((int)(pixelCount * 4));
    }
}
