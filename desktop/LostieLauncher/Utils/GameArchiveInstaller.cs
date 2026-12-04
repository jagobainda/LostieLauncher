using LostieLauncher.Models;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;
using System.IO;
using System.Text;

namespace LostieLauncher.Utils;

public static class GameArchiveInstaller
{
    private const long EntryProgressCostBytes = 64 * 1024;
    internal const int BufferSize = 81920;

    public static FileStream OpenArchive(string zipPath) => new(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize);

    internal static async Task<IReadOnlyDictionary<string, InstalledGameFileDigest>> ExtractAsync(
        Stream archiveStream,
        string extractDir,
        IProgress<int>? progress,
        CancellationToken ct,
        ArchiveExtractionLimits limits) => await Task.Run(() =>
    {
        var tempDir = extractDir + ".tmp";
        var backupDir = extractDir + ".old";

        if (!DeleteLeftoverDirectory(tempDir))
            throw new IOException($"Could not clear the leftover extraction folder '{tempDir}'.");

        RestoreInterruptedSwap(backupDir, extractDir);

        Directory.CreateDirectory(tempDir);
        try
        {
            Logs.DebugLogManager("Extracting archive.");
            archiveStream.Position = 0;
            var archiveBytes = archiveStream.Length;
            var factory = ArchiveFactory.FindFactory<IArchiveFactory>(archiveStream);
            var entryEncoding = factory.KnownArchiveType == ArchiveType.Zip
                ? CodePagesEncodingProvider.Instance.GetEncoding(850) ?? throw new NotSupportedException("CP850 encoding is unavailable.")
                : Encoding.UTF8;
            var readerOptions = new ReaderOptions
            {
                ArchiveEncoding = new ArchiveEncoding { Default = entryEncoding },
                LeaveStreamOpen = true
            };

            var tempDirFull = Path.GetFullPath(tempDir) + Path.DirectorySeparatorChar;
            var entryCount = 0;
            var digests = new Dictionary<string, InstalledGameFileDigest>(StringComparer.OrdinalIgnoreCase);
            using (var archive = factory.OpenArchive(archiveStream, readerOptions))
            {
                var (entries, declaredBytes) = ReadEntriesWithinLimits(archive, archiveBytes, limits, ct);
                var totalUnits = declaredBytes + entries.Count * EntryProgressCostBytes;
                var doneUnits = 0L;
                var lastPercent = -1;
                Action<long> advance = units =>
                {
                    doneUnits += units;
                    var percent = totalUnits > 0 ? (int)Math.Min(doneUnits * 100 / totalUnits, 100) : 100;
                    if (percent <= lastPercent) return;
                    lastPercent = percent;
                    progress?.Report(percent);
                };

                advance(0);
                var writer = new ArchiveEntryWriter(archiveBytes, limits);
                foreach (var entry in entries)
                {
                    ct.ThrowIfCancellationRequested();
                    var destPath = Path.GetFullPath(Path.Combine(tempDir, entry.Key!));
                    if (!destPath.StartsWith(tempDirFull, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException($"Zip Slip attempt detected in entry: {entry.Key}");
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
                    long entrySize;
                    string sha256;
                    using (var entryStream = entry.OpenEntryStream())
                    using (var outStream = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        (entrySize, sha256) = writer.Copy(entryStream, outStream, advance, ct);

                    var relativePath = Path.GetRelativePath(tempDirFull, destPath).Replace('\\', '/');
                    digests[relativePath] = new InstalledGameFileDigest(
                        entrySize,
                        sha256,
                        InstalledGameIntegrity.GetLastModifiedUtcTicks(destPath));
                    advance(EntryProgressCostBytes);
                    entryCount++;
                }
            }
            Logs.DebugLogManager($"Temp extraction complete: {entryCount} files.");

            ct.ThrowIfCancellationRequested();
            AtomicSwapDirectories(tempDir, backupDir, extractDir);
            Logs.DebugLogManager($"Extraction complete: {entryCount} files installed.");
            return (IReadOnlyDictionary<string, InstalledGameFileDigest>)digests;
        }
        catch
        {
            DeleteLeftoverDirectory(tempDir);
            throw;
        }
    }, ct);

    private static (List<IArchiveEntry> Files, long DeclaredBytes) ReadEntriesWithinLimits(
        IArchive archive, long archiveBytes, ArchiveExtractionLimits limits, CancellationToken ct)
    {
        var files = new List<IArchiveEntry>();
        var entryCount = 0;
        var declaredBytes = 0L;
        foreach (var entry in archive.Entries)
        {
            ct.ThrowIfCancellationRequested();
            if (++entryCount > limits.MaxEntries)
                throw new InvalidDataException($"Archive exceeds the {limits.MaxEntries}-entry limit.");
            if (entry.IsDirectory || entry.Key is null) continue;

            declaredBytes = ArchiveEntryWriter.AddExpandedBytes(declaredBytes, Math.Max(entry.Size, 0), archiveBytes, limits);
            files.Add(entry);
        }

        return (files, declaredBytes);
    }

    private static void RestoreInterruptedSwap(string backupDir, string extractDir)
    {
        if (!Directory.Exists(backupDir)) return;

        if (Directory.Exists(extractDir))
        {
            DeleteLeftoverDirectory(backupDir);
            return;
        }

        try
        {
            Directory.Move(backupDir, extractDir);
            Logs.InfoLogManager("Restored the previous installation left behind by an interrupted directory swap.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private static bool DeleteLeftoverDirectory(string path)
    {
        try
        {
            if (!Directory.Exists(path)) return true;

            var result = DirectoryRemover.Delete(path);
            if (!result.Deleted) Logs.ErrorLogManager($"Could not remove leftover directory '{path}' after {result.Attempts} attempt(s). Blocked at: {result.BlockingPath}.");

            return result.Deleted;
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return false;
        }
    }

    internal static void AtomicSwapDirectories(string sourceDir, string backupDir, string targetDir)
    {
        var hadExisting = Directory.Exists(targetDir);
        if (hadExisting)
        {
            DeleteLeftoverDirectory(backupDir);
            Directory.Move(targetDir, backupDir);
        }

        try
        {
            Directory.Move(sourceDir, targetDir);
        }
        catch
        {
            if (hadExisting)
            {
                try { Directory.Move(backupDir, targetDir); } catch { }
            }
            throw;
        }

        if (hadExisting) DeleteLeftoverDirectory(backupDir);
    }
}
