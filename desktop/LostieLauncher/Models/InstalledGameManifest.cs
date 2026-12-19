namespace LostieLauncher.Models;

public sealed record InstalledGameManifest(
    string GameId,
    Guid Id,
    string Name,
    string Version,
    string? Tipo)
{
    public LocalGameInfo ToLocalGame() => new()
    {
        Id = Id,
        Nombre = Name,
        Version = Version,
        Tipo = Tipo
    };
}

public sealed record InstalledGameManifestOptions(string Directory);
