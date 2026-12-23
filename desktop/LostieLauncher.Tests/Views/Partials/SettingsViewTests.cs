using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using LostieLauncher.Views.Partials;

namespace LostieLauncher.Tests.Views.Partials;

[Collection(AvaloniaCollection.Name)]
public class SettingsViewTests(AvaloniaApplicationFixture fixture)
{
    public static readonly TheoryData<AppTheme> Themes = [.. Enum.GetValues<AppTheme>()];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public Task Toggle_WhenSpaceIsPressed_ChangesOnlyItsSetting(int index) => WithView((window, view, viewModel) =>
    {
        view.GetVisualDescendants().OfType<LauncherCheckBox>().ElementAt(index).Focus();

        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);

        new[] { viewModel.StartWithWindows, viewModel.StartMinimized, viewModel.AutoUpdate }.ShouldBe(Enumerable.Range(0, 3).Select(i => i == index));
    });

    [Fact]
    public Task Language_WhenChosenInItsList_ChangesTheTextsAtOnce() => WithView((_, view, viewModel) =>
    {
        var languages = view.GetVisualDescendants().OfType<LauncherComboBox>().First();
        var before = Texts(view);

        languages.SelectedItem = AppLanguage.Eng;
        Dispatcher.UIThread.RunJobs();

        before.ShouldContain(new LostieLauncher.Content.Esp().SettingsTheme);
        viewModel.Language.ShouldBe(AppLanguage.Eng);
        Texts(view).ShouldContain(new LostieLauncher.Content.Eng().SettingsTheme);
        Texts(languages).ShouldBe(["English"]);
    });

    [Fact]
    public Task Theme_WhenChosenInItsList_ChangesTheSetting() => WithView((_, view, viewModel) =>
    {
        view.GetVisualDescendants().OfType<LauncherComboBox>().Last().SelectedItem = AppTheme.Sylveon;

        viewModel.Theme.ShouldBe(AppTheme.Sylveon);
        viewModel.Theme = AppTheme.Volcarona;
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task OneDriveWarning_OnlyShowsForASyncedFolder(bool isSynced) => WithView((_, view, viewModel) =>
    {
        viewModel.IsDownloadDirectoryOneDriveSynced = isSynced;

        view.GetVisualDescendants().OfType<WrappingTextBlock>().Single().IsEffectivelyVisible.ShouldBe(isSynced);
    });

    [Fact]
    public Task GamesFolder_WhenThePointerIsPastItsText_StillHasItsToolTip() => WithView((window, view, viewModel) =>
    {
        var folder = view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == viewModel.GamesRootDirectory);

        window.MouseMove(folder.TranslatePoint(new Point(folder.Bounds.Width - 5, 5), window)!.Value);

        (folder.IsPointerOver, ToolTip.GetTip(folder)).ShouldBe((true, "C:\\Games"));
    });

    [Theory]
    [MemberData(nameof(Themes))]
    public Task View_WithEveryTheme_ResolvesItsBrushes(AppTheme theme) => WithView((window, view, viewModel) =>
    {
        window.ChangeTheme(theme);
        viewModel.StartMinimized = true;
        Dispatcher.UIThread.RunJobs();
        ISolidColorBrush Brush(string key) => (ISolidColorBrush)window.FindResource(key)!;
        var iconBrush = Brush("SecondaryFgDimBrush");
        IBrush?[] textBrushes = [Brush("SecondaryFgBrush"), iconBrush, Brush("PrimaryFgBrush")];

        view.GetVisualDescendants().OfType<TextBlock>().ShouldAllBe(text => textBrushes.Contains(text.Foreground));
        view.GetVisualDescendants().OfType<LauncherIcon>().ShouldAllBe(icon => icon.Foreground == iconBrush);
    }, theme);

    private static List<string?> Texts(Control root) => [.. root.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text)];

    private Task WithView(Action<Window, SettingsView, SettingsViewModel> act, AppTheme theme = AppTheme.Volcarona) => fixture.Dispatch(() =>
    {
        var windowsStartupService = Substitute.For<IWindowsStartupService>();
        windowsStartupService.Enable().Returns(true);
        var viewModel = TestData.SettingsViewModel(windowsStartupService: windowsStartupService);
        viewModel.GamesRootDirectory = "C:\\Games";
        var view = new SettingsView { DataContext = viewModel };
        var window = ThemedWindow.Create(view, theme);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        act(window, view, viewModel);

        window.Close();
    });
}
