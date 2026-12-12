using App.Components.Pages.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace App.Components.Pages;

public partial class ControlPanel : BasePage
{
    private WidgetType? _popup;
    private ElementReference _dialog;
    private bool _focusDialog;

    private string PopupTitle =>
        _popup switch
        {
            WidgetType.History => "Historia szyfrowania",
            WidgetType.Histograms => "Histogramy",
            WidgetType.Algorithms => "Algorytmy",
            _ => string.Empty,
        };

    public ControlPanel()
    {
        Destination = "/";
    }

    private void OpenWidget(WidgetPayload payload)
    {
        _popup = payload.Type;
        _focusDialog = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusDialog && _popup is not null)
        {
            _focusDialog = false;
            await _dialog.FocusAsync();
        }
    }

    private void CloseWidget() => _popup = null;

    public override async Task OnMouseScroll(WheelEventArgs e)
    {
        // Turn off scrolling when a popup is open, to avoid accidental navigation.
        if (_popup is null && e.DeltaY < 0 && !e.CtrlKey)
            await NavigateIfPageFits();
    }

    public override async Task OnKeyboardKeyClicked(KeyboardEventArgs e)
    {
        // Turn off keyboard navigation when a popup is open, to avoid accidental navigation.
        if (e.Key == "Escape")
            CloseWidget();
        else if (_popup is null && e.Key == "ArrowUp")
            await NavigateIfPageFits();
    }
}
