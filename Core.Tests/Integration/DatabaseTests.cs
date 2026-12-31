using Core.Database;
using Core.Histogram;
using Core.History;
using Core.Utility;
using Microsoft.Data.Sqlite;
using SixLabors.ImageSharp.PixelFormats;
using Tests;
using Xunit;

namespace Core.Tests.Integration;

[Trait("Category", "Integration")]
public class DatabaseTests : TestDatabase
{
    private static ImageMetadata CreateImage(string id = "first")
    {
        return new ImageMetadata.ImageMetadataBuilder()
            .WithImageHash(id)
            .WithFilename("zdjęcie.png")
            .WithPath("test")
            .WithImageFormat(ImageFormat.Png)
            .WithDimensions(new ImageDimensions(2, 1))
            .WithHasAlpha()
            .WithFiledataBlob(TestImages.CreatePng(2, 1, new Rgba32(0, 10, 20)))
            .WithFiledataEncryptedBlob(TestImages.CreatePng(2, 1, new Rgba32(255, 10, 20)))
            .WithKey(new DecryptionKey([0.25, 0.125, 3, 4, 5, 6, 7]))
            .WithEntropy(1.25)
            .Build();
    }

    [Fact]
    public void AppRepository_Initialize_CreatesTables()
    {
        Assert.True(File.Exists(Filename));
        using var connection = new SqliteConnection(AppRepository.ConnString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*) FROM sqlite_master
            WHERE type = 'table' AND name IN ('image', 'histograms', 'encryption_history')
            """;

        Assert.Equal(3L, command.ExecuteScalar());
        Assert.Empty(new HistorySingleton().Entries);
        Assert.Empty(new HistogramSingleton().Entries);
    }

    [Fact]
    public void AppRepository_MissingTable_RestoresTableAndKeepsHistory()
    {
        new HistorySingleton().Add(CreateImage());
        using var connection = new SqliteConnection(AppRepository.ConnString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DROP TABLE histograms";
        command.ExecuteNonQuery();

        new AppRepository();
        Assert.Empty(new HistogramSingleton().Entries);
        Assert.Single(new HistorySingleton().Entries);
    }

    [Fact]
    public void HistorySingleton_Reload_PreservesImageMetadata()
    {
        var image = CreateImage();
        new HistorySingleton().Add(image);
        new AppRepository();

        var saved = Assert.Single(new HistorySingleton().Entries);
        Assert.Equal(image.Filename, saved.Filename);
        Assert.Equal(image.Path, saved.Path);
        Assert.Equal(image.ImageHash, saved.ImageHash);
        Assert.Equal(image.ImageFormat, saved.ImageFormat);
        Assert.Equal(image.Dimensions, saved.Dimensions);
        Assert.True(saved.HasAlpha);
        Assert.Equal(image.FiledataBlob, saved.FiledataBlob);
        Assert.Equal(image.FiledataEncryptedBlob, saved.FiledataEncryptedBlob);
    }

    [Fact]
    public void HistorySingleton_Reload_PreservesKey()
    {
        var image = CreateImage();
        new HistorySingleton().Add(image);
        var saved = Assert.Single(new HistorySingleton().Entries);

        Assert.NotNull(saved.Key);
        Assert.Equal(image.Key?.Value, saved.Key?.Value);
    }

    [Fact]
    public void HistorySingleton_Add_RejectsDuplicateId()
    {
        var history = new HistorySingleton();
        Assert.True(history.Add(CreateImage()));
        Assert.False(history.Add(CreateImage()));
        Assert.Single(new HistorySingleton().Entries);
    }

    [Fact]
    public void HistorySingleton_Remove_MatchesIdInsteadOfFilename()
    {
        var history = new HistorySingleton();
        Assert.True(history.Add(CreateImage()));
        Assert.True(history.Add(CreateImage("second")));
        Assert.Equal(2, new HistorySingleton().Entries.Count);
        Assert.True(history.Remove("first"));
        Assert.False(history.Remove("missing"));
        Assert.Equal("second", Assert.Single(new HistorySingleton().Entries).ImageHash);
    }

    [Fact]
    public void HistogramSingleton_Reload_RestoresBothHistograms()
    {
        var histograms = new HistogramSingleton();
        Assert.True(histograms.Add(CreateImage()));
        Assert.False(histograms.Add(CreateImage()));
        var saved = Assert.Single(new HistogramSingleton().Entries);
        Assert.Equal(2, saved.Original.Red[0]);
        Assert.Equal(2, saved.Result.Red[255]);
        var entries = histograms.Model.ExecuteSelect("SelectAllHistograms");
        Assert.Equal(1.25, Assert.Single(entries).Entropy);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Clear_OneGallery_KeepsOtherGallery(bool clearHistory)
    {
        var history = new HistorySingleton();
        var histograms = new HistogramSingleton();
        history.Add(CreateImage());
        histograms.Add(CreateImage());

        if (clearHistory)
        {
            history.Clear();
            Assert.Empty(new HistorySingleton().Entries);
            Assert.Single(new HistogramSingleton().Entries);
        }
        else
        {
            histograms.Clear();
            Assert.Empty(new HistogramSingleton().Entries);
            Assert.Single(new HistorySingleton().Entries);
        }
    }

    [Fact]
    public void HistogramSingleton_Remove_DeletesStoredEntry()
    {
        var histograms = new HistogramSingleton();
        histograms.Add(CreateImage());
        histograms.Add(CreateImage("second"));
        Assert.True(histograms.Remove("second"));
        Assert.False(histograms.Remove("second"));
        Assert.Equal("first", Assert.Single(new HistogramSingleton().Entries).ImageHash);
    }
}
