using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using LostieLauncher.Views.Components;
using LostieLauncher.Views.Partials;

namespace LostieLauncher.Tests.Views.Partials;

[Collection(AvaloniaCollection.Name)]
public class HomeViewTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(true, 0, 0, "NewsCardSkeleton,NotificationCardSkeleton")]
    [InlineData(false, 0, 0, "")]
    [InlineData(false, 2, 0, "NewsCardComponent")]
    [InlineData(false, 0, 2, "NotificationCardComponent")]
    [InlineData(false, 2, 2, "NewsCardComponent,NotificationCardComponent")]
    public Task Content_ForEachState_ShowsOnlyItsCards(bool isLoading, int news, int notifications, string expected) => WithView((view, viewModel) =>
    {
        SetContent(viewModel, news, notifications);
        viewModel.IsLoading = isLoading;
        Dispatcher.UIThread.RunJobs();

        var cards = Visible<UserControl>(view).Where(card => card is not ContentStatusBanner).Select(card => card.GetType().Name).Distinct();

        string.Join(',', cards).ShouldBe(expected);
    });

    [Theory]
    [InlineData(0, 0, false, "HomeNoContent")]
    [InlineData(0, 0, true, "HomeContentUnavailable")]
    [InlineData(2, 0, false, "HomeNews,HomeNotifications,HomeNoContent")]
    [InlineData(0, 2, false, "HomeNews,HomeNoContent,HomeNotifications")]
    public Task Texts_WithoutContent_ExplainWhatIsMissing(int news, int notifications, bool isStale, string expected) => WithView((view, viewModel) =>
    {
        SetContent(viewModel, news, notifications);
        viewModel.IsContentStale = isStale;
        Dispatcher.UIThread.RunJobs();

        var texts = Visible<TextBlock>(view).Where(text => text.FindAncestorOfType<UserControl>() == view).Select(text => text.Text);

        texts.ShouldBe(expected.Split(',').Select(name => (string?)Strings.GetType().GetProperty(name)!.GetValue(Strings)));
    });

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public Task Banner_WithContent_FollowsTheConnectionState(bool isOffline, bool isStale, bool expected) => WithView((view, viewModel) =>
    {
        SetContent(viewModel, news: 1, notifications: 1);
        (viewModel.IsOfflineMode, viewModel.IsContentStale) = (isOffline, isStale);
        Dispatcher.UIThread.RunJobs();

        var banner = view.GetVisualDescendants().OfType<ContentStatusBanner>().Single();

        (banner.Bounds.Height > 0).ShouldBe(expected);
    });

    private static LostieLauncher.Content.IStrings Strings => SettingsViewModel.Instance.Strings;

    private static IEnumerable<T> Visible<T>(Control view) where T : Control => view.GetVisualDescendants().OfType<T>().Where(control => control.IsEffectivelyVisible);

    private static void SetContent(HomeViewModel viewModel, int news, int notifications)
    {
        viewModel.IsLoading = false;
        viewModel.News = [.. Enumerable.Range(0, news).Select(i => new NewsItem { Title = $"News {i}", Tag = "Tag" })];
        viewModel.Notifications = [.. Enumerable.Range(0, notifications).Select(i => new NotificationItem { Title = $"Notification {i}" })];
    }

    private Task WithView(Action<HomeView, HomeViewModel> act) => fixture.Dispatch(() =>
    {
        var contentService = Substitute.For<IContentService>();
        contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(new HomeContent());
        using var viewModel = new HomeViewModel(contentService, Substitute.For<ITwitchLiveService>(), TestData.SettingsViewModel());
        var view = new HomeView { DataContext = viewModel };
        var window = ThemedWindow.Create(view, AppTheme.Volcarona);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        act(view, viewModel);

        window.Close();
    });
}
