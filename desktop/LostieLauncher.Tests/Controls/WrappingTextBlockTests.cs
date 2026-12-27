using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using LostieLauncher.Controls;
using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class WrappingTextBlockTests(AvaloniaApplicationFixture fixture)
{
    private const string Phrase = "Las instrucciones para instalar el parche de traducción están en";
    private const string Url = "https://lostie.example/guias/instalacion/parche-de-traduccion-completo-version-final";

    [Theory]
    [InlineData(Phrase, 13, FontWeight.Normal, 360.63667)]
    [InlineData(Url, 13, FontWeight.Normal, 490.37667)]
    [InlineData(Url, 12, FontWeight.Normal, 452.63667)]
    [InlineData(Phrase, 13, FontWeight.SemiBold, 370.74667)]
    [InlineData(Phrase, 14, FontWeight.SemiBold, 399.27)]
    [InlineData(Phrase, 15, FontWeight.SemiBold, 427.80333)]
    [InlineData("Nueva web 🎮 y más", 15, FontWeight.SemiBold, 144.29667)]
    [InlineData("Nueva web 🎮 y más", 13, FontWeight.Normal, 122.26333)]
    [InlineData("Nueva web ☀\uFE0E y más", 15, FontWeight.SemiBold, 144.29667)]
    public Task Text_WithEachSizeAndWeight_HasTheExpectedWidth(string text, double size, FontWeight weight, double width) => fixture.Dispatch(() =>
    {
        var simple = Create(size, weight);
        simple.Text = text;
        var withRuns = Create(size, weight);
        withRuns.Inlines!.AddRange([new Run(text[..10]), new Run(text[10..])]);

        foreach (var block in new[] { simple, withRuns })
        {
            block.Measure(Size.Infinity);

            block.DesiredSize.Width.ShouldBe(width, 0.00001);
            block.TextLayout.HitTestTextRange(0, LineBreakHints.Add(text).Length).Max(line => line.Right).ShouldBe(width, 0.00001);
        }
    });

    [Fact]
    public Task Text_WhenItWraps_AsksForTheWidthOfItsLongestLine() => fixture.Dispatch(() =>
    {
        var block = Create(12, FontWeight.Normal);
        block.Text = "Los servidores estarán parados unas horas durante la noche del domingo; las descargas en curso se podrán reanudar después.";

        block.Measure(new Size(330, double.PositiveInfinity));

        block.DesiredSize.Width.ShouldBe(315.83, 0.01);
    });

    [Fact]
    public Task Text_WhenTheAvailableWidthChanges_KeepsTheWidthOfItsLines() => fixture.Dispatch(() =>
    {
        var block = Create(13, FontWeight.Normal);
        block.Text = $"{Phrase} {Url}";

        foreach (var width in new[] { 388, 200, 388 }) block.Measure(new Size(width, double.PositiveInfinity));

        block.TextLayout.HitTestTextRange(Phrase.Length + 1, Url.Length).First().Right.ShouldBe(360.01667, 0.00001);
    });

    [Fact]
    public Task Text_WithEmojiInSemiBold_BreaksItsLinesBetweenWordsAtEveryWidth() => fixture.Dispatch(() =>
    {
        var block = Create(15, FontWeight.SemiBold);
        block.Text = "desde la web 🎮 y cuéntanos";

        var lastLines = new[] { 126, 125, 114, 113 }.Select(width =>
        {
            block.Measure(new Size(width, double.PositiveInfinity));
            return string.Concat(block.TextLayout.TextLines[1].TextRuns.Select(run => run.Text.ToString()));
        }).ToList();

        lastLines.ShouldBe(["cuéntanos", "y cuéntanos", "y cuéntanos", "🎮 y cuéntanos"]);
    });

    [Fact]
    public Task Text_WithAPath_BreaksBeforeTheBackslashAndKeepsItsValue() => fixture.Dispatch(() =>
    {
        const string Path = "C:\\Users\\Public\\Pokemon\\Final";
        var block = Create(12, FontWeight.Normal);
        block.Text = Path;

        block.Measure(new Size(100, double.PositiveInfinity));

        block.TextLayout.TextLines.Count.ShouldBe(2);
        block.TextLayout.TextLines[1].TextRuns[0].Text.ToString().ShouldStartWith("\\");
        block.Text.ShouldBe(Path);
    });

    [Theory]
    [InlineData("Texto")]
    [InlineData("Hola 😀")]
    [InlineData("👩🏽‍🚀 日本語 e̊")]
    [InlineData("한국어")]
    [InlineData("★ ♥ ✓ →")]
    [InlineData("မြန်မာ")]
    public Task Text_WithCharactersOfOtherFonts_KeepsTheLineHeightOfItsFont(string text) => fixture.Dispatch(() =>
    {
        var block = Create(13, FontWeight.Normal);
        block.Text = text;

        foreach (var (size, height) in new[] { (11, 14.63), (12, 15.96), (13, 17.29), (14, 18.62), (15, 19.95) })
        {
            block.FontSize = size;
            block.Measure(Size.Infinity);

            block.DesiredSize.Height.ShouldBe(height, 0.01);
            block.TextLayout.Baseline.ShouldBe(size * 1.0791, 0.15);
        }
    });

    [Fact]
    public Task FontFamily_WhenItChanges_UpdatesTheHeight() => fixture.Dispatch(() =>
    {
        var block = Create(14, FontWeight.Normal);
        block.Text = "Texto";

        var heights = new[] { "Consolas", "Arial", "Georgia", "Segoe UI" }.Select(family =>
        {
            block.FontFamily = new FontFamily(family);
            return HeightOf(block);
        }).ToList();

        heights.ShouldBe([16.39, 16.1, 15.91, 18.62], 0.01);
    });

    [Fact]
    public Task FontFamily_WhenSetBeforeOrAfterTheSize_HasTheSameHeight() => fixture.Dispatch(() =>
    {
        var sizeFirst = new WrappingTextBlock { Text = "Texto", FontSize = 14, FontFamily = new FontFamily("Consolas"), UseLayoutRounding = false };
        var familyFirst = new WrappingTextBlock { Text = "Texto", FontFamily = new FontFamily("Consolas"), FontSize = 14, UseLayoutRounding = false };

        var heights = new[] { HeightOf(sizeFirst), HeightOf(familyFirst) };

        heights.ShouldBe([16.39, 16.39], 0.01);
    });

    [Fact]
    public Task Font_WhenInherited_HasTheHeightOfTheInheritedFont() => fixture.Dispatch(() =>
    {
        var block = new WrappingTextBlock { Text = "Texto", UseLayoutRounding = false };
        var parent = new StackPanel { Children = { block } };
        TextElement.SetFontSize(parent, 14);

        var heights = new[] { "Consolas", "Segoe UI" }.Select(family =>
        {
            TextElement.SetFontFamily(parent, new FontFamily(family));
            return HeightOf(block);
        }).ToList();

        heights.ShouldBe([16.39, 18.62], 0.01);
    });

    [Fact]
    public Task Font_WhenNeverSet_HasTheSameHeightWithOtherFonts() => fixture.Dispatch(() =>
    {
        var plain = new WrappingTextBlock { Text = "Texto", UseLayoutRounding = false };
        var mixed = new WrappingTextBlock { Text = "Texto 😀 日本語", UseLayoutRounding = false };

        HeightOf(mixed).ShouldBe(HeightOf(plain));
    });

    [Fact]
    public Task LineHeight_WhenSetFromOutside_IsKept() => fixture.Dispatch(() =>
    {
        var block = Create(14, FontWeight.Normal);
        block.Text = "Texto";
        block.LineHeight = 40;

        block.FontSize = 15;
        block.FontFamily = new FontFamily("Consolas");

        HeightOf(block).ShouldBe(40);
    });

    private static double HeightOf(WrappingTextBlock block)
    {
        block.Measure(Size.Infinity);
        return block.DesiredSize.Height;
    }

    private static WrappingTextBlock Create(double size, FontWeight weight) => new() { FontFamily = new FontFamily("Segoe UI"), FontSize = size, FontWeight = weight, TextWrapping = TextWrapping.Wrap, UseLayoutRounding = false };
}
