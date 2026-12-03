using LostieLauncher.Models;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LostieLauncher.Services;

public interface IInstalledGameManifestStore
{
    public Task<InstalledGameManifestLookup> ReadAsync(string gameId, CancellationToken ct = default);
    public Task<IReadOnlyList<InstalledGameManifest>> ReadAllAsync(CancellationToken ct = default);
    public Task WriteAsync(InstalledGameManifest manifest, CancellationToken ct = default);
    public Task<bool> ReplaceAsync(InstalledGameManifest current, InstalledGameManifest replacement, CancellationToken ct = default);
    public Task RemoveAsync(string gameId, CancellationToken ct = default);
}

public sealed class FileInstalledGameManifestStore(
    InstalledGameManifestOptions options,
    ISettingsService settingsService) : IInstalledGameManifestStore
{
    private const string ManifestExtension = ".json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly InstalledGameManifestOptions _options = options;
    private readonly ISettingsService _settingsService = settingsService;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<InstalledGameManifestLookup> ReadAsync(string gameId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var path = GetManifestPath(gameId);
            if (path is null || !File.Exists(path)) return InstalledGameManifestLookup.NotFound();

            try
            {
                var manifest = await DecodeFileAsync(path, gameId, ct).ConfigureAwait(false);
                if (manifest is not null) return InstalledGameManifestLookup.Found(manifest);

                Logs.ErrorLogManager($"Invalid game integrity manifest for {gameId}.");
                return InstalledGameManifestLookup.Corrupted();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logs.ErrorLogManager(ex);
                return InstalledGameManifestLookup.Corrupted();
            }
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<InstalledGameManifest>> ReadAllAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var bucketDir = GetBucketDirectory();
            if (!Directory.Exists(bucketDir)) return [];

            var files = Directory.EnumerateFiles(bucketDir, $"*{ManifestExtension}")
                .OrderBy(Path.GetFileName, StringComparer.Ordinal)
                .ToList();

            var manifests = new List<InstalledGameManifest>(files.Count);
            foreach (var file in files)
            {
                ct.ThrowIfCancellationRequested();
                var fileName = Path.GetFileName(file);
                var expectedGameId = fileName[..^ManifestExtension.Length];
                try
                {
                    var decoded = await DecodeFileAsync(file, expectedGameId, ct).ConfigureAwait(false);
                    if (decoded is not null) manifests.Add(decoded);
                    else Logs.ErrorLogManager($"Ignoring invalid game integrity manifest '{fileName}'.");
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Logs.ErrorLogManager(ex);
                }
            }

            return manifests;
        }
        finally { _gate.Release(); }
    }

    public async Task WriteAsync(InstalledGameManifest manifest, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var path = GetManifestPath(manifest.GameId)
                ?? throw new IOException($"Invalid manifest id: '{manifest.GameId}'.");

            await EncodeFileAsync(path, manifest, ct).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> ReplaceAsync(InstalledGameManifest current, InstalledGameManifest replacement, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(replacement);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var path = GetManifestPath(current.GameId);
            if (path is null || !File.Exists(path)) return false;

            var existing = await DecodeFileAsync(path, current.GameId, ct).ConfigureAwait(false);
            if (existing is null || !InstalledGameIntegrity.AreManifestsEqual(existing, current)) return false;

            await EncodeFileAsync(path, replacement, ct).ConfigureAwait(false);
            return true;
        }
        finally { _gate.Release(); }
    }

    public async Task RemoveAsync(string gameId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var path = GetManifestPath(gameId);
            if (path is null || !File.Exists(path)) return;

            try
            {
                File.Delete(path);
                var bucketDir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(bucketDir) && Directory.Exists(bucketDir) && !Directory.EnumerateFileSystemEntries(bucketDir).Any())
                    Directory.Delete(bucketDir);
            }
            catch (Exception ex)
            {
                Logs.ErrorLogManager(ex);
            }
        }
        finally { _gate.Release(); }
    }

    internal string GetBucketDirectory()
    {
        var gamesRoot = Path.GetFullPath(_settingsService.GetGamesRootDirectory())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .ToLowerInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(gamesRoot));
        var bucket = Convert.ToHexStringLower(hash.AsSpan(0, 8));
        return Path.Combine(_options.Directory, bucket);
    }

    private string? GetManifestPath(string gameId)
    {
        if (string.IsNullOrWhiteSpace(gameId) || gameId.Contains('/') || gameId.Contains('\\')) return null;

        try
        {
            var root = Path.GetFullPath(GetBucketDirectory()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var file = Path.GetFullPath(Path.Combine(root, $"{gameId}{ManifestExtension}"));
            var parent = Path.GetDirectoryName(file)?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(parent, root, StringComparison.OrdinalIgnoreCase) ? file : null;
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
        {
            return null;
        }
    }

    private static async Task EncodeFileAsync(string path, InstalledGameManifest manifest, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var sortedFiles = new SortedDictionary<string, ManifestFileEntry>(StringComparer.Ordinal);
        foreach (var (relativePath, digest) in manifest.Files)
            sortedFiles[relativePath] = new ManifestFileEntry(digest.Size, digest.Sha256.ToLowerInvariant(), digest.LastModifiedUtcTicks);

        var payload = new ManifestPayload(
            manifest.GameId,
            manifest.Id.ToString(),
            manifest.Name,
            manifest.Version,
            manifest.Tipo,
            sortedFiles);

        await AtomicFileWriter.WriteAllTextAsync(path, JsonSerializer.Serialize(payload, JsonOptions), ct).ConfigureAwait(false);
    }

    private static async Task<InstalledGameManifest?> DecodeFileAsync(string path, string expectedGameId, CancellationToken ct)
    {
        var json = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
        var payload = JsonSerializer.Deserialize<ManifestPayload>(json, JsonOptions);
        if (payload is null ||
            !string.Equals(payload.GameId, expectedGameId, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(payload.Name) ||
            !string.Equals(GameInfo.CreateGameId(payload.Name), expectedGameId, StringComparison.Ordinal) ||
            payload.Version is null ||
            payload.Files is null ||
            !Guid.TryParse(payload.Id, out var id))
            return null;

        var files = new Dictionary<string, InstalledGameFileDigest>(payload.Files.Count, StringComparer.Ordinal);
        foreach (var (relativePath, entry) in payload.Files)
        {
            if (!InstalledGameIntegrity.IsValidRelativePath(relativePath) ||
                entry is null ||
                entry.Size < 0 ||
                !InstalledGameIntegrity.IsValidSha256(entry.Sha256))
                return null;

            files[relativePath] = new InstalledGameFileDigest(
                entry.Size,
                entry.Sha256.ToLowerInvariant(),
                entry.LastModifiedUtcTicks);
        }

        return new InstalledGameManifest(payload.GameId, id, payload.Name, payload.Version, payload.Tipo, files);
    }

    private sealed record ManifestPayload(
        string GameId,
        string Id,
        string Name,
        string Version,
        string? Tipo,
        IDictionary<string, ManifestFileEntry> Files);

    private sealed record ManifestFileEntry(long Size, string Sha256, long? LastModifiedUtcTicks = null);
}
