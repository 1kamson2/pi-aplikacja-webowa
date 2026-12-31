using App.Services;
using Bunit;
using Tests;
using Xunit;

namespace App.Tests.Components;

// All widgets use the same static database path.
[Collection("Widgets")]
public abstract class WidgetTests : BunitContext, IClassFixture<TestDatabase>
{
    protected WidgetTests() => Services.AddApplicationServices();
}
