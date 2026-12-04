using System.IO;

namespace LostieLauncher.Utils;

internal static class LocalJsonFile
{
    internal static async Task<string?> ReadTextAsync(string path, int maxBytes, CancellationToken ct = default)
    {
        if (!File.Exists(path)) return null;

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true);
        using var reader = new StreamReader(stream, leaveOpen: true);
        EnsureWithinLimit(path, stream.Length, maxBytes);
        return await reader.ReadToEndAsync(ct).ConfigureAwait(false);
    }

    internal static void EnsureWithinLimit(string path, long bytes, int maxBytes)
    {
        if (bytes > maxBytes)
            throw new InvalidDataException($"{Path.GetFileName(path)} exceeds the {maxBytes}-byte limit.");
    }
}
