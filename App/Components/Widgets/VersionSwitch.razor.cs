namespace App.Components.Widgets;

using Microsoft.AspNetCore.Components;

public partial class VersionSwitch
{
    [Parameter]
    public bool Result { get; set; }

    [Parameter]
    public EventCallback<bool> ResultChanged { get; set; }
}
