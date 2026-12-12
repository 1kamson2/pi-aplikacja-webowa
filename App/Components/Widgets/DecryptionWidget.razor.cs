namespace App.Components.Widgets;

using Core.Utility;

public sealed partial class DecryptionWidget : Widget
{
    public override bool HasContent() =>
        ImageState.FileMetadata?.FiledataEncryptedBlob is not null
        && ImageState.ImageMetadata?.FiledataEncryptedBlob is not null
        && ImageState.ImageMetadata.Key.HasValue;

    public void StartDecryption()
    {
        if (!HasContent())
        {
            NotificationsService.Error("Brak obrazu do odszyfrowania.");
            return;
        }

        if (AlgorithmSingleton.SelectedAlgorithm is null)
        {
            NotificationsService.Error("Nie wybrano algorytmu.");
            return;
        }
        ImageMetadata imageMetadata;
        try
        {
            imageMetadata = ImageProcessor.Decrypt(
                ImageState.FileMetadata!,
                ImageState.ImageMetadata!.Key!.Value,
                AlgorithmSingleton.SelectedAlgorithm.Id
            );
        }
        catch (ArgumentException ex)
        {
            NotificationsService.Error(ex.Message);
            return;
        }
        catch (Exception)
        {
            NotificationsService.Error("Obraz ma nieprawidłowy format.");
            return;
        }

        ImageState.SetFileMetadata(
            new FileMetadata.FileMetadataBuilder().FromImageMetadata(imageMetadata).Build()
        );
        ImageState.SetImageMetadata(imageMetadata);
    }
}
