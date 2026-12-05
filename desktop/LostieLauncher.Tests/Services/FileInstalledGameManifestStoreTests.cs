using LostieLauncher.Models;
using LostieLauncher.Services;
using System.Text.Json;

namespace LostieLauncher.Tests.Services;

public sealed class FileInstalledGameManifestStoreTests : IDisposable
{
    private const string ValidHashA = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string ValidHashB = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

    private readonly TempDirectoryFixture _temp = new("manifest-store");
    private readonly ISettingsService _settingsService = Substitute.For<ISettingsService>();
    private string _gamesRoot;

    public FileInstalledGameManifestStoreTests()
    {
        _gamesRoot = _temp.Combine("games-root-a");
        _settingsService.GetGamesRootDirectory().Returns(_ => _gamesRoot);
    }

    private FileInstalledGameManifestStore CreateSut(string? directory = null) =>
        new(new InstalledGameManifestOptions(directory ?? _temp.Combine("manifests")), _settingsService);

    public void Dispose() => _temp.Dispose();

    private static InstalledGameManifest SampleManifest(
        string name = "Demo Game",
        string version = "1.0.0",
        string? tipo = null,
        long? ticks = 123456789L) => new(
            GameInfo.CreateGameId(name),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            name,
            version,
            tipo,
            new Dictionary<string, InstalledGameFileDigest>
            {
                ["Game.exe"] = new(1024, ValidHashA, ticks),
                ["Data/Actors.rxdata"] = new(2048, ValidHashB, ticks)
            });

    [Fact]
    public async Task ReadAsync_WhenManifestDoesNotExist_ReturnsNotFound()
    {
        var sut = CreateSut();

        var lookup = await sut.ReadAsync("demo-game");

        lookup.Status.ShouldBe(InstalledGameManifestLookupStatus.NotFound);
        lookup.Manifest.ShouldBeNull();
    }

    [Fact]
    public async Task WriteAsyncAndReadAsync_RoundTripsManifestAndLeavesNoTempFile()
    {
        var sut = CreateSut();
        var manifest = SampleManifest(tipo: "Beta");

        await sut.WriteAsync(manifest);
        var lookup = await sut.ReadAsync(manifest.GameId);

        lookup.Status.ShouldBe(InstalledGameManifestLookupStatus.Found);
        lookup.Manifest.ShouldNotBeNull();
        lookup.Manifest.GameId.ShouldBe(manifest.GameId);
        lookup.Manifest.Id.ShouldBe(manifest.Id);
        lookup.Manifest.Name.ShouldBe(manifest.Name);
        lookup.Manifest.Version.ShouldBe("1.0.0");
        lookup.Manifest.Tipo.ShouldBe("Beta");
        lookup.Manifest.Files.Count.ShouldBe(2);
        lookup.Manifest.Files["Game.exe"].ShouldBe(new InstalledGameFileDigest(1024, ValidHashA, 123456789L));
        lookup.Manifest.Files["Data/Actors.rxdata"].ShouldBe(new InstalledGameFileDigest(2048, ValidHashB, 123456789L));
        Directory.GetFiles(sut.GetBucketDirectory(), "*.tmp").ShouldBeEmpty();
    }

    [Fact]
    public async Task WriteAsync_NormalizesUppercaseSha256ToLowercaseOnRead()
    {
        var sut = CreateSut();
        var manifest = new InstalledGameManifest(
            "demo-game",
            Guid.NewGuid(),
            "Demo Game",
            "1.0.0",
            null,
            new Dictionary<string, InstalledGameFileDigest>
            {
                ["Game.exe"] = new(10, ValidHashA.ToUpperInvariant(), 42L)
            });

        await sut.WriteAsync(manifest);
        var lookup = await sut.ReadAsync("demo-game");

        lookup.Status.ShouldBe(InstalledGameManifestLookupStatus.Found);
        lookup.Manifest.ShouldNotBeNull();
        lookup.Manifest.Files["Game.exe"].Sha256.ShouldBe(ValidHashA);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("../escape")]
    [InlineData("sub/name")]
    [InlineData("sub\\name")]
    public async Task WriteAsync_WithInvalidGameId_ThrowsIOException(string badGameId)
    {
        var sut = CreateSut();
        var manifest = SampleManifest() with { GameId = badGameId };

        await Should.ThrowAsync<IOException>(() => sut.WriteAsync(manifest));
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("{}")]
    [InlineData("""{"gameId":"other-game","id":"11111111-1111-1111-1111-111111111111","name":"Other Game","version":"1.0.0","files":{}}""")]
    [InlineData("""{"gameId":"demo-game","id":"not-a-guid","name":"Demo Game","version":"1.0.0","files":{}}""")]
    [InlineData("""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"","version":"1.0.0","files":{}}""")]
    [InlineData("""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"Different Name","version":"1.0.0","files":{}}""")]
    [InlineData("""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"Demo Game","version":"1.0.0","files":{"../evil.exe":{"size":1,"sha256":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}}""")]
    [InlineData("""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"Demo Game","version":"1.0.0","files":{"Game.exe":{"size":-1,"sha256":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}}""")]
    [InlineData("""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"Demo Game","version":"1.0.0","files":{"Game.exe":{"size":1,"sha256":"bad-hash"}}}""")]
    public async Task ReadAsync_WhenFileIsCorruptedOrInvalid_ReturnsCorrupted(string payload)
    {
        var sut = CreateSut();
        Directory.CreateDirectory(sut.GetBucketDirectory());
        await File.WriteAllTextAsync(Path.Combine(sut.GetBucketDirectory(), "demo-game.json"), payload);

        var lookup = await sut.ReadAsync("demo-game");

        lookup.Status.ShouldBe(InstalledGameManifestLookupStatus.Corrupted);
        lookup.Manifest.ShouldBeNull();
    }

    [Fact]
    public async Task ReadAllAsync_ReturnsValidManifestsAndSkipsCorruptedFiles()
    {
        var sut = CreateSut();
        await sut.WriteAsync(SampleManifest("Alpha"));
        await sut.WriteAsync(SampleManifest("Bravo"));
        await File.WriteAllTextAsync(Path.Combine(sut.GetBucketDirectory(), "corrupt.json"), "{invalid");

        var all = await sut.ReadAllAsync();

        all.Select(m => m.GameId).ShouldBe(["alpha", "bravo"]);
    }

    [Fact]
    public async Task ReadAllAsync_WhenDirectoryDoesNotExist_ReturnsEmpty()
    {
        var sut = CreateSut(_temp.Combine("missing"));

        var all = await sut.ReadAllAsync();

        all.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReplaceAsync_WhenCurrentMatchesOnDisk_UpdatesFileAndReturnsTrue()
    {
        var sut = CreateSut();
        var original = SampleManifest(ticks: null);
        var refreshed = SampleManifest(ticks: 987654321L);
        await sut.WriteAsync(original);

        var replaced = await sut.ReplaceAsync(original, refreshed);

        replaced.ShouldBeTrue();
        var stored = await sut.ReadAsync(original.GameId);
        stored.Manifest.ShouldNotBeNull();
        stored.Manifest.Files["Game.exe"].LastModifiedUtcTicks.ShouldBe(987654321L);
    }

    [Fact]
    public async Task ReplaceAsync_WhenManifestChangedConcurrently_DoesNotOverwriteAndReturnsFalse()
    {
        var sut = CreateSut();
        var v1 = SampleManifest(version: "1.0.0", ticks: null);
        var v2 = SampleManifest(version: "2.0.0", ticks: 111L);
        var staleRefresh = SampleManifest(version: "1.0.0", ticks: 999L);
        await sut.WriteAsync(v2);

        var replaced = await sut.ReplaceAsync(v1, staleRefresh);

        replaced.ShouldBeFalse();
        var stored = await sut.ReadAsync(v1.GameId);
        stored.Manifest.ShouldNotBeNull();
        stored.Manifest.Version.ShouldBe("2.0.0");
    }

    [Fact]
    public async Task RemoveAsync_DeletesExistingManifestAndEmptyBucketAndIsIdempotentWhenMissing()
    {
        var sut = CreateSut();
        var manifest = SampleManifest();
        await sut.WriteAsync(manifest);
        var bucketDir = sut.GetBucketDirectory();

        await sut.RemoveAsync(manifest.GameId);
        await sut.RemoveAsync(manifest.GameId);

        var lookup = await sut.ReadAsync(manifest.GameId);
        lookup.Status.ShouldBe(InstalledGameManifestLookupStatus.NotFound);
        Directory.Exists(bucketDir).ShouldBeFalse();
    }

    [Fact]
    public async Task WriteAsync_SortsFilesDeterministicallyInJson()
    {
        var sut = CreateSut();
        var manifest = new InstalledGameManifest(
            "demo-game",
            Guid.NewGuid(),
            "Demo Game",
            "1.0.0",
            null,
            new Dictionary<string, InstalledGameFileDigest>
            {
                ["z.bin"] = new(1, ValidHashA, 10),
                ["a.bin"] = new(1, ValidHashB, 10)
            });

        await sut.WriteAsync(manifest);
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(sut.GetBucketDirectory(), "demo-game.json")));
        var keys = doc.RootElement.GetProperty("files").EnumerateObject().Select(p => p.Name).ToList();

        keys.ShouldBe(["a.bin", "z.bin"]);
    }

    [Fact]
    public async Task WriteAndRemove_AcrossDifferentGamesRoots_IsolatesManifestsPerRoot()
    {
        var sut = CreateSut();
        var rootA = _temp.Combine("games-root-a");
        var rootB = _temp.Combine("games-root-b");

        _gamesRoot = rootA;
        await sut.WriteAsync(SampleManifest(version: "1.0.0", tipo: null));

        _gamesRoot = rootB;
        (await sut.ReadAsync("demo-game")).Status.ShouldBe(InstalledGameManifestLookupStatus.NotFound);
        (await sut.ReadAllAsync()).ShouldBeEmpty();

        await sut.WriteAsync(SampleManifest(version: "2.0.0", tipo: "Beta"));
        var inB = await sut.ReadAsync("demo-game");
        inB.Status.ShouldBe(InstalledGameManifestLookupStatus.Found);
        inB.Manifest.ShouldNotBeNull();
        inB.Manifest.Version.ShouldBe("2.0.0");

        await sut.RemoveAsync("demo-game");
        (await sut.ReadAsync("demo-game")).Status.ShouldBe(InstalledGameManifestLookupStatus.NotFound);

        _gamesRoot = rootA;
        var inA = await sut.ReadAsync("demo-game");
        inA.Status.ShouldBe(InstalledGameManifestLookupStatus.Found);
        inA.Manifest.ShouldNotBeNull();
        inA.Manifest.Version.ShouldBe("1.0.0");
        inA.Manifest.Tipo.ShouldBeNull();
    }

    [Fact]
    public async Task ReadAsync_WithDifferentCasingAndTrailingSeparatorOnSameRoot_ResolvesSameManifest()
    {
        var sut = CreateSut();
        var root = _temp.Combine("Games-Root");
        _gamesRoot = root;
        await sut.WriteAsync(SampleManifest(version: "1.0.0"));

        _gamesRoot = root.ToUpperInvariant() + Path.DirectorySeparatorChar;
        var lookup = await sut.ReadAsync("demo-game");

        lookup.Status.ShouldBe(InstalledGameManifestLookupStatus.Found);
        lookup.Manifest.ShouldNotBeNull();
        lookup.Manifest.Version.ShouldBe("1.0.0");
    }
}
