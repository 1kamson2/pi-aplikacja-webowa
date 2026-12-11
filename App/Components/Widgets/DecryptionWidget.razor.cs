namespace App.Components.Widgets;

using Core.Algorithm;
using Core.Database;
using Core.Histogram;
using Core.History;
using Core.Image.Processing;
using Core.Utility;
using Microsoft.AspNetCore.Components;
using Microsoft.Data.Sqlite;
using Microsoft.JSInterop;
using Pages.Shared;

public sealed partial class DecryptionWidget : BaseWidget<WidgetPayload>
{
    public override WidgetPayload InitializePayload()
    {
        WidgetPayload payload = new();
        payload.Type = InstanceType;
        payload.Action = ActionType;
        return payload;
    }

    public override bool HasContent() =>
        ImageState.FileMetadata?.FiledataEncryptedBlob is not null
        && ImageState.ImageMetadata?.FiledataEncryptedBlob is not null;

    public void StartDecryption()
    {
        if (!HasContent())
        {
            NotificationsService.Error("Brak obrazu do odszyfrowania.");
            return;
        }

        if (AlgorithmSingleton.SelectedAlgorithm is null)
        {
            NotificationsService.Error("Nie wybrano algortymu.");
            return;
        }
        ImageMetadata imageMetadata;
        try
        {
            imageMetadata = ImageProcessor.Decrypt(
                ImageState.FileMetadata,
                ImageState.ImageMetadata.Key.Value!,
                AlgorithmSingleton.SelectedAlgorithm.Id!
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
        bool successFiledata = true;
        bool successImageMetadata = true;

        if (!successFiledata)
        {
            NotificationsService.Error("Metadane pliku są niepoprawne.");
            return;
        }

        if (!successImageMetadata)
        {
            NotificationsService.Error("Metadane obrazu są niepoprawne.");
            return;
        }
        return;
    }
}
