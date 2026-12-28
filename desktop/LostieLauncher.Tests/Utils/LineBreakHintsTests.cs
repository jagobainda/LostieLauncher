using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public class LineBreakHintsTests
{
    private const string Url = "https://lostie.example/2026/12/Pok%C3%A9mon_(serie)?v=1+2#Juegos";

    [Theory]
    [InlineData("a/2026", "a/\u20602026")]
    [InlineData("a%20b", "a\u200B%\u200B20b")]
    [InlineData("1%20b", "1\u2060%\u200B20b")]
    [InlineData("/(a)%20b", "/\u2060(a)\u2060%\u200B20b")]
    [InlineData("/(%b)", "/\u2060(%\u200Bb)")]
    [InlineData("a%&b%/c", "a\u200B%\u200B&b\u200B%/\u2060c")]
    [InlineData("a(b)c", "a\u200B(b)\u200Bc")]
    [InlineData("a+b", "a\u200B+b")]
    [InlineData("a+(b)", "a\u200B+\u2060(b)")]
    [InlineData("a((+b", "a\u200B((+b")]
    [InlineData("a/b-c?d=e&f", "a/\u2060b-c?d=e&f")]
    [InlineData("https://a.es/b/", "https://\u2060a.es/\u2060b/")]
    [InlineData("a/+b/%c/$d/[e", "a/\u2060+b/\u2060%\u200Bc/\u2060$d/\u2060[e")]
    [InlineData("a/ b/\u2060c", "a/ b/\u2060c")]
    [InlineData("C:\\a\\b", "C:\u200B\\a\u200B\\b")]
    [InlineData("a\\(b)", "a\u200B\\\u2060(b)")]
    [InlineData("50€", "50\u200B€")]
    [InlineData("5°C", "5\u2060°\u200BC")]
    [InlineData("a°C", "a\u200B°\u200BC")]
    [InlineData("a (b) $5 99 % (c", "a (b) $5 99 % (c")]
    [InlineData("\"(a\" «$b» “(c” '+d'", "\"(a\" «$b» “(c” '+d'")]
    [InlineData("(a)", "(a)")]
    [InlineData("a\u2060(b)\u2060c", "a\u2060(b)\u2060c")]
    [InlineData("a\u200B(b)", "a\u200B\u200B(b)")]
    [InlineData(null, "")]
    public void Add_WithEachText_MarksWhereItsLinesCanAndCannotBreak(string? text, string expected)
    {
        var marked = LineBreakHints.Add(text);

        marked.ShouldBe(expected);
    }

    [Theory]
    [InlineData("2026/12")]
    [InlineData("example/2")]
    [InlineData("https://lostie")]
    [InlineData("12/pok")]
    [InlineData("pok%c3")]
    [InlineData("mon_(serie)")]
    [InlineData("1+2#")]
    [InlineData("/")]
    [InlineData("e")]
    [InlineData("absent")]
    public void Add_DoesNotChangeWhatASearchFinds(string term)
    {
        var marked = LineBreakHints.Add(Url);

        var found = SearchMatcher.FindMatches(marked, term).Select(match => WithoutMarks(marked.Substring(match.Start, match.Length)));

        found.ShouldBe(SearchMatcher.FindMatches(Url, term).Select(match => Url.Substring(match.Start, match.Length)));
    }

    private static string WithoutMarks(string text) => text.Replace("\u200B", string.Empty).Replace("\u2060", string.Empty);
}
