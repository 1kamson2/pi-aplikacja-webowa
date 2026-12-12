namespace App.Components.Widgets;

public partial class HistogramsWidget : Widget
{
    public override bool HasContent() => HistogramSingleton.Entries.Count > 0;
}
