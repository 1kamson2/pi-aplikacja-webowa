namespace App.Components.Widgets;

public partial class AlgorithmWidget : Widget
{
    public override bool HasContent() => AlgorithmSingleton.Entries.Count > 0;
}
