using LostieLauncher.Models;
using LostieLauncher.Utils;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace LostieLauncher.Tests.Utils;

public sealed class InstalledGameIntegrityTests : IDisposable
{
    private readonly TempDirectoryFixture _temp = new("game-integrity");

    public void Dispose() => _temp.Dispose();

    private static string Sha256Of(string content) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private (string GameDir, InstalledGameManifest Manifest) CreateInstalledGame(
        bool includeTicks = true,
        string exeContent = "original-exe",
        string dataContent = "original-data")
    {
        var gameDir = _temp.Combine("Demo Game");
        Directory.CreateDirectory(Path.Combine(gameDir, "Data"));
        var exePath = Path.Combine(gameDir, "Game.exe");
        var dataPath = Path.Combine(gameDir, "Data", "Actors.rxdata");
        File.WriteAllText(exePath, exeContent);
        File.WriteAllText(dataPath, dataContent);

        var files = new Dictionary<string, InstalledGameFileDigest>
        {
            ["Game.exe"] = new(
                new FileInfo(exePath).Length,
                Sha256Of(exeContent),
                includeTicks ? File.GetLastWriteTimeUtc(exePath).Ticks : null),
            ["Data/Actors.rxdata"] = new(
                new FileInfo(dataPath).Length,
                Sha256Of(dataContent),
                includeTicks ? File.GetLastWriteTimeUtc(dataPath).Ticks : null)
        };

        var manifest = new InstalledGameManifest("demo-game", Guid.NewGuid(), "Demo Game", "1.0.0", null, files);
        return (gameDir, manifest);
    }

    [Fact]
    public async Task VerifyAsync_WhenFilesMatchSizeAndModificationTime_SucceedsWithoutRefreshing()
    {
        var (gameDir, manifest) = CreateInstalledGame();

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeTrue();
        result.WasRefreshed.ShouldBeFalse();
        result.Manifest.ShouldBeSameAs(manifest);
    }

    [Fact]
    public async Task VerifyAsync_WhenExtraRuntimeFilesExist_IgnoresThemAndSucceeds()
    {
        var (gameDir, manifest) = CreateInstalledGame();
        Directory.CreateDirectory(Path.Combine(gameDir, "Save"));
        File.WriteAllText(Path.Combine(gameDir, "Save", "Game.rxdata"), "player save");

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task VerifyAsync_WhenModificationTimeChangedButContentMatches_RehashesAndRefreshesManifest()
    {
        var (gameDir, manifest) = CreateInstalledGame();
        var exePath = Path.Combine(gameDir, "Game.exe");
        var shifted = File.GetLastWriteTimeUtc(exePath).AddMinutes(5);
        File.SetLastWriteTimeUtc(exePath, shifted);

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeTrue();
        result.WasRefreshed.ShouldBeTrue();
        result.Manifest.ShouldNotBeNull();
        result.Manifest.Files["Game.exe"].LastModifiedUtcTicks.ShouldBe(shifted.Ticks);
    }

    [Fact]
    public async Task VerifyAsync_WhenManifestLacksModificationTimes_HashesAndPopulatesThem()
    {
        var (gameDir, manifest) = CreateInstalledGame(includeTicks: false);

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeTrue();
        result.WasRefreshed.ShouldBeTrue();
        result.Manifest.ShouldNotBeNull();
        result.Manifest.Files["Game.exe"].LastModifiedUtcTicks.ShouldNotBeNull();
        result.Manifest.Files["Data/Actors.rxdata"].LastModifiedUtcTicks.ShouldNotBeNull();
    }

    [Fact]
    public async Task VerifyAsync_WhenFileSizeChanges_ReturnsMismatch()
    {
        var (gameDir, manifest) = CreateInstalledGame();
        File.AppendAllText(Path.Combine(gameDir, "Game.exe"), "!");

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeFalse();
        result.FailureReason.ShouldNotBeNull();
        result.FailureReason.ShouldContain("size mismatch");
    }

    [Fact]
    public async Task VerifyAsync_WhenSameSizeFileIsTamperedWithUpdatedTimestamp_DetectsDigestMismatch()
    {
        var (gameDir, manifest) = CreateInstalledGame(exeContent: "original-exe");
        var exePath = Path.Combine(gameDir, "Game.exe");
        var nextTime = File.GetLastWriteTimeUtc(exePath).AddSeconds(2);
        File.WriteAllText(exePath, "tampered-exe");
        File.SetLastWriteTimeUtc(exePath, nextTime);

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeFalse();
        result.FailureReason.ShouldNotBeNull();
        result.FailureReason.ShouldContain("digest mismatch");
    }

    [Fact]
    public async Task VerifyAsync_WhenManifestFileIsMissing_ReturnsMismatch()
    {
        var (gameDir, manifest) = CreateInstalledGame();
        File.Delete(Path.Combine(gameDir, "Data", "Actors.rxdata"));

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeFalse();
        result.FailureReason.ShouldNotBeNull();
        result.FailureReason.ShouldContain("missing file");
    }

    [Fact]
    public async Task VerifyAsync_WhenDirectoryIsJunctionEscapingGameRoot_ReturnsMismatch()
    {
        var outside = _temp.Combine("outside");
        Directory.CreateDirectory(outside);
        var outsideFile = Path.Combine(outside, "Actors.rxdata");
        File.WriteAllText(outsideFile, "original-data");

        var (gameDir, manifest) = CreateInstalledGame();
        var dataDir = Path.Combine(gameDir, "Data");
        Directory.Delete(dataDir, recursive: true);
        Assert.SkipUnless(TryCreateJunction(dataDir, outside), "Junctions cannot be created in this environment.");

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);

        result.IsValid.ShouldBeFalse();
        result.FailureReason.ShouldNotBeNull();
        result.FailureReason.ShouldContain("escapes game directory");
    }

    [Theory]
    [InlineData("../outside.exe")]
    [InlineData("/absolute.exe")]
    [InlineData("Data\\backslash.bin")]
    [InlineData("C:drive.exe")]
    [InlineData("Data/./Actors.rxdata")]
    [InlineData("")]
    public async Task VerifyAsync_WhenManifestContainsInvalidRelativePath_ReturnsMismatch(string badPath)
    {
        var (gameDir, manifest) = CreateInstalledGame();
        var tamperedManifest = manifest with
        {
            Files = new Dictionary<string, InstalledGameFileDigest>
            {
                [badPath] = new(1, Sha256Of("x"), null)
            }
        };

        var result = await InstalledGameIntegrity.VerifyAsync(gameDir, tamperedManifest);

        result.IsValid.ShouldBeFalse();
        result.FailureReason.ShouldNotBeNull();
    }

    [Fact]
    public async Task VerifyAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        var (gameDir, manifest) = CreateInstalledGame(includeTicks: false);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Should.ThrowAsync<OperationCanceledException>(() => InstalledGameIntegrity.VerifyAsync(gameDir, manifest, ct: cts.Token));
    }

    [Fact]
    public void ReconcileInstalledGames_WhenRegistryIsTampered_UsesTrustedManifestMetadataAndReportsMismatch()
    {
        var id = Guid.NewGuid();
        var manifest = new InstalledGameManifest("demo-game", id, "Demo Game", "1.0.0", null, new Dictionary<string, InstalledGameFileDigest>());
        var tamperedRegistry = new List<LocalGameInfo>
        {
            new() { Id = id, Nombre = "Demo Game", Version = "999", Tipo = "tampered" }
        };
        var mismatches = new List<(InstalledGameManifest, LocalGameInfo)>();

        var result = InstalledGameIntegrity.ReconcileInstalledGames(
            tamperedRegistry,
            [manifest],
            _ => true,
            (m, r) => mismatches.Add((m, r)));

        result.ShouldHaveSingleItem();
        result[0].Version.ShouldBe("1.0.0");
        result[0].Tipo.ShouldBeNull();
        mismatches.ShouldHaveSingleItem();
    }

    [Fact]
    public void ReconcileInstalledGames_WhenEntryHasNoManifest_PreservesLegacyRegistryEntry()
    {
        var legacy = new LocalGameInfo { Id = Guid.NewGuid(), Nombre = "Legacy Game", Version = "1.2.0" };

        var result = InstalledGameIntegrity.ReconcileInstalledGames([legacy], [], _ => true);

        result.ShouldHaveSingleItem();
        result[0].Nombre.ShouldBe("Legacy Game");
        result[0].Version.ShouldBe("1.2.0");
    }

    [Fact]
    public void ReconcileInstalledGames_WhenRegistryLosesManifestedGame_KeepsItOnlyIfDirectoryExists()
    {
        var present = new InstalledGameManifest("present", Guid.NewGuid(), "Present", "1.0.0", null, new Dictionary<string, InstalledGameFileDigest>());
        var gone = new InstalledGameManifest("gone", Guid.NewGuid(), "Gone", "1.0.0", null, new Dictionary<string, InstalledGameFileDigest>());

        var result = InstalledGameIntegrity.ReconcileInstalledGames(
            [],
            [present, gone],
            name => name == "Present");

        result.ShouldHaveSingleItem();
        result[0].Nombre.ShouldBe("Present");
    }

    private static bool TryCreateJunction(string linkPath, string targetPath)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{linkPath}\" \"{targetPath}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            if (process is null) return false;
            process.WaitForExit(10_000);
            return process.HasExited && process.ExitCode == 0 && Directory.Exists(linkPath);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
