namespace App.Components.Layout;

public partial class MainLayout : IDisposable
{
    protected override void OnInitialized()
    {
        ImageState.Changed += StateHasChanged;
        AlgorithmSingleton.SelectionChanged += StateHasChanged;
    }

    public void Dispose()
    {
        ImageState.Changed -= StateHasChanged;
        AlgorithmSingleton.SelectionChanged -= StateHasChanged;
    }
}
