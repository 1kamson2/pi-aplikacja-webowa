namespace App.Components.Widgets;

public partial class HistoryPopupWidget : Widget
{
    public override bool HasContent() => HistorySingleton.Entries.Count > 0;

    public void TryRemove(string? hash)
    {
        if (hash is not null && HistorySingleton.Remove(hash))
            NotificationsService.Info("Usunięto historię.");
    }
}
