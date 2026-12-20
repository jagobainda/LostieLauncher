using Avalonia.Controls;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Views.Components;

namespace LostieLauncher.Tests.Views.Components;

[Collection(AvaloniaCollection.Name)]
public class ContentStatusBannerTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public Task Banner_ShowsTheTextsAndTheIconOfEachActiveState(bool isOffline, bool isOutOfDate) => fixture.Dispatch(() =>
    {
        var strings = TestData.SettingsViewModel().Strings;
        var banner = new ContentStatusBanner { IsOfflineMode = isOffline, IsOutOfDateWarningVisible = isOutOfDate };
        var window = ThemedWindow.Create(banner, AppTheme.Volcarona);
        window.Show();
        List<string?> expected = [];
        if (isOffline) expected.AddRange(["CloudOffOutline", strings.OfflineModeLabel, strings.ServerMaintenanceNotificationMessage]);
        if (isOutOfDate) expected.AddRange(["CloudAlertOutline", strings.ContentOutOfDateLabel, strings.ContentOutOfDateMessage]);

        var shown = banner.GetVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible)
            .Select(control => control is LauncherIcon icon ? icon.Kind : (control as TextBlock)?.Text).OfType<string>();

        shown.ShouldBe(expected);
        (banner.DesiredSize.Height > 0).ShouldBe(isOffline || isOutOfDate);
        window.Close();
    });
}
