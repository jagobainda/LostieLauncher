using System.Text.RegularExpressions;

namespace LostieLauncher.Utils;

internal static partial class LineBreakHints
{
    private const string AllowBreak = "\u200B";
    private const string PreventBreak = "\u2060";

    public static string Add(string? text) => PreventedBreakRegex().Replace(AllowedBreakRegex().Replace(text ?? string.Empty, AllowBreak), PreventBreak);

    [GeneratedRegex("""(?<!\u2060)(?:(?<=[^\s(\[{'"«»“”/])(?=[+$€\\])|(?<=[^\s(\[{'"«»“”+$€\\/])(?=[(\[{])|(?<=[^\s(\[{'"«»“”\d)\]}/])(?=[%°])|(?<=[)\]}%°])(?=[\w#=&~@*]))""")]
    private static partial Regex AllowedBreakRegex();

    [GeneratedRegex("""(?<=/)(?=[^\s/\u2060])|(?<=[\d)\]}])(?=[%°])|(?<=[+$€\\])(?=[(\[{])""")]
    private static partial Regex PreventedBreakRegex();
}
