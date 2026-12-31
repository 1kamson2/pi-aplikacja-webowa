using Core.Utility;

namespace App.Services;

public sealed class ImageStateService
{
    public event Action? Changed;
    public event Action? ResultsChanged;

    public FileMetadata? FileMetadata { get; private set; }
    public ImageMetadata? ImageMetadata { get; private set; }

    public void SetFileMetadata(FileMetadata fileMetadata)
    {
        FileMetadata = fileMetadata;
        Changed?.Invoke();
    }

    public void SetImageMetadata(ImageMetadata imageMetadata)
    {
        ImageMetadata = imageMetadata;
    }

    public void NotifyResultsChanged() => ResultsChanged?.Invoke();

    public void Clear()
    {
        FileMetadata = null;
        ImageMetadata = null;
        Changed?.Invoke();
    }
}
