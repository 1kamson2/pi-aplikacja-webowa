using System.Diagnostics;
using Core.Utility;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;

namespace App.Components.Widgets;

public partial class DragAndDropWidget
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    protected override void OnInitialized() => ImageState.Changed += Refresh;

    private void Refresh()
    {
        _lastSlideCount = 0;
        StateHasChanged();
    }

    public void Dispose() => ImageState.Changed -= Refresh;

    private const float MaxFileSizeInMB = 5;
    private readonly float MaxFileSizeInBytes = UtilityFile.ConvertUnits(
        UtilityFile.SizeUnits.MegaByte,
        UtilityFile.SizeUnits.Byte,
        MaxFileSizeInMB
    );

    private enum SlideKind
    {
        Original,
        Encrypted,
    }

    private SlideKind _slide = SlideKind.Original;
    private int _lastSlideCount;
    private DateTime _lastWheel = DateTime.MinValue;
    private readonly Dictionary<SlideKind, (byte[] Ref, string Url)> _urlCache = new();

    private List<(SlideKind Kind, string Label, byte[] Data)> Slides()
    {
        var list = new List<(SlideKind, string, byte[])>();
        if (ImageState.FileMetadata?.FiledataBlob is { Length: > 0 } o)
            list.Add((SlideKind.Original, "Oryginał", o));
        if (ImageState.FileMetadata?.FiledataEncryptedBlob is { Length: > 0 } e)
            list.Add((SlideKind.Encrypted, "Wynik", e));
        return list;
    }

    private void SyncSlide(List<(SlideKind Kind, string Label, byte[] Data)> slides)
    {
        if (slides.Count > _lastSlideCount && slides.Count > 1)
            _slide = slides[^1].Kind;
        else if (slides.Count > 0 && !slides.Exists(s => s.Kind == _slide))
            _slide = slides[0].Kind;
        _lastSlideCount = slides.Count;
    }

    private void SelectSlide(SlideKind kind) => _slide = kind;

    private void OnWheel(WheelEventArgs e)
    {
        if (e.CtrlKey)
            return;

        var slides = Slides();
        if (slides.Count < 2)
            return;

        var now = DateTime.UtcNow;
        if ((now - _lastWheel).TotalMilliseconds < 450)
            return;
        _lastWheel = now;

        var i = Math.Max(0, slides.FindIndex(s => s.Kind == _slide));
        i = Math.Clamp(i + (e.DeltaY > 0 ? 1 : -1), 0, slides.Count - 1);
        _slide = slides[i].Kind;
    }

    private string UrlFor(SlideKind kind, byte[] data)
    {
        if (_urlCache.TryGetValue(kind, out var c) && ReferenceEquals(c.Ref, data))
            return c.Url;
        string mimeType = data[0] == 0xFF ? "image/jpeg" : "image/png";
        var url = $"data:{mimeType};base64,{Convert.ToBase64String(data)}";
        _urlCache[kind] = (data, url);
        return url;
    }

    private bool HasContent() =>
        ImageState.FileMetadata?.FiledataBlob?.Length > 0
        || ImageState.FileMetadata?.FiledataEncryptedBlob?.Length > 0;

    private float ImageSizeInMB() =>
        UtilityFile.ConvertUnits(
            UtilityFile.SizeUnits.Byte,
            UtilityFile.SizeUnits.MegaByte,
            ImageState.FileMetadata?.FiledataBlob?.Length ?? 0
        );

    private void ClearImage()
    {
        ImageState.Clear();
        _urlCache.Clear();
        _lastSlideCount = 0;
    }

    private async Task OnFileSelected(InputFileChangeEventArgs e)
    {
        if (e.FileCount > 1)
        {
            NotificationsService.Error("Wybierz jeden plik z obrazem.");
            return;
        }

        try
        {
            using MemoryStream ms = new MemoryStream();
            await e.File.OpenReadStream((long)MaxFileSizeInBytes).CopyToAsync(ms);
            ClearImage();
            ImageState.SetFileMetadata(
                new FileMetadata.FileMetadataBuilder()
                    .WithFilename(e.File.Name)
                    .WithFiledataBlob(ms.ToArray())
                    .Build()
            );
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException)
        {
            ImageState.Clear();
            NotificationsService.Error(
                "Nieobsługiwany typ obrazu.",
                "Obsługiwane typy to PNG i JPG"
            );
            Debug.WriteLine(ex.Message);
        }
        catch (IOException ex)
        {
            ImageState.Clear();
            NotificationsService.Error(
                "Plik jest za duży.",
                $"Maksymalny rozmiar pliku nie może przekraczać {MaxFileSizeInMB} megabajtów."
            );
            Debug.WriteLine(ex.Message);
        }
    }
}
