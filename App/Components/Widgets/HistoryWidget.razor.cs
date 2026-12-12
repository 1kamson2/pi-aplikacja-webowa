namespace App.Components.Widgets;

public partial class HistoryWidget : Widget
{
    public override bool HasContent() => HistorySingleton.Entries.Count > 0;
}
