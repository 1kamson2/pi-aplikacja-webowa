namespace App.Components.Widgets;

using Core.Algorithm;
using Core.Utility;
using Microsoft.AspNetCore.Components;

public sealed partial class EncryptionWidget : Widget
{
    [Parameter]
    public bool HasImage { get; set; }

    [Parameter]
    public AlgorithmEntry? Algorithm { get; set; }

    private bool _busy;

    private string Hint
    {
        get
        {
            if (!HasImage)
                return "Najpierw wybierz obraz";
            if (Algorithm is null)
                return "Najpierw wybierz algorytm";

            return $"Przetwórz obraz – {Algorithm.Name}";
        }
    }

    public override bool HasContent() => ImageState.FileMetadata?.FiledataBlob is not null;

    public async Task StartEncryption()
    {
        if (_busy)
            return;
        if (!HasContent())
        {
            NotificationsService.Error(
                "Brak obrazu do szyfrowania.",
                "Wybierz obraz, który chcesz zaszyfrować."
            );
            return;
        }
        FileMetadata fileMetadata = ImageState.FileMetadata!;
        if (Algorithm is not { } algorithm)
        {
            NotificationsService.Error("Nie wybrano algorytmu.");
            return;
        }

        _busy = true;
        try
        {
            var result = await Task.Run(() => ImageProcessor.Encrypt(fileMetadata, algorithm.Id));
            if (!ReferenceEquals(fileMetadata, ImageState.FileMetadata))
                return;

            ImageState.SetImageMetadata(result);
            ImageState.SetFileMetadata(
                new FileMetadata.FileMetadataBuilder().FromImageMetadata(result).Build()
            );
            if (Navigation.Uri != Navigation.BaseUri)
                Navigation.NavigateTo("/");

            await SaveResult(result);
        }
        catch (ArgumentException ex)
        {
            NotificationsService.Error(ex.Message);
        }
        catch (Exception)
        {
            NotificationsService.Error("Nie udało się przetworzyć obrazu.");
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task SaveResult(ImageMetadata result)
    {
        try
        {
            bool historySaved = await Task.Run(() => HistorySingleton.Add(result));
            bool histogramSaved = await Task.Run(() => HistogramSingleton.Add(result));

            if (!historySaved)
                NotificationsService.Error("Nie udało się dodać wpisu do historii.");
            if (!histogramSaved)
                NotificationsService.Error("Nie udało się dodać histogramu.");

            if (historySaved && histogramSaved)
                NotificationsService.Info("Przetworzono obraz.");
        }
        catch (Exception)
        {
            NotificationsService.Error(
                "Nie udało się zapisać wszystkich danych do historii i histogramów."
            );
        }
        finally
        {
            ImageState.NotifyResultsChanged();
        }
    }
}
