using Microsoft.AspNetCore.Components.Web;

namespace App.Components.Pages;

using Shared;

public partial class Home : BasePage
{
    public Home()
    {
        Destination = "/control-panel";
    }

    public override async Task OnMouseScroll(WheelEventArgs e)
    {
        if (e.DeltaY > 0 && !e.CtrlKey)
        {
            await NavigateIfPageFits();
        }
    }

    public override async Task OnKeyboardKeyClicked(KeyboardEventArgs e)
    {
        if (e.Key == "ArrowDown")
            await NavigateIfPageFits();
    }
}
