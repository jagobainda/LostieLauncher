namespace LostieLauncher.Core;

internal static class Endpoints
{
    internal const string CdnBaseUrl = "https://ericlostie-launcher.jagoba.dev";
    internal const string StaticCdnBaseUrl = "https://cdn.jagoba.dev/ericlostie-launcher";
    internal static readonly Uri CdnBaseUri = new(CdnBaseUrl);
}
