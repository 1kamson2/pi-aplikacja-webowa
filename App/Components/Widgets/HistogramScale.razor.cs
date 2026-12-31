namespace App.Components.Widgets;

using Microsoft.AspNetCore.Components;

public partial class HistogramScale
{
    [Parameter]
    public bool Logarithmic { get; set; }

    [Parameter]
    public EventCallback<bool> LogarithmicChanged { get; set; }
}
