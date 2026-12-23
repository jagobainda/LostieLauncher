using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Utils;
using LostieLauncher.Views.Components;

namespace LostieLauncher.Tests.Views.Components;

[Collection(AvaloniaCollection.Name)]
public class FaqCardComponentTests(AvaloniaApplicationFixture fixture)
{
    private const string Url = "https://lostie.example/2026/descarga";

    [Fact]
    public Task Header_WhenPressedAnywhereWithTheLeftButton_TogglesTheAnswerAndTheArrow() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Answer");
        var chevron = card.GetVisualDescendants().OfType<LauncherIcon>().Single(icon => icon.Kind == "ChevronDown");
        var answer = card.AnswerText;
        var collapsed = (card.IsExpanded, answer.IsEffectivelyVisible, chevron.RenderTransform?.Value ?? Matrix.Identity);

        window.MouseDown(new Point(3, 3), MouseButton.Left);
        window.UpdateLayout();
        var expanded = (card.IsExpanded, answer.IsEffectivelyVisible, chevron.RenderTransform!.Value.M11);
        window.MouseUp(new Point(3, 3), MouseButton.Left);
        window.MouseDown(Center(window, card.QuestionText), MouseButton.Left);

        collapsed.ShouldBe((false, false, Matrix.Identity));
        expanded.ShouldBe((true, true, -1));
        card.IsExpanded.ShouldBeFalse();
        (chevron.RenderTransform?.Value ?? Matrix.Identity).ShouldBe(Matrix.Identity);
        window.Close();
    });

    [Theory]
    [InlineData(MouseButton.Right)]
    [InlineData(MouseButton.Middle)]
    public Task Header_WhenPressedWithAnotherButton_DoesNothing(MouseButton button) => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Answer");

        window.MouseDown(Center(window, card.QuestionText), button);

        card.IsExpanded.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task Answer_WhenPressed_DoesNotCollapseTheCard() => fixture.Dispatch(() =>
    {
        var (window, card) = Show($"Answer with {Url}");
        card.IsExpanded = true;
        window.UpdateLayout();

        window.MouseDown(Center(window, card.AnswerText.Links.Single()), MouseButton.Left);
        window.MouseUp(default, MouseButton.Left);
        window.MouseDown(card.AnswerText.TranslatePoint(new Point(4, 8), window)!.Value, MouseButton.Left);

        card.IsExpanded.ShouldBeTrue();
        window.Close();
    });

    [Fact]
    public Task IsExpanded_WhenBound_IsTwoWayAndKeepsTheBindingAfterAPress() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Answer");
        var source = new CheckBox { IsChecked = false };
        card.Bind(FaqCardComponent.IsExpandedProperty, new Binding(nameof(CheckBox.IsChecked)) { Source = source });

        window.MouseDown(Center(window, card.QuestionText), MouseButton.Left);
        var afterPress = source.IsChecked;
        source.IsChecked = false;

        afterPress.ShouldBe(true);
        card.IsExpanded.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task Highlight_MarksTheTermInTheQuestionTheAnswerAndTheLinks() => fixture.Dispatch(() =>
    {
        var (window, card) = Show($"La DESCÁRGA está en {Url}, descarga ya");

        card.Highlight = " descarga ";

        var accent = window.FindResource("PrimaryFgBrush");
        Highlighted(Question(card)).Select(run => ((Run)run).Text).ShouldBe(["descarga"]);
        Highlighted(Answer(card)).Select(run => ((Run)run).Text).ShouldBe(["DESCÁRGA", "descarga", "descarga"]);
        Highlighted(Answer(card)).ShouldAllBe(run => run.Foreground == accent && run.TextDecorations == TextDecorations.Underline);
        Answer(card).Inlines!.Text.ShouldBe(LineBreakHints.Add(card.Answer));
        card.AnswerText.Links.ShouldHaveSingleItem();
        window.Close();
    });

    [Fact]
    public Task Highlight_InsideALink_FollowsTheColorOfTheLink() => fixture.Dispatch(() =>
    {
        var (window, card) = Show(Url);
        card.IsExpanded = true;
        card.Highlight = "2026/desc";
        window.UpdateLayout();

        window.MouseMove(Center(window, card.AnswerText.Links.Single()));

        Highlighted(Answer(card)).ShouldHaveSingleItem();
        Answer(card).Inlines!.ShouldAllBe(run => run.Foreground == window.FindResource("PrimaryFgHoverBrush"));
        window.Close();
    });

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public Task Highlight_WhenCleared_RemovesTheMarks(string? term) => fixture.Dispatch(() =>
    {
        var (window, card) = Show("La descarga");
        card.Highlight = "descarga";

        card.Highlight = term!;

        Highlighted(Question(card)).ShouldBeEmpty();
        Highlighted(Answer(card)).ShouldBeEmpty();
        Question(card).Inlines!.Text.ShouldBe("¿Cómo va la descarga?");
        window.Close();
    });

    [Fact]
    public Task Texts_WithMarkedBreaks_AreAnnouncedAsWritten() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Copia el archivo(s) a C:\\Jue\u200Bgos");
        card.Question = "¿Dónde está(n) en\u2060 C:\\?";

        var names = new Control[] { card.QuestionText, card.AnswerText }.Select(text => ControlAutomationPeer.CreatePeerForElement(text).GetName());

        names.ShouldBe(["¿Dónde está(n) en\u2060 C:\\?", "Copia el archivo(s) a C:\\Jue\u200Bgos"]);
        Question(card).Inlines!.Text.ShouldBe(LineBreakHints.Add(card.Question));
        Answer(card).Inlines!.Text.ShouldBe(LineBreakHints.Add(card.Answer));
        window.Close();
    });

    [Fact]
    public Task Theme_WhenItChangesWhileShown_RepaintsTheHighlight() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("La descarga");
        card.Highlight = "descarga";
        var run = Highlighted(Question(card)).Single();
        var before = run.Foreground;

        window.ChangeTheme(AppTheme.Sylveon);

        run.Foreground.ShouldNotBe(before);
        run.Foreground.ShouldBeSameAs(window.FindResource("PrimaryFgBrush"));
        window.Close();
    });

    private static (Window Window, FaqCardComponent Card) Show(string answer)
    {
        TestData.SettingsViewModel();
        var card = new FaqCardComponent { Question = "¿Cómo va la descarga?", Answer = answer };
        var window = ThemedWindow.Create(card, AppTheme.Volcarona);
        window.Show();
        return (window, card);
    }

    private static TextBlock Question(FaqCardComponent card) => card.QuestionText.Children.OfType<TextBlock>().Single();

    private static TextBlock Answer(FaqCardComponent card) => card.AnswerText.Children.OfType<TextBlock>().Single();

    private static List<Inline> Highlighted(TextBlock text) => [.. text.Inlines!.Where(run => run.FontWeight == FontWeight.Bold)];

    private static Point Center(Window window, Visual target) => target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
}
