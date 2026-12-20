namespace App.Components.Widgets;

using System.Globalization;
using System.Text;
using Core.Histogram;
using Microsoft.AspNetCore.Components;

public enum HistogramChannel
{
    RGB,
    R,
    G,
    B,
}

public partial class HistogramPlot
{
    [Parameter, EditorRequired]
    public HistogramCounts Counts { get; set; }

    [Parameter]
    public HistogramChannel Channel { get; set; } = HistogramChannel.RGB;

    [Parameter]
    public bool Compact { get; set; }

    [Parameter]
    public bool Logarithmic { get; set; }

    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
    private readonly List<(HistogramChannel Channel, string Points)> _curves = new();
    private readonly SortedSet<int> _ticks = new();
    private int _maxCount;
    private double _scaleMaximum;
    private (HistogramCounts, HistogramChannel, bool, bool)? _lastPlot;

    protected override void OnParametersSet()
    {
        var plot = (Counts, Channel, Compact, Logarithmic);
        if (_lastPlot.Equals(plot))
            return;

        _lastPlot = plot;
        var channels = GetChannels();
        _maxCount = channels.Max(channel => channel.Counts.Max());
        _scaleMaximum = Scale(Math.Max(1, _maxCount));
        UpdateTicks();

        _curves.Clear();
        foreach (var channel in channels)
            _curves.Add((channel.Name, CreatePoints(channel.Counts)));
    }

    private List<(HistogramChannel Name, int[] Counts)> GetChannels()
    {
        var channels = new List<(HistogramChannel, int[])>();
        if (Channel is HistogramChannel.RGB or HistogramChannel.R)
            channels.Add((HistogramChannel.R, Counts.Red));
        if (Channel is HistogramChannel.RGB or HistogramChannel.G)
            channels.Add((HistogramChannel.G, Counts.Green));
        if (Channel is HistogramChannel.RGB or HistogramChannel.B)
            channels.Add((HistogramChannel.B, Counts.Blue));

        return channels;
    }

    private void UpdateTicks()
    {
        _ticks.Clear();
        int steps = Compact ? 2 : 4;
        for (int i = 0; i <= steps; i++)
        {
            double level = _scaleMaximum * i / steps;
            double count = Logarithmic ? Math.Exp(level) - 1 : level;
            _ticks.Add((int)Math.Round(count));
        }
    }

    private string CreatePoints(int[] counts)
    {
        var points = new StringBuilder("0,100 ");
        for (int i = 0; i < counts.Length; i++)
        {
            double y = 100 - HeightInPercent(counts[i]);
            points.Append(CultureInfo.InvariantCulture, $"{i},{y:0.###} ");
        }
        return points.Append("255,100").ToString();
    }

    private double Scale(int count) => Logarithmic ? Math.Log(1d + count) : count;

    private double HeightInPercent(int count) => 100 * Scale(count) / _scaleMaximum;

    private string TickPosition(int count) =>
        HeightInPercent(count).ToString("0.###", CultureInfo.InvariantCulture);
}
