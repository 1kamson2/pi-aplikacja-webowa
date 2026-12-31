using App.Components.Widgets;
using Bunit;
using Core.Histogram;
using Xunit;

namespace App.Tests.Components;

public class HistogramPlotTests : WidgetTests
{
    private readonly HistogramCounts _counts = HistogramCounts.FromPixels([0, 100, 255, 255]);

    [Theory]
    [InlineData(HistogramChannel.RGB, "RGB")]
    [InlineData(HistogramChannel.R, "R")]
    [InlineData(HistogramChannel.G, "G")]
    [InlineData(HistogramChannel.B, "B")]
    public void HistogramPlot_Channel_DisplaysSelectedChannels(HistogramChannel channel, string expected)
    {
        var plot = Render<HistogramPlot>(p =>
            p.Add(c => c.Counts, _counts).Add(c => c.Channel, channel)
        );

        var lines = plot.FindAll("polyline");
        Assert.Equal(expected.Length, lines.Count);
        for (int i = 0; i < lines.Count; i++)
        {
            Assert.Equal(expected[i].ToString(), lines[i].GetAttribute("class"));
        }
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public void HistogramPlot_Compact_HidesAxisTitles(bool compact, int expected)
    {
        var plot = Render<HistogramPlot>(p =>
            p.Add(c => c.Counts, _counts).Add(c => c.Compact, compact)
        );
        Assert.Equal(expected, plot.FindAll(".x-title, .y-title").Count);
    }

    [Fact]
    public void HistogramPlot_BinCount_GroupsAdjacentValues()
    {
        var counts = HistogramCounts.FromPixels([0, 0, 0, 255, 4, 4, 4, 255]);
        var plot = Render<HistogramPlot>(p =>
            p.Add(c => c.Counts, counts).Add(c => c.BinCount, 64)
        );
        Assert.StartsWith("0,100 0,0 1,0 1,0 2,0 ", plot.Find("polyline").GetAttribute("points"));

        plot.Render(p => p.Add(c => c.Counts, counts).Add(c => c.BinCount, 32));
        Assert.StartsWith(
            "0,100 0,0 1,0 1,100 2,100 ",
            plot.Find("polyline").GetAttribute("points")
        );
    }

    [Fact]
    public void HistogramPlot_ChannelChange_RemovesPreviousChannels()
    {
        var plot = Render<HistogramPlot>(p => p.Add(c => c.Counts, _counts));
        plot.Render(p => p.Add(c => c.Counts, _counts).Add(c => c.Channel, HistogramChannel.G));

        var line = Assert.Single(plot.FindAll("polyline"));
        Assert.Equal("G", line.GetAttribute("class"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HistogramPlot_EmptyHistogram_HasValidCoordinates(bool logarithmic)
    {
        var plot = Render<HistogramPlot>(p =>
            p.Add(c => c.Counts, new HistogramCounts()).Add(c => c.Logarithmic, logarithmic)
        );
        Assert.DoesNotContain("NaN", plot.Markup);
        Assert.DoesNotContain("Infinity", plot.Markup);
    }

    [Fact]
    public void HistogramPlot_IdenticalChannels_UsesDifferentLineStyles()
    {
        var gray = HistogramCounts.FromPixels([40, 40, 40, 255]);
        var plot = Render<HistogramPlot>(p => p.Add(c => c.Counts, gray));
        var patterns = plot.FindAll("polyline")
            .Select(line => line.GetAttribute("stroke-dasharray"));
        Assert.Equal(3, patterns.Distinct().Count());
    }
}
