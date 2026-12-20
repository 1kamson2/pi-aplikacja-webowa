using Core.Utility;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Png;

namespace App.Components.Widgets;

public partial class HistoryPopupWidget : Widget, IDisposable
{
    private const int ThumbnailSize = 320;
    private Dictionary<string, ImageMetadata> _entries = [];
    private ElementReference _gallery;
    private DotNetObjectReference<HistoryPopupWidget>? _reference;

    protected override void OnInitialized()
    {
        _entries = HistorySingleton.Entries.ToDictionary(entry => entry.ImageHash!);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && HasContent())
        {
            _reference = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("bindHistoryGallery", _gallery, _reference);
        }
    }

    public override bool HasContent() => _entries.Count > 0;

    [JSInvokable]
    public async Task<byte[]?> ReadHistoryImage(string hash, int version, bool thumbnail)
    {
        if (!_entries.TryGetValue(hash, out var entry))
            return null;

        var bytes = version == 0 ? entry.FiledataBlob : entry.FiledataEncryptedBlob;
        if (bytes is not { Length: > 0 })
            return null;

        if (!thumbnail || entry.Dimensions is { Width: <= ThumbnailSize, Height: <= ThumbnailSize })
            return bytes;

        return await Task.Run(() => CreateThumbnail(bytes));
    }

    private static byte[] CreateThumbnail(byte[] bytes)
    {
        var options = new DecoderOptions
        {
            TargetSize = new SixLabors.ImageSharp.Size(ThumbnailSize, ThumbnailSize),
            SkipMetadata = true,
            MaxFrames = 1,
        };
        using var image = SixLabors.ImageSharp.Image.Load(options, bytes);
        using var stream = new MemoryStream();
        image.Save(stream, new PngEncoder { CompressionLevel = PngCompressionLevel.BestSpeed });
        return stream.ToArray();
    }

    public void TryRemove(string? hash)
    {
        if (hash is not null && HistorySingleton.Remove(hash))
        {
            _entries.Remove(hash);
            NotificationsService.Info("Usunięto wpis z historii.");
        }
    }

    private void ClearHistory()
    {
        if (HistorySingleton.Clear())
            _entries.Clear();
    }

    public void Dispose() => _reference?.Dispose();
}
