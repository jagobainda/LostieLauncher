using LostieLauncher.Models;
using System.Text.RegularExpressions;

namespace LostieLauncher.Utils;

public static partial class InstalledGameIntegrity
{
    [GeneratedRegex(@"^[A-Fa-f0-9]{64}$")]
    private static partial Regex Sha256FormatRegex();

    public static bool IsValidSha256(string? hash) =>
        !string.IsNullOrEmpty(hash) && Sha256FormatRegex().IsMatch(hash);

    public static List<LocalGameInfo> ReconcileInstalledGames(
        IReadOnlyList<LocalGameInfo> registryGames,
        IReadOnlyList<InstalledGameManifest> manifests,
        Func<string, bool> directoryExists,
        Action<InstalledGameManifest, LocalGameInfo>? onMismatch = null)
    {
        var bySlug = new Dictionary<string, InstalledGameManifest>(StringComparer.Ordinal);
        var byId = new Dictionary<Guid, InstalledGameManifest>();
        foreach (var manifest in manifests)
        {
            bySlug.TryAdd(manifest.GameId, manifest);
            if (manifest.Id != Guid.Empty) byId.TryAdd(manifest.Id, manifest);
        }

        var matchedManifestIds = new HashSet<string>(StringComparer.Ordinal);
        var seenIds = new HashSet<Guid>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<LocalGameInfo>(registryGames.Count + manifests.Count);

        void AddUnique(LocalGameInfo game)
        {
            var slug = GameInfo.CreateGameId(game.Nombre);
            var key = slug.Length > 0 ? slug : (game.Nombre ?? string.Empty);
            var idUnique = game.Id == Guid.Empty || seenIds.Add(game.Id);
            var keyUnique = seenKeys.Add(key);
            if (idUnique && keyUnique) result.Add(game);
        }

        foreach (var entry in registryGames)
        {
            if (entry is null) continue;

            var slug = GameInfo.CreateGameId(entry.Nombre);
            InstalledGameManifest? manifest = null;
            if (slug.Length > 0 && bySlug.TryGetValue(slug, out var bySlugHit)) manifest = bySlugHit;
            else if (entry.Id != Guid.Empty && byId.TryGetValue(entry.Id, out var byIdHit)) manifest = byIdHit;

            if (manifest is not null)
            {
                matchedManifestIds.Add(manifest.GameId);
                if (EntryDiffersFromManifest(entry, manifest)) onMismatch?.Invoke(manifest, entry);
                AddUnique(manifest.ToLocalGame());
            }
            else
            {
                AddUnique(entry);
            }
        }

        foreach (var manifest in manifests)
        {
            if (!matchedManifestIds.Contains(manifest.GameId) && directoryExists(manifest.Name))
                AddUnique(manifest.ToLocalGame());
        }

        return result;
    }

    private static bool EntryDiffersFromManifest(LocalGameInfo entry, InstalledGameManifest manifest) =>
        entry.Id != manifest.Id ||
        !string.Equals(entry.Nombre, manifest.Name, StringComparison.Ordinal) ||
        !string.Equals(entry.Version, manifest.Version, StringComparison.Ordinal) ||
        !string.Equals(entry.Tipo, manifest.Tipo, StringComparison.Ordinal);
}
