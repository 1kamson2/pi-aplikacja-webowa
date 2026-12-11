using Core.Utility;

namespace App.Services;

public sealed class ImageStateService
{
    public FileMetadata? FileMetadata { get; private set; }
    public ImageMetadata? ImageMetadata { get; private set; }

    public void SetFileMetadata(FileMetadata fileMetadata)
    {
        FileMetadata = fileMetadata;
    }

    public void SetImageMetadata(ImageMetadata imageMetadata)
    {
        ImageMetadata = imageMetadata;
    }

    public void Clear()
    {
        FileMetadata = null;
        ImageMetadata = null;
    }
}
