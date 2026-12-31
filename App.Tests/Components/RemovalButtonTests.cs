using App.Components.Widgets;
using Bunit;
using Xunit;

namespace App.Tests.Components;

public class RemovalButtonTests : WidgetTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemovalButton_IconOnly_KeepsLabel(bool iconOnly)
    {
        var view = Render<RemovalButton>(p =>
            p.Add(c => c.Label, "Usuń wpis")
                .Add(c => c.Question, "Usunąć wpis?")
                .Add(c => c.IconOnly, iconOnly)
        );

        var button = view.Find("button");
        Assert.Equal("Usuń wpis", button.GetAttribute("aria-label"));
        Assert.Equal(iconOnly ? "" : "Usuń wpis", button.TextContent.Trim());
        Assert.Equal("Usunąć wpis?", view.Find("dialog p").TextContent);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void RemovalButton_Confirmed_InvokesOnRemove(bool confirm, int expected)
    {
        JSInterop.Setup<bool>("confirmRemoval", _ => true).SetResult(confirm);
        int calls = 0;
        void OnRemove() => calls++;

        var view = Render<RemovalButton>(p =>
            p.Add(c => c.Label, "Usuń")
                .Add(c => c.Question, "Usunąć wpis?")
                .Add(c => c.OnRemove, OnRemove)
        );

        view.Find("button").Click();
        JSInterop.VerifyInvoke("confirmRemoval");
        Assert.Equal(expected, calls);
    }
}
