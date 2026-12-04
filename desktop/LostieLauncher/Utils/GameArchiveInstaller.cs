using LostieLauncher.Models;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;
using System.IO;
using System.Security.Cryptography;

namespace LostieLauncher.Utils;

public static class GameArchiveInstaller
{
    private const long EntryProgressCostBytes = 64 * 1024;
    internal const int BufferSize = 81920;

    public static FileStream OpenArchive(string zipPath) => new(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize);

    public static async Task<IReadOnlyDictionary<string, InstalledGameFileDigest>> ExtractAsync(
        Stream archiveStream,
        string extractDir,
        IProgress<int>? progress = null,
        CancellationToken ct = default) => await Task.Run(() =>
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
            var readerOptions = new ReaderOptions
            {
                ArchiveEncoding = new ArchiveEncoding { Default = System.Text.Encoding.UTF8 },
                LeaveStreamOpen = true
            };

            var tempDirFull = Path.GetFullPath(tempDir) + Path.DirectorySeparatorChar;
            var entryCount = 0;
            var digests = new Dictionary<string, InstalledGameFileDigest>(StringComparer.OrdinalIgnoreCase);
            archiveStream.Position = 0;
            using (var archive = ArchiveFactory.OpenArchive(archiveStream, readerOptions))
            {
                var entries = archive.Entries.Where(e => !e.IsDirectory && e.Key is not null).ToList();
                var totalUnits = entries.Sum(e => Math.Max(e.Size, 0) + EntryProgressCostBytes);
                var doneUnits = 0L;
                var lastPercent = -1;
                void Advance(long units)
                {
                    doneUnits += units;
                    var percent = totalUnits > 0 ? (int)Math.Min(doneUnits * 100 / totalUnits, 100) : 100;
                    if (percent <= lastPercent) return;
                    lastPercent = percent;
                    progress?.Report(percent);
                }

                Advance(0);
                var buffer = new byte[BufferSize];
                foreach (var entry in entries)
                {
                    var destPath = Path.GetFullPath(Path.Combine(tempDir, entry.Key!));
                    if (!destPath.StartsWith(tempDirFull, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException($"Zip Slip attempt detected in entry: {entry.Key}");
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
                    var entrySize = 0L;
                    using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    using (var entryStream = entry.OpenEntryStream())
                    using (var outStream = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        int read;
                        while ((read = entryStream.Read(buffer)) > 0)
                        {
                            ct.ThrowIfCancellationRequested();
                            outStream.Write(buffer, 0, read);
                            hasher.AppendData(buffer, 0, read);
                            entrySize += read;
                            Advance(read);
                        }
                    }

                    var relativePath = Path.GetRelativePath(tempDirFull, destPath).Replace('\\', '/');
                    digests[relativePath] = new InstalledGameFileDigest(
                        entrySize,
                        Convert.ToHexStringLower(hasher.GetHashAndReset()),
                        InstalledGameIntegrity.GetLastModifiedUtcTicks(destPath));
                    Advance(EntryProgressCostBytes);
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
