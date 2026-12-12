namespace App.Components.Widgets;

public partial class AlgorithmPopupWidget : Widget
{
    public override bool HasContent() => AlgorithmSingleton.Entries.Count > 0;
}
