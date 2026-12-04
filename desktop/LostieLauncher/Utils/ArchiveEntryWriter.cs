using LostieLauncher.Models;
using System.IO;
using System.Security.Cryptography;

namespace LostieLauncher.Utils;

internal sealed class ArchiveEntryWriter(long archiveBytes, ArchiveExtractionLimits limits)
{
    private readonly byte[] _buffer = new byte[GameArchiveInstaller.BufferSize];
    private long _expandedBytes;

    internal (long Size, string Sha256) Copy(Stream source, Stream destination, Action<long> advance, CancellationToken ct)
    {
        var previousBytes = _expandedBytes;
        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int read;
        while ((read = source.Read(_buffer)) > 0)
        {
            ct.ThrowIfCancellationRequested();
            _expandedBytes = AddExpandedBytes(_expandedBytes, read, archiveBytes, limits);
            destination.Write(_buffer, 0, read);
            hasher.AppendData(_buffer, 0, read);
            advance(read);
        }

        return (_expandedBytes - previousBytes, Convert.ToHexStringLower(hasher.GetHashAndReset()));
    }

    internal static long AddExpandedBytes(long total, long added, long archiveBytes, ArchiveExtractionLimits limits)
    {
        if (added > limits.MaxExpandedBytes - total)
            throw new InvalidDataException($"Archive exceeds the {limits.MaxExpandedBytes}-byte expanded size limit.");

        total += added;
        if (total > limits.CompressionRatioThresholdBytes && archiveBytes > 0 && (total - 1) / archiveBytes >= limits.MaxCompressionRatio)
            throw new InvalidDataException($"Archive exceeds the {limits.MaxCompressionRatio}x compression ratio limit.");

        return total;
    }
}
