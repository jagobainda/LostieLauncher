using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.ViewModels;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Tests.Views.Dialogs;

[Collection(AvaloniaCollection.Name)]
public class WelcomeDialogTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Escape)]
    public Task Show_WithTheFocusOnTheClosedLanguageList_ClosesWithoutOpeningIt(Key key) => fixture.Dispatch(() =>
    {
        var listOpened = false;
        var closed = false;

        Show(TestData.SettingsViewModel(), (dialog, languages) =>
        {
            languages.DropDownOpened += (_, _) => listOpened = true;
            languages.Focus();
            Press(dialog, key);
            closed = !dialog.IsVisible;
        });

        closed.ShouldBeTrue();
        listOpened.ShouldBeFalse();
    });

    [Fact]
    public Task Show_WhenEscapeIsPressedOnTheOpenLanguageList_OnlyClosesTheList() => fixture.Dispatch(() =>
    {
        var afterEscape = (ListOpen: true, DialogVisible: false);

        Show(TestData.SettingsViewModel(), (dialog, languages) =>
        {
            languages.Focus();
            languages.IsDropDownOpen = true;
            Press(dialog, Key.Escape);
            afterEscape = (languages.IsDropDownOpen, dialog.IsVisible);
        });

        afterEscape.ShouldBe((false, true));
    });

    [Fact]
    public Task Show_WhenEnterIsPressedOnTheOpenLanguageList_ChangesTheLanguageAndKeepsTheDialog() => fixture.Dispatch(() =>
    {
        var settings = TestData.SettingsViewModel();
        var before = (string?)null;
        var after = (Title: (string?)null, ListOpen: true, DialogVisible: false);

        Show(settings, (dialog, languages) =>
        {
            before = dialog.TitleText.Text;
            languages.Focus();
            languages.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            languages.ContainerFromIndex(1)!.Focus();
            Press(dialog, Key.Enter);
            after = (dialog.TitleText.Text, languages.IsDropDownOpen, dialog.IsVisible);
        });

        settings.Language.ShouldBe(AppLanguage.Eng);
        after.ShouldBe((settings.Strings.WelcomeDialogTitle, false, true));
        after.Title.ShouldNotBe(before);
    });

    private static void Show(SettingsViewModel settings, Action<WelcomeDialog, LauncherComboBox> act)
    {
        var owner = new Window();
        owner.Show();
        Dispatcher.UIThread.Post(() =>
        {
            if (owner.OwnedWindows is not [WelcomeDialog dialog]) return;

            try
            {
                act(dialog, dialog.GetVisualDescendants().OfType<LauncherComboBox>().Single());
            }
            finally
            {
                dialog.Close();
            }
        });

        settings.ShouldBe(SettingsViewModel.Instance);
        WelcomeDialog.Show(owner);

        owner.Close();
    }

    private static void Press(Window window, Key key) => window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
}
