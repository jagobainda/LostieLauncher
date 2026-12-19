using LostieLauncher.Models;
using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public sealed class InstalledGameIntegrityTests
{
    [Fact]
    public void ReconcileInstalledGames_WhenRegistryIsTampered_UsesTrustedManifestMetadataAndReportsMismatch()
    {
        var id = Guid.NewGuid();
        var manifest = new InstalledGameManifest("demo-game", id, "Demo Game", "1.0.0", null);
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
        var present = new InstalledGameManifest("present", Guid.NewGuid(), "Present", "1.0.0", null);
        var gone = new InstalledGameManifest("gone", Guid.NewGuid(), "Gone", "1.0.0", null);

        var result = InstalledGameIntegrity.ReconcileInstalledGames(
            [],
            [present, gone],
            name => name == "Present");

        result.ShouldHaveSingleItem();
        result[0].Nombre.ShouldBe("Present");
    }
}
