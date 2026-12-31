using App.Components.Widgets;
using App.Services;
using Bunit;
using Core.Algorithm;
using Core.Histogram;
using Core.History;
using Core.Image.Processing;
using Core.Services;
using Core.Utility;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Tests.TestImages;

namespace App.Tests.Components;

public class EncryptionWidgetTests : WidgetTests
{
    private ImageStateService State => Services.GetRequiredService<ImageStateService>();
    private NotificationsService Notifications =>
        Services.GetRequiredService<NotificationsService>();

    private IRenderedComponent<EncryptionWidget> RenderButton(bool selectAlgorithm = true)
    {
        var algorithms = Services.GetRequiredService<AlgorithmSingleton>();
        var blur = algorithms.Entries.Single(entry => entry.Id == AlgorithmId.Blur);

        return Render<EncryptionWidget>(parameters =>
            parameters.Add(c => c.HasImage, State.FileMetadata?.FiledataBlob is not null)
                .Add(c => c.Algorithm, selectAlgorithm ? blur : null)
        );
    }

    [Theory]
    [InlineData(false, true, "Najpierw wybierz obraz")]
    [InlineData(true, false, "Najpierw wybierz algorytm")]
    public async Task StartEncryption_MissingInput_DisablesButton(
        bool hasFile,
        bool selected,
        string hint
    )
    {
        if (hasFile)
            State.SetFileMetadata(CreateTestImage());

        var view = RenderButton(selected);
        var button = view.Find("button");

        Assert.True(button.HasAttribute("disabled"));
        Assert.Equal(hint, button.GetAttribute("title"));

        await view.InvokeAsync(view.Instance.StartEncryption);
        var error = Assert.Single(Notifications.History);
        Assert.Equal(NotificationType.Error, error.Type);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StartEncryption_InvalidImage_EnablesRetry(bool emptyFile)
    {
        State.SetFileMetadata(
            emptyFile ? new FileMetadata { FiledataBlob = [] } : CreateTestImage(1, 1)
        );
        var view = RenderButton();

        await view.Find("button").ClickAsync();

        Assert.False(view.Find("button").HasAttribute("disabled"));
        Assert.Null(State.ImageMetadata);
        Assert.Equal(NotificationType.Error, Assert.Single(Notifications.History).Type);
    }

    [Fact]
    public async Task StartEncryption_FileChanged_IgnoresPreviousResult()
    {
        var processor = Substitute.For<ImageProcessor>();
        Services.AddSingleton(processor);
        var first = CreateTestImage(8, 8);
        var second = CreateTestImage(16, 16);
        State.SetFileMetadata(first);

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        processor
            .Encrypt(first, AlgorithmId.Blur)
            .Returns(_ =>
            {
                started.TrySetResult();
                release.Wait(TimeSpan.FromSeconds(15));
                return new ImageMetadata();
            });

        var view = RenderButton();
        var running = view.InvokeAsync(view.Instance.StartEncryption);
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await view.InvokeAsync(view.Instance.StartEncryption);
            await view.InvokeAsync(() => State.SetFileMetadata(second));
        }
        finally
        {
            release.Set();
            await running;
        }

        processor.Received(1).Encrypt(first, AlgorithmId.Blur);
        Assert.Same(second, State.FileMetadata);
        Assert.Null(State.ImageMetadata);
        Assert.Empty(Notifications.History);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(64)]
    public async Task StartEncryption_ValidImage_SavesHistoryAndHistograms(int size)
    {
        State.SetFileMetadata(CreateTestImage(size, size));
        int updates = 0;
        State.ResultsChanged += () => updates++;
        var view = RenderButton();

        await view.Find("button").ClickAsync();

        var notification = Assert.Single(Notifications.History);
        Assert.Equal(NotificationType.Info, notification.Type);
        Assert.NotNull(State.ImageMetadata);
        Assert.NotEmpty(State.FileMetadata!.FiledataEncryptedBlob!);
        Assert.Equal(1, updates);

        var history = new HistorySingleton();
        var histograms = new HistogramSingleton();
        string? imageHash = State.ImageMetadata.ImageHash;

        Assert.Contains(history.Entries, entry => entry.ImageHash == imageHash);
        Assert.Contains(histograms.Entries, entry => entry.ImageHash == imageHash);
    }

    [Fact]
    public async Task StartEncryption_DuplicateEntry_ShowsError()
    {
        var image = CreateTestImage(64, 64);
        var result = new ImageProcessor().Encrypt(image, AlgorithmId.Blur);
        var processor = Substitute.For<ImageProcessor>();
        processor.Encrypt(image, AlgorithmId.Blur).Returns(result);
        Services.AddSingleton(processor);
        Assert.True(Services.GetRequiredService<HistorySingleton>().Add(result));
        State.SetFileMetadata(image);
        var view = RenderButton();

        await view.InvokeAsync(view.Instance.StartEncryption);

        var error = Assert.Single(Notifications.History);
        Assert.Equal(NotificationType.Error, error.Type);
        Assert.Contains("historii", error.Title);
    }
}
