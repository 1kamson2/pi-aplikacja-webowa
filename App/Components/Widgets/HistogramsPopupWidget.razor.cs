namespace App.Components.Widgets;

using Core.Histogram;

public partial class HistogramsPopupWidget : Widget
{
    private IReadOnlyList<HistogramEntry> _entries = [];
    private bool _logarithmic;
    private HistogramViewer _viewer = null!;

    protected override void OnInitialized() => _entries = HistogramSingleton.Entries;

    public override bool HasContent() => _entries.Count > 0;

    private void TryRemove(string hash)
    {
        if (HistogramSingleton.Remove(hash))
        {
            _entries = HistogramSingleton.Entries;
            NotificationsService.Info("Usunięto parę histogramów.");
        }
    }

    private void Clear()
    {
        if (HistogramSingleton.Clear())
            _entries = [];
    }
}
