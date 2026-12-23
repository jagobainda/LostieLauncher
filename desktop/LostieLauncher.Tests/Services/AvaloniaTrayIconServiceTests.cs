using Avalonia;
using Avalonia.Controls;
using LostieLauncher.Models;
using LostieLauncher.Services;

namespace LostieLauncher.Tests.Services;

[Collection(AvaloniaCollection.Name)]
public class AvaloniaTrayIconServiceTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task Initialize_AddsTheIconWithItsTooltipAndMenu() => fixture.Dispatch(() =>
    {
        using var sut = new AvaloniaTrayIconService(TestData.SettingsViewModel());

        sut.Initialize(() => { }, () => { });

        var trayIcon = InstalledIcon();
        trayIcon.Icon.ShouldNotBeNull();
        trayIcon.ToolTipText.ShouldBe("Lostie Launcher");
        MenuHeaders(trayIcon).ShouldBe(["Abrir", "-", "Salir"]);
        TrayIcon.SetIcons(Application.Current!, null);
    });

    [Fact]
    public Task Initialize_WhenTheLanguageChanges_UpdatesTheMenuTextUntilDisposed() => fixture.Dispatch(() =>
    {
        var settings = TestData.SettingsViewModel();
        var sut = new AvaloniaTrayIconService(settings);
        sut.Initialize(() => { }, () => { });
        var trayIcon = InstalledIcon();

        settings.Language = AppLanguage.Eng;
        var afterChange = MenuHeaders(trayIcon);
        sut.Dispose();
        settings.Language = AppLanguage.Esp;

        afterChange.ShouldBe(["Open", "-", "Exit"]);
        MenuHeaders(trayIcon).ShouldBe(afterChange);
        TrayIcon.SetIcons(Application.Current!, null);
    });

    [Fact]
    public Task Initialize_WhenAMenuItemIsClicked_RunsItsAction() => fixture.Dispatch(() =>
    {
        var actions = new List<string>();
        using var sut = new AvaloniaTrayIconService(TestData.SettingsViewModel());
        sut.Initialize(() => actions.Add("restore"), () => actions.Add("exit"));
        var items = InstalledIcon().Menu!.Items;

        ((INativeMenuItemExporterEventsImplBridge)items[0]).RaiseClicked();
        ((INativeMenuItemExporterEventsImplBridge)items[2]).RaiseClicked();

        actions.ShouldBe(["restore", "exit"]);
        TrayIcon.SetIcons(Application.Current!, null);
    });

    private static TrayIcon InstalledIcon() => TrayIcon.GetIcons(Application.Current!).ShouldNotBeNull().ShouldHaveSingleItem();

    private static string?[] MenuHeaders(TrayIcon trayIcon) =>
        [.. trayIcon.Menu!.Items.Select(item => item is NativeMenuItemSeparator ? "-" : ((NativeMenuItem)item).Header)];
}
