namespace App.Components.Widgets;

using Core.Histogram;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

public partial class HistogramViewer
{
    [Parameter]
    public IReadOnlyList<HistogramEntry> Entries { get; set; } = [];

    private static readonly HistogramChannel[] Channels = Enum.GetValues<HistogramChannel>();
    private static readonly int[] BinCounts = [32, 64, 128, 256];
    private int _binCount = 64;
    private ElementReference _dialog;
    private int _index = -1;
    private bool _showResult;
    private HistogramChannel _channel = HistogramChannel.RGB;
    private bool _logarithmic;
    private bool _showRequested;

    public void Open(int index, bool result, bool logarithmic)
    {
        _index = index;
        _showResult = result;
        _logarithmic = logarithmic;
        _showRequested = true;
        StateHasChanged();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_showRequested)
        {
            _showRequested = false;
            await JS.InvokeVoidAsync("showGallery", _dialog);
        }
    }

    private void Move(int offset)
    {
        if (Entries.Count > 0)
            _index = Math.Clamp(_index + offset, 0, Entries.Count - 1);
    }

    private void HandleKey(KeyboardEventArgs args)
    {
        if (args.Key == "ArrowLeft")
            Move(-1);
        else if (args.Key == "ArrowRight")
            Move(1);
    }
}
