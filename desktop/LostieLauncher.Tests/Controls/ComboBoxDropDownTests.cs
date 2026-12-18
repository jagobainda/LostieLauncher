using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class ComboBoxDropDownTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task SettingsComboBox_WhenShown_LimitsTheDropDownToAThirdOfThePrimaryScreen() => fixture.Dispatch(() =>
    {
        var comboBox = CreateComboBox();
        var window = CreateWindow(comboBox);
        window.Show();

        var primary = window.Screens.Primary.ShouldNotBeNull();

        ComboBoxDropDown.GetIsEnabled(comboBox).ShouldBeTrue();
        comboBox.MaxDropDownHeight.ShouldBe(primary.Bounds.Height / primary.Scaling / 3);
        window.Close();
    });

    [Fact]
    public Task SettingsComboBox_WithLocalMaxDropDownHeight_KeepsTheLocalValue() => fixture.Dispatch(() =>
    {
        var comboBox = CreateComboBox();
        comboBox.MaxDropDownHeight = 200;
        var window = CreateWindow(comboBox);
        window.Show();

        comboBox.MaxDropDownHeight.ShouldBe(200);
        window.Close();
    });

    [Fact]
    public Task SettingsComboBox_WithTheBehaviorDisabled_KeepsTheDefaultMaxDropDownHeight() => fixture.Dispatch(() =>
    {
        var comboBox = CreateComboBox();
        ComboBoxDropDown.SetIsEnabled(comboBox, false);
        var window = CreateWindow(comboBox);
        window.Show();

        comboBox.MaxDropDownHeight.ShouldBe(ComboBox.MaxDropDownHeightProperty.GetDefaultValue(typeof(ComboBox)));
        window.Close();
    });

    [Fact]
    public Task SettingsComboBox_WhenOpened_StartsTheDropDownAboveItsRestingPosition() => fixture.Dispatch(() =>
    {
        var comboBox = CreateComboBox();
        var window = CreateWindow(comboBox);
        window.Show();
        var border = comboBox.GetVisualDescendants().OfType<Popup>().ShouldHaveSingleItem().Child.ShouldNotBeNull()
            .GetSelfAndVisualDescendants().OfType<Border>().First(candidate => candidate.Name == "PopupBorder");
        var transform = border.RenderTransform.ShouldBeOfType<TranslateTransform>();

        comboBox.IsDropDownOpen = true;
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();

        transform.Y.ShouldBeLessThan(0);
        transform.Y.ShouldBeGreaterThanOrEqualTo(-(border.Bounds.Height + border.Margin.Top + border.Margin.Bottom));
        comboBox.IsDropDownOpen = false;
        window.Close();
    });

    private static ComboBox CreateComboBox() => new()
    {
        Theme = (ControlTheme)Application.Current!.FindResource("SettingsComboBoxStyle")!,
        ItemContainerTheme = (ControlTheme)Application.Current!.FindResource("SettingsComboBoxItemStyle")!,
        ItemsSource = new[] { "Español", "English", "Français" },
        SelectedIndex = 0
    };

    private static Window CreateWindow(Control content)
    {
        var window = new Window { Width = 300, Height = 300, Content = content };
        window.Resources.MergedDictionaries.Add(new ResourceInclude((Uri?)null) { Source = new Uri($"avares://LostieLauncher/Themes/{AppSettings.DefaultTheme}.axaml") });
        return window;
    }
}
