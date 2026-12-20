namespace App.Components.Widgets;

using System.Diagnostics;
using Microsoft.AspNetCore.Components;

public partial class SaveImageWidget : Widget
{
    [Parameter]
    public bool Ready { get; set; }

    public override bool HasContent() => ImageState.FileMetadata?.FiledataEncryptedBlob is not null;

    public async Task OnClickSaveImage()
    {
        if (!HasContent())
        {
            NotificationsService.Error(
                "Nie udało się zapisać obrazu.",
                "Obraz musi zostać wcześniej zaszyfrowany."
            );
            return;
        }

        // blob contains some data
        byte[] filedataEncryptedBlob = ImageState.FileMetadata?.FiledataEncryptedBlob!;
        try
        {
            using var ms = new MemoryStream(filedataEncryptedBlob);
            var result = await CommunityToolkit.Maui.Storage.FileSaver.Default.SaveAsync(
                "zaszyfrowany_obraz.png",
                ms,
                CancellationToken.None
            );
            if (result.IsSuccessful)
                NotificationsService.Success("Zapisano obraz.");
            else if (result.Exception is not OperationCanceledException)
                NotificationsService.Error("Nie udało się zapisać obrazu.");
        }
        catch (Exception ex)
        {
            NotificationsService.Error("Błąd podczas zapisywania obrazu.");
            Debug.WriteLine(ex.Message);
        }
    }
}
