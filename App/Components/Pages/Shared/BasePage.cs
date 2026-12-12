using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace App.Components.Pages.Shared;

public abstract partial class BasePage : ComponentBase
{
    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    protected string Destination { get; init; } = "/";

    protected async Task NavigateIfPageFits()
    {
        if (await JS.InvokeAsync<bool>("workspaceFits"))
            NavigationManager.NavigateTo(Destination);
    }

    public abstract Task OnMouseScroll(WheelEventArgs e);
    public abstract Task OnKeyboardKeyClicked(KeyboardEventArgs e);
}
