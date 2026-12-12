namespace App.Components.Widgets;

using Core.Utility;

public sealed partial class EncryptionWidget : Widget
{
    public override bool HasContent() => ImageState.FileMetadata?.FiledataBlob is not null;

    public async Task StartEncryption()
    {
        if (!HasContent())
        {
            NotificationsService.Error(
                "Brak obrazu do szyfrowania.",
                "Wybierz obraz, który chcesz zaszyfrować."
            );
            return;
        }
        FileMetadata fileMetadata = ImageState.FileMetadata!;
        if (AlgorithmSingleton.SelectedAlgorithm is null)
        {
            NotificationsService.Error("Nie wybrano algorytmu.");
            return;
        }

        ImageMetadata encryptedImageMetadata;
        try
        {
            encryptedImageMetadata = ImageProcessor.Encrypt(
                fileMetadata,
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
            NotificationsService.Error("Nie udało się przetworzyć obrazu.");
            return;
        }

        FileMetadata encryptedFiledata = new FileMetadata.FileMetadataBuilder()
            .FromImageMetadata(encryptedImageMetadata)
            .Build();

        ImageState.SetFileMetadata(encryptedFiledata);
        ImageState.SetImageMetadata(encryptedImageMetadata);

        if (!HistorySingleton.Add(encryptedImageMetadata))
        {
            NotificationsService.Error("Nie udało się dodać wpisu do historii.");
            return;
        }

        if (!HistogramSingleton.Add(encryptedImageMetadata))
        {
            NotificationsService.Error("Nie udało się dodać wpisu do histogramu.");
            return;
        }

        await EmitSignal();
        NotificationsService.Info("Przetworzono obraz.");
    }
}
