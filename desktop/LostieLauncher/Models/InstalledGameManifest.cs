namespace LostieLauncher.Models;

public sealed record InstalledGameFileDigest(long Size, string Sha256, long? LastModifiedUtcTicks = null);

public sealed record InstalledGameManifest(
    string GameId,
    Guid Id,
    string Name,
    string Version,
    string? Tipo,
    IReadOnlyDictionary<string, InstalledGameFileDigest> Files)
{
    public LocalGameInfo ToLocalGame() => new()
    {
        Id = Id,
        Nombre = Name,
        Version = Version,
        Tipo = Tipo
    };
}

public enum InstalledGameManifestLookupStatus
{
    Found,
    NotFound,
    Corrupted
}

public sealed record InstalledGameManifestLookup(
    InstalledGameManifestLookupStatus Status,
    InstalledGameManifest? Manifest = null)
{
    public static InstalledGameManifestLookup Found(InstalledGameManifest manifest) =>
        new(InstalledGameManifestLookupStatus.Found, manifest);

    public static InstalledGameManifestLookup NotFound() =>
        new(InstalledGameManifestLookupStatus.NotFound);

    public static InstalledGameManifestLookup Corrupted() =>
        new(InstalledGameManifestLookupStatus.Corrupted);
}

public sealed record InstalledGameManifestOptions(string Directory);

public sealed record InstalledGameIntegrityResult(
    bool IsValid,
    InstalledGameManifest? Manifest = null,
    bool WasRefreshed = false,
    string? FailureReason = null)
{
    public static InstalledGameIntegrityResult Valid(InstalledGameManifest manifest, bool wasRefreshed = false) =>
        new(true, Manifest: manifest, WasRefreshed: wasRefreshed);

    public static InstalledGameIntegrityResult Mismatch(string reason) =>
        new(false, FailureReason: reason);
}
