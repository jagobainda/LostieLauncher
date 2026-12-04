namespace LostieLauncher.Utils;

public static class VersionUtils
{
    private const string UnknownVersion = "unknown";

    public static bool IsNewerVersion(string remoteVersion, string localVersion)
    {
        var (remoteBase, remoteIsPrerelease) = ParseVersion(remoteVersion);
        var (localBase, localIsPrerelease) = ParseVersion(localVersion);

        if (remoteBase is null || localBase is null)
        {
            Logs.InfoLogManager($"IsNewerVersion: versión no comparable (remota='{remoteVersion}', local='{localVersion}'); no se marca actualización.");
            return false;
        }

        var baseComparison = remoteBase.CompareTo(localBase);
        return baseComparison > 0 || (baseComparison == 0 && !remoteIsPrerelease && localIsPrerelease);
    }

    public static string FormatDisplayVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return UnknownVersion;

        var normalized = version.Trim().TrimStart('v', 'V');
        return normalized.Length == 0 ? UnknownVersion : $"v{normalized}";
    }

    private static (Version? BaseVersion, bool IsPrerelease) ParseVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version)) return default;
        var v = version.TrimStart('v', 'V');
        var dashIndex = v.IndexOf('-');
        if (dashIndex >= 0) v = v[..dashIndex];
        return Version.TryParse(v, out var result) ? (result, dashIndex >= 0) : default;
    }
}
