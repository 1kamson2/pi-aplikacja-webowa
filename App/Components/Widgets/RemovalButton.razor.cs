namespace App.Components.Widgets;

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

public partial class RemovalButton
{
    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string Question { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public EventCallback OnRemove { get; set; }

    [Parameter]
    public bool IconOnly { get; set; }

    private ElementReference _dialog;

    private async Task Confirm()
    {
        if (await JS.InvokeAsync<bool>("confirmRemoval", _dialog))
            await OnRemove.InvokeAsync();
    }
}
