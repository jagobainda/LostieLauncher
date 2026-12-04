using System.Diagnostics.CodeAnalysis;

namespace LostieLauncher.Utils;

internal static class CdnLogoUrl
{
    public static string? Resolve(Uri cdnBaseUri, string? logo)
    {
        ArgumentNullException.ThrowIfNull(cdnBaseUri);
        if (string.IsNullOrWhiteSpace(logo)) return null;
        if (!logo.StartsWith('/') || logo.StartsWith("//", StringComparison.Ordinal)) return null;
        if (logo.IndexOfAny(['\\', '?', '#']) >= 0 || logo.Any(char.IsControl)) return null;

        var segments = logo.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(segment => segment is "." or "..")) return null;

        var builder = new UriBuilder(cdnBaseUri)
        {
            Path = "/" + string.Join('/', segments.Select(Uri.EscapeDataString)),
            Query = string.Empty,
            Fragment = string.Empty
        };

        return TryCreateAllowedUri(builder.Uri.AbsoluteUri, cdnBaseUri, out var resolved)
            ? resolved.AbsoluteUri
            : null;
    }

    public static bool TryCreateAllowedUri(string? url, Uri cdnBaseUri, [NotNullWhen(true)] out Uri? uri)
    {
        ArgumentNullException.ThrowIfNull(cdnBaseUri);
        if (!string.IsNullOrWhiteSpace(url)
            && Uri.TryCreate(url, UriKind.Absolute, out var parsed)
            && parsed.Scheme == Uri.UriSchemeHttps
            && string.IsNullOrEmpty(parsed.UserInfo)
            && string.Equals(parsed.Host, cdnBaseUri.Host, StringComparison.OrdinalIgnoreCase)
            && parsed.Port == cdnBaseUri.Port)
        {
            uri = parsed;
            return true;
        }

        uri = null;
        return false;
    }
}
