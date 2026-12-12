using Core.Utility;
using Xunit;

namespace Core.Tests.Utility;

public class UtilityFileTests
{
    [Fact]
    public void SHA256Hash_SameInput_ReturnsSameHash()
    {
        byte[] data = "abc"u8.ToArray();
        const string expected = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

        Assert.Equal(expected, UtilityFile.SHA256Hash(data));
        Assert.Equal(expected, UtilityFile.SHA256Hash(data));
    }

    [Fact]
    public void SHA256Hash_DifferentInput_ReturnsDifferentHash()
    {
        var first = UtilityFile.SHA256Hash([1, 2, 3]);
        var second = UtilityFile.SHA256Hash([1, 2, 4]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Uuid_CalledTwice_ReturnsDifferentIdentifiers()
    {
        Assert.NotEqual(UtilityFile.Uuid(), UtilityFile.Uuid());
    }

    [Fact]
    public void Build_WithFileData_GeneratesImageHash()
    {
        byte[] data = [1, 2, 3, 4, 5];

        var metadata = new ImageMetadata.ImageMetadataBuilder().WithFiledataBlob(data).Build();

        Assert.Equal(UtilityFile.SHA256Hash(data), metadata.ImageHash);
    }

    [Fact]
    public void Build_WithCustomHash_PreservesProvidedHash()
    {
        var metadata = new ImageMetadata.ImageMetadataBuilder()
            .WithImageHash("custom-hash")
            .Build();

        Assert.Equal("custom-hash", metadata.ImageHash);
    }

    [Fact]
    public void Build_WithoutImageData_GeneratesIdentifier()
    {
        var metadata = new ImageMetadata.ImageMetadataBuilder().Build();

        Assert.True(Guid.TryParseExact(metadata.ImageHash, "N", out _));
    }

    [Fact]
    public void FromFileMetadata_CopiesFileProperties()
    {
        var file = new FileMetadata
        {
            Filename = "test.png",
            Path = @"C:\Images\test.png",
            FiledataBlob = [1, 2, 3],
            FiledataEncryptedBlob = [4, 5, 6],
        };

        var image = new ImageMetadata.ImageMetadataBuilder().FromFileMetadata(file).Build();

        Assert.Equal(file.Filename, image.Filename);
        Assert.Equal(file.Path, image.Path);
        Assert.Equal(file.FiledataBlob, image.FiledataBlob);
        Assert.Equal(file.FiledataEncryptedBlob, image.FiledataEncryptedBlob);
    }
}
