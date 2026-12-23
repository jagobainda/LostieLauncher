using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Models;
using LostieLauncher.ViewModels;
using LostieLauncher.Views.Components;
using LostieLauncher.Views.Partials;

namespace LostieLauncher.Tests.Views.Partials;

[Collection(AvaloniaCollection.Name)]
public class FaqsViewTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData("", false, true)]
    [InlineData("", true, false)]
    [InlineData("la", false, false)]
    [InlineData("la", true, false)]
    public Task Placeholder_OnlyShowsWithoutTextAndWithoutFocus(string search, bool isFocused, bool expected) => WithView((_, view, viewModel) =>
    {
        viewModel.SearchText = search;
        if (isFocused) view.SearchBox.Focus();

        view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == Strings.FaqsSearchPlaceholder).IsVisible.ShouldBe(expected);
    });

    [Fact]
    public Task Search_WhenTyped_FiltersAndHighlightsTheQuestions() => WithView((window, view, viewModel) =>
    {
        var all = Cards(view).Count;
        view.SearchBox.Focus();

        window.KeyTextInput("bibl");
        Dispatcher.UIThread.RunJobs();

        viewModel.SearchText.ShouldBe("bibl");
        Cards(view).Count.ShouldBeInRange(1, all - 1);
        Cards(view).ShouldAllBe(card => card.Highlight == "bibl" && card.IsExpanded);
    });

    [Fact]
    public Task Search_WithoutResults_ShowsTheEmptyStateInsteadOfTheList() => WithView((_, view, viewModel) =>
    {
        viewModel.SearchText = "zzz";
        Dispatcher.UIThread.RunJobs();

        view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == Strings.FaqsNoResults).IsEffectivelyVisible.ShouldBeTrue();
        view.GetVisualDescendants().OfType<ScrollViewer>().Single(scroller => scroller.Content is ItemsControl).IsVisible.ShouldBeFalse();
    });

    [Fact]
    public Task ClearButton_OnlyShowsWithTextAndEmptiesIt() => WithView((window, view, viewModel) =>
    {
        var clear = view.GetVisualDescendants().OfType<Button>().Single(button => button.Command == viewModel.ClearSearchCommand);
        var visibleWithoutText = clear.IsVisible;
        viewModel.SearchText = "la";
        Dispatcher.UIThread.RunJobs();
        var visibleWithText = clear.IsVisible;

        Click(window, clear, new Point(12, 12));

        (visibleWithoutText, visibleWithText, clear.IsVisible, viewModel.SearchText).ShouldBe((false, true, false, ""));
    });

    [Theory]
    [InlineData(20, true)]
    [InlineData(4, false)]
    [InlineData(36, false)]
    public Task SearchField_WhenClicked_OnlyTakesTheFocusOnTheTextLineAsInWpf(double y, bool expected) => WithView((window, view, _) =>
    {
        var field = view.SearchBox.FindAncestorOfType<Border>()!;

        Click(window, field, new Point(200, y));

        view.SearchBox.IsFocused.ShouldBe(expected);
    });

    private static LostieLauncher.Content.IStrings Strings => SettingsViewModel.Instance.Strings;

    private static List<FaqCardComponent> Cards(FaqsView view) => [.. view.GetVisualDescendants().OfType<FaqCardComponent>()];

    private static void Click(Window window, Control target, Point position)
    {
        var point = target.TranslatePoint(position, window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
    }

    private Task WithView(Action<Window, FaqsView, FaqsViewModel> act) => fixture.Dispatch(() =>
    {
        var viewModel = new FaqsViewModel(TestData.SettingsViewModel());
        var view = new FaqsView { DataContext = viewModel };
        var window = ThemedWindow.Create(view, AppTheme.Volcarona);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        act(window, view, viewModel);

        window.Close();
    });
}
