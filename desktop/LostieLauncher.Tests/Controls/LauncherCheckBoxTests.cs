using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using LostieLauncher.Controls;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class LauncherCheckBoxTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(Key.Enter, false, false)]
    [InlineData(Key.Enter, true, true)]
    [InlineData(Key.Space, false, true)]
    [InlineData(Key.Space, true, false)]
    [InlineData(Key.OemPlus, false, true)]
    [InlineData(Key.OemPlus, true, true)]
    [InlineData(Key.Add, false, true)]
    [InlineData(Key.OemMinus, true, false)]
    [InlineData(Key.OemMinus, false, false)]
    [InlineData(Key.Subtract, true, false)]
    public Task KeyPress_WhenFocused_TogglesWithSpaceAndSetsTheStateWithPlusAndMinus(Key key, bool isChecked, bool expected) => fixture.Dispatch(() =>
    {
        var checkBox = new LauncherCheckBox { IsChecked = isChecked };
        var window = new Window { Content = checkBox };
        window.Show();
        checkBox.Focus();

        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);

        checkBox.IsChecked.ShouldBe(expected);
        window.Close();
    });
}
