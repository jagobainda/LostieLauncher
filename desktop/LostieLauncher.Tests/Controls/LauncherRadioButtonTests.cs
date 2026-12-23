using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using LostieLauncher.Controls;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class LauncherRadioButtonTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(Key.Enter, false)]
    [InlineData(Key.Space, true)]
    public Task KeyPress_WhenFocused_OnlyActivatesWithSpace(Key key, bool expectedActivated) => fixture.Dispatch(() =>
    {
        var button = new LauncherRadioButton();
        var window = new Window { Content = button };
        var reachedWindow = false;
        window.KeyDown += (_, e) => reachedWindow = !e.Handled;
        window.Show();
        button.Focus();

        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);

        (button.IsChecked, reachedWindow).ShouldBe((expectedActivated, !expectedActivated));
        window.Close();
    });
}
