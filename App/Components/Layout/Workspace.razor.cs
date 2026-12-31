namespace App.Components.Layout;

using Microsoft.AspNetCore.Components;

public partial class Workspace : IDisposable
{
    [Parameter, EditorRequired]
    public Type ActivePage { get; set; } = default!;

    // Keep each visited tab mounted, including its scroll position and selected image.
    private readonly HashSet<Type> _visited = [];
    private int _revision;

    protected override void OnInitialized() => ImageState.ResultsChanged += InvalidateGalleries;

    protected override void OnParametersSet() => _visited.Add(ActivePage);

    private static bool IsGallery(Type page)
    {
        return page == typeof(Pages.History) || page == typeof(Pages.Histograms);
    }

    private int GetPageVersion(Type page) => IsGallery(page) ? _revision : 0;

    private void InvalidateGalleries()
    {
        _revision++;
        _visited.RemoveWhere(page => page != ActivePage && IsGallery(page));
        StateHasChanged();
    }

    public void Dispose() => ImageState.ResultsChanged -= InvalidateGalleries;
}
