using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.VisualTree;
using LostieLauncher.Models;
using LostieLauncher.Views.Components;

namespace LostieLauncher.Tests.Views.Components;

[Collection(AvaloniaCollection.Name)]
public class NewsCardComponentTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task Card_ShowsItsTagDateTitleAndDescription() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Visit lostie.gg/anil now.");

        var texts = card.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).Take(3);

        texts.ShouldBe(["Guide", "05 Dec 2026", "Patch"]);
        Shown(card).ShouldBe("Visit lostie.gg/anil now.");
        window.Close();
    });

    [Fact]
    public Task Description_WithLinks_CreatesOneLinkPerUrlWithItsToolTip() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("See lostie.gg/anil, https://lostie.example/2026/a(b) and www.lostie.es.");

        var links = card.DescriptionText.Links.Select(link => (AutomationProperties.GetName(link), ((ToolTip)ToolTip.GetTip(link)!).Content));

        links.ShouldBe([
            ("lostie.gg/anil", "https://lostie.gg/anil"),
            ("https://lostie.example/2026/a(b", "https://lostie.example/2026/a(b"),
            ("www.lostie.es", "https://www.lostie.es/")]);
        Shown(card).ShouldBe("See lostie.gg/anil, https://lostie.example/\u20602026/a\u200B(b) and www.lostie.es.");
        window.Close();
    });

    [Theory]
    [InlineData("No links here")]
    [InlineData("")]
    [InlineData(null)]
    public Task Description_WhenItChanges_ReplacesTheTextAndItsLinks(string? description) => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Visit lostie.gg/anil now.");

        card.Description = description!;

        (Shown(card), NameOf(card)).ShouldBe((description ?? string.Empty, description ?? string.Empty));
        card.DescriptionText.Links.ShouldBeEmpty();
        window.Close();
    });

    [Theory]
    [InlineData("A\u200BB C\u2060D lostie.gg/anil(a)")]
    [InlineData("Archivo(s) en C:\\Juegos")]
    public Task Description_IsAnnouncedAsWritten(string description) => fixture.Dispatch(() =>
    {
        var (window, card) = Show(description);

        NameOf(card).ShouldBe(description);
        Shown(card).ShouldNotBe(description);
        window.Close();
    });

    [Theory]
    [InlineData(327, 181.03)]
    [InlineData(328, 181.03)]
    [InlineData(329, 163.74)]
    [InlineData(402, 163.74)]
    [InlineData(403, 163.74)]
    [InlineData(404, 146.45)]
    public Task Card_WhenALineFitsByHundredthsOfAPixel_HasTheExpectedHeight(double textWidth, double height) => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Descarga (https://lostiefangames.blogspot.com/2026/12/pokemon-anil-v4.html), y luego www.lostie.es/juegos/pokemon_anil_version_definitiva/2026 o \"lostie.gg/a+b,c;d=e%20f~g\".");

        card.Width = textWidth + 32;
        card.VerticalAlignment = VerticalAlignment.Top;
        window.UpdateLayout();

        (card.DescriptionText.Bounds.Width, card.Bounds.Height).ShouldSatisfyAllConditions(
            size => size.Width.ShouldBe(textWidth, 0.001),
            size => size.Height.ShouldBe(height, 0.02));
        window.Close();
    });

    [Fact]
    public Task Card_WithEmojiInItsTexts_KeepsItsHeight() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("New");
        card.VerticalAlignment = VerticalAlignment.Top;
        window.UpdateLayout();
        var height = card.Bounds.Height;

        (card.Tag, card.Title, card.Description) = ("Guide 😀", "Patch 😀", "New 😀");
        window.UpdateLayout();

        card.Bounds.Height.ShouldBe(height);
        window.Close();
    });

    [Fact]
    public Task Theme_WhenItChangesWhileShown_RepaintsTheLinks() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Visit lostie.gg/anil now.");
        var link = card.DescriptionText.Links.Single();
        var run = (Run)card.DescriptionText.Children.OfType<TextBlock>().Single().Inlines![1];
        var before = run.Foreground;

        window.ChangeTheme(AppTheme.Sylveon);

        run.Foreground.ShouldNotBe(before);
        run.Foreground.ShouldBeSameAs(window.FindResource("PrimaryFgBrush"));
        link.Foreground.ShouldBeSameAs(run.Foreground);
        window.Close();
    });

    private static string Shown(NewsCardComponent card) => string.Concat(card.DescriptionText.Children.OfType<TextBlock>().Single().Inlines!.Cast<Run>().Select(run => run.Text));

    private static string NameOf(NewsCardComponent card) => ControlAutomationPeer.CreatePeerForElement(card.DescriptionText).GetName();

    private static (Window Window, NewsCardComponent Card) Show(string description)
    {
        TestData.SettingsViewModel();
        var card = new NewsCardComponent { Tag = "Guide", Title = "Patch", Description = description, Date = new DateTime(2026, 12, 5) };
        var window = ThemedWindow.Create(card, AppTheme.Volcarona);
        window.Show();
        return (window, card);
    }
}
