using LostieLauncher.Models;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LostieLauncher.Services;

public interface IInstalledGameManifestStore
{
    public Task<IReadOnlyList<InstalledGameManifest>> ReadAllAsync(CancellationToken ct = default);
    public Task WriteAsync(InstalledGameManifest manifest, CancellationToken ct = default);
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
                    else Logs.ErrorLogManager($"Ignoring invalid internal game manifest '{fileName}'.");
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

        var payload = new ManifestPayload(
            manifest.GameId,
            manifest.Id.ToString(),
            manifest.Name,
            manifest.Version,
            manifest.Tipo);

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
            !Guid.TryParse(payload.Id, out var id))
            return null;

        return new InstalledGameManifest(payload.GameId, id, payload.Name, payload.Version, payload.Tipo);
    }

    private sealed record ManifestPayload(
        string GameId,
        string Id,
        string Name,
        string Version,
        string? Tipo);
}
