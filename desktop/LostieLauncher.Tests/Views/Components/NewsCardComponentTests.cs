using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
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
        Shown(card).ShouldBe("Visit lostie.gg/\u2060anil now.");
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
        Shown(card).ShouldBe("See lostie.gg/\u2060anil, https://\u2060lostie.example/\u20602026/\u2060a\u200B(b) and www.lostie.es.");
        NameOf(card).ShouldBe("See lostie.gg/anil, https://lostie.example/2026/a(b) and www.lostie.es.");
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
    [InlineData(387.9, 181.03)]
    [InlineData(387.92, 163.74)]
    [InlineData(441.47, 163.74)]
    [InlineData(441.49, 146.45)]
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

    [Theory]
    [InlineData("https://github.com/jagobainda/LostieLauncher at the start of the text")]
    [InlineData("In the middle of the text, https://github.com/jagobainda/LostieLauncher is a link")]
    [InlineData("Several (https://github.com/jagobainda/LostieLauncher), https://lostie.gg/anil/2026/; and \"www.lostie.es/games/(anil)/+1\".")]
    public Task Description_AtEachWidth_OnlyBreaksTheUrlsThatDoNotFitInALine(string description) => fixture.Dispatch(() =>
    {
        const double GluedPunctuation = 12;
        var (window, card) = Show(description);
        var text = card.DescriptionText.Children.OfType<TextBlock>().Single();
        card.HorizontalAlignment = HorizontalAlignment.Left;
        card.Width = 2000;
        window.Width = 2100;
        window.UpdateLayout();
        List<Rect> LinesOf(TextLink link) => [.. text.TextLayout.HitTestTextRange(link.Start, link.Length)];
        var links = card.DescriptionText.Links.Select(link => (Link: link, LinesOf(link).ShouldHaveSingleItem().Width)).ToList();
        var problems = new List<string>();

        for (var width = 60; width < 420; width++)
        {
            card.Width = width + 32;
            window.UpdateLayout();

            foreach (var (link, linkWidth) in links)
            {
                var lines = LinesOf(link);
                if (lines.Count > 1 && linkWidth + GluedPunctuation < width) problems.Add($"broken at {width}");
                if (lines.Count == 1 && linkWidth > width) problems.Add($"not broken at {width}");
            }
            if (text.TextLayout.TextLines.Any(line => line.Width > width)) problems.Add($"overflows at {width}");
            if (string.Concat(text.TextLayout.TextLines.SelectMany(line => line.TextRuns).Select(run => run.Text)) != Shown(card)) problems.Add($"cut at {width}");
        }

        problems.ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task Description_WhenTheUrlFitsByHundredthsOfAPixel_KeepsItWholeInTheNextLine() => fixture.Dispatch(() =>
    {
        var (window, card) = Show("Visit https://github.com/jagobainda/LostieLauncher");
        var text = card.DescriptionText.Children.OfType<TextBlock>().Single();
        var url = text.TextLayout.HitTestTextRange(card.DescriptionText.Links.Single().Start, int.MaxValue / 2).Single().Width;

        var lines = new[] { 0.01, -0.01 }.Select(margin =>
        {
            card.Width = url + margin + 32;
            window.UpdateLayout();
            return text.TextLayout.TextLines.Count;
        }).ToList();

        lines.ShouldBe([2, 3]);
        window.Close();
    });

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  ", false)]
    [InlineData("Guide", true)]
    public Task Tag_WhenItIsBlank_LeavesNoBadgeNorGap(string? tag, bool isShown) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var fromTheStart = new NewsCardComponent { Tag = tag!, Title = "Patch" };
        var changed = new NewsCardComponent { Tag = "Before", Title = "Patch" };
        var untouched = new NewsCardComponent { Title = "Patch" };
        var window = ThemedWindow.Create(new StackPanel { Children = { fromTheStart, changed, untouched } }, AppTheme.Volcarona);
        window.Show();

        changed.Tag = tag!;
        window.UpdateLayout();

        foreach (var card in new[] { fromTheStart, changed })
        {
            card.TagBadge.IsEffectivelyVisible.ShouldBe(isShown);
            (card.Bounds.Height > untouched.Bounds.Height).ShouldBe(isShown);
        }
        untouched.TagBadge.IsVisible.ShouldBeFalse();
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
