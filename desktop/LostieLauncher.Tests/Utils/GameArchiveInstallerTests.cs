using LostieLauncher.Models;
using LostieLauncher.Utils;
using System.IO.Compression;

namespace LostieLauncher.Tests.Utils;

public class GameArchiveInstallerTests
{
    [Theory]
    [InlineData("cp850", "UEsDBBQAAAAAAAAAIQDDdgvxBgAAAAYAAAAKAAAAVHJvdsZvLnR4dHNhbXBsZVBLAQIUABQAAAAAAAAAIQDDdgvxBgAAAAYAAAAKAAAAAAAAAAAAAACAAQAAAABUcm92xm8udHh0UEsFBgAAAAABAAEAOAAAAC4AAAAAAA==")]
    [InlineData("efs", "UEsDBBQAAAgAAAAAIQDDdgvxBgAAAAYAAAALAAAAVHJvdsOjby50eHRzYW1wbGVQSwECFAAUAAAIAAAAACEAw3YL8QYAAAAGAAAACwAAAAAAAAAAAAAAgAEAAAAAVHJvdsOjby50eHRQSwUGAAAAAAEAAQA5AAAALwAAAAAA")]
    [InlineData("unicode-path", "UEsDBBQAAAAAAAAAIQDDdgvxBgAAAAYAAAAMABQARmFsbGJhY2sudHh0dXAQAAGsjks4VHJvdsOjby50eHRzYW1wbGVQSwECFAAUAAAAAAAAACEAw3YL8QYAAAAGAAAADAAUAAAAAAAAAAAAgAEAAAAARmFsbGJhY2sudHh0dXAQAAGsjks4VHJvdsOjby50eHRQSwUGAAAAAAEAAQBOAAAARAAAAAAA")]
    public async Task ExtractAsync_WithAnAccentedZipEntry_PreservesTheFileName(string fixture, string zipBase64)
    {
        using var root = new TempDirectoryFixture($"zip-name-{fixture}");
        using var archive = new MemoryStream(Convert.FromBase64String(zipBase64));
        var extractDir = root.Combine("Demo");

        await GameArchiveInstaller.ExtractAsync(archive, extractDir, null, default, ArchiveExtractionLimits.Default);

        Directory.EnumerateFiles(extractDir).Select(Path.GetFileName).ShouldBe(["Trovão.txt"]);
        (await File.ReadAllTextAsync(Path.Combine(extractDir, "Trovão.txt"))).ShouldBe("sample");
    }

    [Theory]
    [InlineData(2, 1024, 100, 1024)]
    [InlineData(3, 511, 100, 1024)]
    [InlineData(3, 1024, 1, 128)]
    public async Task ExtractAsync_WhenArchiveExceedsALimit_LeavesPreviousInstallationIntact(
        int maxEntries, long maxExpandedBytes, int maxCompressionRatio, long ratioThreshold)
    {
        using var root = new TempDirectoryFixture("extract-limit");
        var extractDir = root.Combine("Demo");
        var previousFile = Path.Combine(extractDir, "previous.txt");
        Directory.CreateDirectory(extractDir);
        await File.WriteAllTextAsync(previousFile, "previous version");
        using var archive = new MemoryStream(ZipArchiveWithFiles(2, 256, includeDirectory: true));
        var limits = new ArchiveExtractionLimits(maxEntries, maxExpandedBytes, maxCompressionRatio, ratioThreshold);

        await Should.ThrowAsync<InvalidDataException>(() => GameArchiveInstaller.ExtractAsync(archive, extractDir, null, default, limits));

        (await File.ReadAllTextAsync(previousFile)).ShouldBe("previous version");
        Directory.EnumerateFiles(extractDir).ShouldHaveSingleItem();
        Directory.Exists(extractDir + ".tmp").ShouldBeFalse();
    }

    [Fact]
    public async Task ExtractAsync_WhenArchiveIsAtEntryAndByteLimits_InstallsAllFiles()
    {
        using var root = new TempDirectoryFixture("extract-at-limit");
        var extractDir = root.Combine("Demo");
        using var archive = new MemoryStream(ZipArchiveWithFiles(2, 256, includeDirectory: true));
        var limits = new ArchiveExtractionLimits(MaxEntries: 3, MaxExpandedBytes: 512, MaxCompressionRatio: 1, CompressionRatioThresholdBytes: 512);

        await GameArchiveInstaller.ExtractAsync(archive, extractDir, null, default, limits);

        var files = new DirectoryInfo(extractDir).GetFiles("*", SearchOption.AllDirectories);
        files.Length.ShouldBe(2);
        files.Sum(file => file.Length).ShouldBe(512);
    }

    [Fact]
    public async Task ExtractAsync_WhenTheLeftoverTempDirectoryCannotBeCleared_AbortsAndLeavesTheInstallUntouched()
    {
        using var root = new TempDirectoryFixture("extract-leftover");
        var extractDir = root.Combine("Demo");
        var tempDir = extractDir + ".tmp";
        Directory.CreateDirectory(extractDir);
        File.WriteAllText(Path.Combine(extractDir, "game.exe"), "v1.0");
        Directory.CreateDirectory(tempDir);
        var strandedPath = Path.Combine(tempDir, "stranded.bin");
        File.WriteAllText(strandedPath, "half-extracted v2.0");
        using var lockedFile = new FileStream(strandedPath, FileMode.Open, FileAccess.Read, FileShare.None);

        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, TestData.ZipWithSingleEntry());

        await Should.ThrowAsync<IOException>(() => ExtractFileAsync(zipPath, extractDir));

        File.ReadAllText(Path.Combine(extractDir, "game.exe")).ShouldBe("v1.0");
        Directory.EnumerateFiles(extractDir).Count().ShouldBe(1);
        File.Exists(strandedPath).ShouldBeTrue();
    }

    [Fact]
    public async Task ExtractAsync_WhenTheLeftoverTempDirectoryCanBeCleared_InstallsTheNewVersion()
    {
        using var root = new TempDirectoryFixture("extract-leftover-clean");
        var extractDir = root.Combine("Demo");
        Directory.CreateDirectory(extractDir);
        File.WriteAllText(Path.Combine(extractDir, "game.exe"), "v1.0");
        Directory.CreateDirectory(extractDir + ".tmp");
        File.WriteAllText(Path.Combine(extractDir + ".tmp", "stranded.bin"), "half-extracted v2.0");

        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, TestData.ZipWithSingleEntry());

        await ExtractFileAsync(zipPath, extractDir);

        File.ReadAllText(Path.Combine(extractDir, "game.exe")).ShouldBe("v2.0");
        File.Exists(Path.Combine(extractDir, "stranded.bin")).ShouldBeFalse();
        Directory.Exists(extractDir + ".tmp").ShouldBeFalse();
    }

    [Theory]
    [InlineData(1, 4 * 1024 * 1024)]
    [InlineData(50, 1)]
    public async Task ExtractAsync_ReportsIncreasingProgressFromZeroTo100(int fileCount, int fileSize)
    {
        using var root = new TempDirectoryFixture("extract-progress");
        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, ZipArchiveWithFiles(fileCount, fileSize));
        var reports = new List<int>();
        var progress = Substitute.For<IProgress<int>>();
        progress.When(p => p.Report(Arg.Any<int>())).Do(c => reports.Add(c.Arg<int>()));

        await ExtractFileAsync(zipPath, root.Combine("Demo"), progress);

        reports.First().ShouldBe(0);
        reports.Last().ShouldBe(100);
        reports.ShouldBe(reports.Distinct().Order());
        reports.Count.ShouldBeGreaterThan(10);
    }

    [Fact]
    public async Task ExtractAsync_WhenCancelledInsideAnEntry_StopsBeforeTheSwapAndLeavesThePreviousInstall()
    {
        using var root = new TempDirectoryFixture("extract-cancel");
        var extractDir = root.Combine("Demo");
        Directory.CreateDirectory(extractDir);
        File.WriteAllText(Path.Combine(extractDir, "game.exe"), "v1.0");
        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, ZipArchiveWithFiles(1, 4 * 1024 * 1024));
        using var cts = new CancellationTokenSource();
        var reports = new List<int>();
        var progress = Substitute.For<IProgress<int>>();
        progress.When(p => p.Report(Arg.Any<int>())).Do(c =>
        {
            reports.Add(c.Arg<int>());
            if (c.Arg<int>() > 0) cts.Cancel();
        });

        await Should.ThrowAsync<OperationCanceledException>(() => ExtractFileAsync(zipPath, extractDir, progress, cts.Token));

        reports.Last().ShouldBeLessThan(50);
        File.ReadAllText(Path.Combine(extractDir, "game.exe")).ShouldBe("v1.0");
        Directory.Exists(extractDir + ".tmp").ShouldBeFalse();
        File.Exists(zipPath).ShouldBeTrue();
    }

    [Fact]
    public async Task ExtractAsync_WhenAPreviousSwapWasInterruptedAndExtractionFails_RestoresTheBackup()
    {
        using var root = new TempDirectoryFixture("extract-interrupted-swap-fail");
        var extractDir = root.Combine("Demo");
        Directory.CreateDirectory(extractDir + ".old");
        File.WriteAllText(Path.Combine(extractDir + ".old", "game.exe"), "v1.0");
        var zipPath = root.Combine("demo.zip");
        File.WriteAllText(zipPath, "not-a-zip");

        await Should.ThrowAsync<Exception>(() => ExtractFileAsync(zipPath, extractDir));

        File.ReadAllText(Path.Combine(extractDir, "game.exe")).ShouldBe("v1.0");
        Directory.Exists(extractDir + ".old").ShouldBeFalse();
    }

    [Fact]
    public async Task ExtractAsync_WhenAPreviousSwapWasInterrupted_InstallsTheNewVersionAndRemovesTheBackup()
    {
        using var root = new TempDirectoryFixture("extract-interrupted-swap");
        var extractDir = root.Combine("Demo");
        Directory.CreateDirectory(extractDir + ".old");
        File.WriteAllText(Path.Combine(extractDir + ".old", "game.exe"), "v1.0");
        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, TestData.ZipWithSingleEntry());

        await ExtractFileAsync(zipPath, extractDir);

        File.ReadAllText(Path.Combine(extractDir, "game.exe")).ShouldBe("v2.0");
        Directory.Exists(extractDir + ".old").ShouldBeFalse();
    }

    [Fact]
    public async Task ExtractAsync_WhenTheBackupIsBlocked_DeletesNothingAfterTheBlockedFile()
    {
        using var root = new TempDirectoryFixture("extract-blocked-backup");
        var extractDir = root.Combine("Demo");
        var backupDir = extractDir + ".old";
        Directory.CreateDirectory(extractDir);
        Directory.CreateDirectory(Path.Combine(backupDir, "Data"));
        Directory.CreateDirectory(Path.Combine(backupDir, "Empty"));
        foreach (var file in new[] { "Game.exe", "Data\\map.dat" }) File.WriteAllText(Path.Combine(backupDir, file), "v1.0");
        string[] ReadBackup() => [.. Directory.EnumerateFileSystemEntries(backupDir, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)];
        var before = ReadBackup();
        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, TestData.ZipWithSingleEntry());
        using var blocker = new FileStream(Path.Combine(backupDir, "Game.exe"), FileMode.Open, FileAccess.Read, FileShare.Read);

        await Should.ThrowAsync<IOException>(() => ExtractFileAsync(zipPath, extractDir));

        ReadBackup().ShouldBe(before);
    }

    [Fact]
    public async Task OpenArchive_WhileOpen_RefusesWritesDeletesAndRenamesOfTheArchive()
    {
        using var root = new TempDirectoryFixture("open-archive-share");
        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, TestData.ZipWithSingleEntry());

        await using var archive = GameArchiveInstaller.OpenArchive(zipPath);

        Should.Throw<IOException>(() => new FileStream(zipPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite).Dispose());
        Should.Throw<IOException>(() => File.Delete(zipPath));
        Should.Throw<IOException>(() => File.Move(zipPath, zipPath + ".moved"));
    }

    [Fact]
    public async Task ExtractAsync_WithNestedEntries_WritesTheirContents()
    {
        using var root = new TempDirectoryFixture("extract-nested");
        var extractDir = root.Combine("Demo");
        var zipPath = root.Combine("demo.zip");
        File.WriteAllBytes(zipPath, TestData.Zip(("Game.exe", "exe-bytes"), ("Data/Map001.rxdata", "map-data-bytes")));

        await ExtractFileAsync(zipPath, extractDir);

        File.ReadAllText(Path.Combine(extractDir, "Game.exe")).ShouldBe("exe-bytes");
        File.ReadAllText(Path.Combine(extractDir, "Data", "Map001.rxdata")).ShouldBe("map-data-bytes");
    }

    private static async Task ExtractFileAsync(string zipPath, string extractDir, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        await using var archive = GameArchiveInstaller.OpenArchive(zipPath);
        await GameArchiveInstaller.ExtractAsync(archive, extractDir, progress, ct, ArchiveExtractionLimits.Default);
    }

    private static byte[] ZipArchiveWithFiles(int fileCount, int fileSize, bool includeDirectory = false)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            if (includeDirectory) archive.CreateEntry("folder/");
            for (var i = 0; i < fileCount; i++)
            {
                using var entry = archive.CreateEntry($"file{i}.bin").Open();
                entry.Write(new byte[fileSize]);
            }
        }

        return buffer.ToArray();
    }

    [Fact]
    public void AtomicSwapDirectories_FreshInstall_MovesSourceToTargetAndCleansUp()
    {
        using var root = new TempDirectoryFixture("atomicswap-fresh");
        var source = root.Combine("source");
        var backup = root.Combine("backup");
        var target = root.Combine("target");

        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "game.exe"), "v1.0");

        GameArchiveInstaller.AtomicSwapDirectories(source, backup, target);

        Directory.Exists(source).ShouldBeFalse();
        Directory.Exists(target).ShouldBeTrue();
        File.Exists(Path.Combine(target, "game.exe")).ShouldBeTrue();
        File.ReadAllText(Path.Combine(target, "game.exe")).ShouldBe("v1.0");
        Directory.Exists(backup).ShouldBeFalse();
    }

    [Fact]
    public void AtomicSwapDirectories_Update_SwapsTargetToBackupSourceToTargetAndDeletesBackup()
    {
        using var root = new TempDirectoryFixture("atomicswap-update");
        var source = root.Combine("source");
        var backup = root.Combine("backup");
        var target = root.Combine("target");

        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "game.exe"), "v2.0");
        File.WriteAllText(Path.Combine(source, "new.dll"), "new");

        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "game.exe"), "v1.0");
        File.WriteAllText(Path.Combine(target, "old.dll"), "orphan");

        GameArchiveInstaller.AtomicSwapDirectories(source, backup, target);

        Directory.Exists(source).ShouldBeFalse();
        Directory.Exists(target).ShouldBeTrue();
        File.Exists(Path.Combine(target, "game.exe")).ShouldBeTrue();
        File.ReadAllText(Path.Combine(target, "game.exe")).ShouldBe("v2.0");
        File.Exists(Path.Combine(target, "new.dll")).ShouldBeTrue();
        File.Exists(Path.Combine(target, "old.dll")).ShouldBeFalse();
        Directory.Exists(backup).ShouldBeFalse();
    }

    [Fact]
    public void AtomicSwapDirectories_LeftoverBackup_IsCleanedBeforeSwap()
    {
        using var root = new TempDirectoryFixture("atomicswap-leftover");
        var source = root.Combine("source");
        var backup = root.Combine("backup");
        var target = root.Combine("target");

        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "game.exe"), "fresh");

        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "game.exe"), "old");

        Directory.CreateDirectory(backup);
        File.WriteAllText(Path.Combine(backup, "stale.txt"), "leftover-from-crash");

        GameArchiveInstaller.AtomicSwapDirectories(source, backup, target);

        Directory.Exists(source).ShouldBeFalse();
        Directory.Exists(target).ShouldBeTrue();
        File.ReadAllText(Path.Combine(target, "game.exe")).ShouldBe("fresh");
        Directory.Exists(backup).ShouldBeFalse();
    }

    [Fact]
    public void AtomicSwapDirectories_WhenThePreviousVersionHasAReadOnlyDirectory_StillDeletesTheBackup()
    {
        using var root = new TempDirectoryFixture("atomicswap-readonly");
        var source = root.Combine("source");
        var backup = root.Combine("backup");
        var target = root.Combine("target");

        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "game.exe"), "v2.0");

        var blocked = Path.Combine(target, "Animations", "Beat_Up_hit_2");
        Directory.CreateDirectory(blocked);
        File.WriteAllText(Path.Combine(target, "game.exe"), "v1.0");
        File.WriteAllText(Path.Combine(blocked, "frame.png"), "pixels");
        File.SetAttributes(blocked, File.GetAttributes(blocked) | FileAttributes.ReadOnly);

        GameArchiveInstaller.AtomicSwapDirectories(source, backup, target);

        Directory.Exists(backup).ShouldBeFalse();
        File.ReadAllText(Path.Combine(target, "game.exe")).ShouldBe("v2.0");
    }
}
