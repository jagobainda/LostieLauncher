using Avalonia;

namespace LostieLauncher.Tests.Helpers;

[Collection(AvaloniaCollection.Name)]
public class AvaloniaApplicationFixtureTests
{
    public AvaloniaApplicationFixtureTests(AvaloniaApplicationFixture _) { }

    [Fact]
    public void Application_Current_IsInitialised()
    {
        var app = Application.Current;

        app.ShouldNotBeNull();
    }

    [Fact]
    public void Application_Current_IsTheProductionApp()
    {
        var app = Application.Current;

        app.ShouldBeOfType<App>();
    }
}
