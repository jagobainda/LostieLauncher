using System.Text.RegularExpressions;

namespace LostieLauncher.Utils;

internal static class SpecialVersionKey
{
    private static readonly Regex Format = new(@"^[A-Za-z0-9]{4}(-[A-Za-z0-9]{4}){4}$", RegexOptions.Compiled);

    internal static bool TryNormalize(string input, bool optional, out string? key)
    {
        key = null;
        var trimmed = input.Trim();
        if (trimmed.Length == 0) return optional;
        if (!Format.IsMatch(trimmed)) return false;

        key = trimmed;
        return true;
    }
}
