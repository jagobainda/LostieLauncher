using LostieLauncher.Models;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace LostieLauncher.Utils;

public static partial class InstalledGameIntegrity
{
    private static readonly int Workers = Math.Clamp(Environment.ProcessorCount, 1, 8);

    [GeneratedRegex(@"^[A-Fa-f0-9]{64}$")]
    private static partial Regex Sha256FormatRegex();

    public static bool IsValidSha256(string? hash) =>
        !string.IsNullOrEmpty(hash) && Sha256FormatRegex().IsMatch(hash);

    public static bool IsValidRelativePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.StartsWith('/') || path.Contains('\\') || path.Contains(':'))
            return false;

        return path.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != "..");
    }

    public static long? GetLastModifiedUtcTicks(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (!IsRegularFile(info)) return null;

            return info.LastWriteTimeUtc.Ticks;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static bool AreManifestsEqual(InstalledGameManifest left, InstalledGameManifest right)
    {
        if (!string.Equals(left.GameId, right.GameId, StringComparison.Ordinal) ||
            left.Id != right.Id ||
            !string.Equals(left.Name, right.Name, StringComparison.Ordinal) ||
            !string.Equals(left.Version, right.Version, StringComparison.Ordinal) ||
            !string.Equals(left.Tipo, right.Tipo, StringComparison.Ordinal) ||
            left.Files.Count != right.Files.Count)
            return false;

        foreach (var (path, digest) in left.Files)
        {
            if (!right.Files.TryGetValue(path, out var other) ||
                digest.Size != other.Size ||
                digest.LastModifiedUtcTicks != other.LastModifiedUtcTicks ||
                !string.Equals(digest.Sha256, other.Sha256, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    public static async Task<InstalledGameIntegrityResult> VerifyAsync(
        string directory,
        InstalledGameManifest manifest,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        string normalizedRoot;
        string canonicalRoot;
        try
        {
            normalizedRoot = TrimTrailingSeparators(Path.GetFullPath(directory));
            var rootInfo = new DirectoryInfo(normalizedRoot);
            if (!rootInfo.Exists) return InstalledGameIntegrityResult.Mismatch("game directory not found");

            var resolvedRoot = rootInfo.LinkTarget is not null
                ? rootInfo.ResolveLinkTarget(returnFinalTarget: true)
                : rootInfo;
            if (resolvedRoot is null) return InstalledGameIntegrityResult.Mismatch("could not resolve game directory");

            canonicalRoot = TrimTrailingSeparators(Path.GetFullPath(resolvedRoot.FullName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return InstalledGameIntegrityResult.Mismatch($"could not resolve game directory: {ex.Message}");
        }

        var entries = manifest.Files.ToList();
        var nextIndex = -1;
        string? mismatch = null;
        var refreshed = new ConcurrentDictionary<string, InstalledGameFileDigest>(StringComparer.Ordinal);
        var containedDirectories = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        var normalizedRootWithSep = normalizedRoot + Path.DirectorySeparatorChar;
        var canonicalRootWithSep = canonicalRoot + Path.DirectorySeparatorChar;

        var tasks = Enumerable.Range(0, Math.Min(Workers, Math.Max(entries.Count, 1)))
            .Select(_ => Task.Run(async () =>
            {
                var buffer = new byte[GameArchiveInstaller.BufferSize];
                while (Volatile.Read(ref mismatch) is null)
                {
                    ct.ThrowIfCancellationRequested();
                    var index = Interlocked.Increment(ref nextIndex);
                    if (index >= entries.Count) break;

                    var (relativePath, expected) = entries[index];
                    var (failure, refreshedTicks) = await CheckFileAsync(
                        normalizedRoot,
                        normalizedRootWithSep,
                        canonicalRoot,
                        canonicalRootWithSep,
                        containedDirectories,
                        relativePath,
                        expected,
                        buffer,
                        ct).ConfigureAwait(false);

                    if (failure is not null)
                    {
                        Interlocked.CompareExchange(ref mismatch, failure, null);
                        break;
                    }

                    if (refreshedTicks.HasValue)
                        refreshed[relativePath] = expected with { LastModifiedUtcTicks = refreshedTicks.Value };
                }
            }, ct));

        await Task.WhenAll(tasks).ConfigureAwait(false);

        if (mismatch is not null) return InstalledGameIntegrityResult.Mismatch(mismatch);
        if (refreshed.IsEmpty) return InstalledGameIntegrityResult.Valid(manifest, wasRefreshed: false);

        var merged = new Dictionary<string, InstalledGameFileDigest>(manifest.Files, StringComparer.Ordinal);
        foreach (var (path, digest) in refreshed)
            merged[path] = digest;

        return InstalledGameIntegrityResult.Valid(manifest with { Files = merged }, wasRefreshed: true);
    }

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

    private static async Task<(string? Failure, long? RefreshedTicks)> CheckFileAsync(
        string normalizedRoot,
        string normalizedRootWithSep,
        string canonicalRoot,
        string canonicalRootWithSep,
        ConcurrentDictionary<string, bool> containedDirectories,
        string relativePath,
        InstalledGameFileDigest expected,
        byte[] buffer,
        CancellationToken ct)
    {
        if (!IsValidRelativePath(relativePath))
            return ($"invalid manifest entry '{relativePath}'", null);

        string target;
        try
        {
            target = Path.GetFullPath(Path.Combine(normalizedRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
        {
            return ($"invalid manifest entry '{relativePath}'", null);
        }

        if (!target.StartsWith(normalizedRootWithSep, StringComparison.OrdinalIgnoreCase))
            return ($"invalid manifest entry '{relativePath}'", null);

        FileInfo info;
        try
        {
            info = new FileInfo(target);
            if (!IsRegularFile(info)) return ($"missing file '{relativePath}'", null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ($"could not inspect '{relativePath}': {ex.Message}", null);
        }

        var parentDir = Path.GetDirectoryName(target);
        if (string.IsNullOrEmpty(parentDir) || !IsDirectoryContained(parentDir, normalizedRoot, canonicalRoot, canonicalRootWithSep, containedDirectories))
            return ($"file '{relativePath}' escapes game directory", null);

        if (info.Length != expected.Size)
            return ($"size mismatch for '{relativePath}'", null);

        var modifiedTicks = info.LastWriteTimeUtc.Ticks;
        if (expected.LastModifiedUtcTicks.HasValue && modifiedTicks == expected.LastModifiedUtcTicks.Value)
            return (null, null);

        long actualSize;
        string actualSha256;
        try
        {
            (actualSize, actualSha256) = await HashFileAsync(target, buffer, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ($"could not read '{relativePath}': {ex.Message}", null);
        }

        if (actualSize != expected.Size || !string.Equals(actualSha256, expected.Sha256, StringComparison.OrdinalIgnoreCase))
            return ($"digest mismatch for '{relativePath}'", null);

        long? refreshedTicks = null;
        try
        {
            var after = new FileInfo(target);
            if (IsRegularFile(after) && after.Length == expected.Size && after.LastWriteTimeUtc.Ticks == modifiedTicks)
                refreshedTicks = modifiedTicks;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return (null, refreshedTicks);
    }

    private static bool IsDirectoryContained(
        string directory,
        string normalizedRoot,
        string canonicalRoot,
        string canonicalRootWithSep,
        ConcurrentDictionary<string, bool> cache)
    {
        var current = TrimTrailingSeparators(directory);
        if (string.Equals(current, normalizedRoot, StringComparison.OrdinalIgnoreCase)) return true;

        return cache.GetOrAdd(current, path =>
        {
            var walk = path;
            while (!string.Equals(walk, normalizedRoot, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var dirInfo = new DirectoryInfo(walk);
                    if (!dirInfo.Exists) return false;
                    if (dirInfo.LinkTarget is not null)
                    {
                        var resolved = dirInfo.ResolveLinkTarget(returnFinalTarget: true);
                        if (resolved is null) return false;

                        var resolvedFull = TrimTrailingSeparators(Path.GetFullPath(resolved.FullName));
                        var inside = string.Equals(resolvedFull, canonicalRoot, StringComparison.OrdinalIgnoreCase) ||
                            resolvedFull.StartsWith(canonicalRootWithSep, StringComparison.OrdinalIgnoreCase);
                        if (!inside) return false;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
                {
                    return false;
                }

                var parent = Path.GetDirectoryName(walk);
                if (string.IsNullOrEmpty(parent) || string.Equals(parent, walk, StringComparison.OrdinalIgnoreCase))
                    return false;

                walk = TrimTrailingSeparators(parent);
            }

            return true;
        });
    }

    private static async Task<(long Size, string Sha256)> HashFileAsync(string path, byte[] buffer, CancellationToken ct)
    {
        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, buffer.Length, useAsync: true);
        var size = 0L;
        int read;
        while ((read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            hasher.AppendData(buffer, 0, read);
            size += read;
        }

        return (size, Convert.ToHexStringLower(hasher.GetHashAndReset()));
    }

    private static bool IsRegularFile(FileInfo info) =>
        info.Exists && (info.Attributes & FileAttributes.Directory) == 0 && info.LinkTarget is null;

    private static string TrimTrailingSeparators(string path) =>
        path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
}
