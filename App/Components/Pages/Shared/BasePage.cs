using Microsoft.AspNetCore.Components;

namespace App.Components.Pages.Shared;

public abstract partial class BasePage : ComponentBase
{
    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;
}
