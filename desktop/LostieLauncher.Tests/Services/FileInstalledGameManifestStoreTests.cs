using LostieLauncher.Models;
using LostieLauncher.Services;
using System.Text.Json;

namespace LostieLauncher.Tests.Services;

public sealed class FileInstalledGameManifestStoreTests : IDisposable
{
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
        string? tipo = null) => new(
            GameInfo.CreateGameId(name),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            name,
            version,
            tipo);

    [Fact]
    public async Task WriteAsyncAndReadAllAsync_RoundTripsManifestAndLeavesNoTempFile()
    {
        var sut = CreateSut();
        var manifest = SampleManifest(tipo: "Beta");

        await sut.WriteAsync(manifest);
        var all = await sut.ReadAllAsync();

        all.ShouldBe([manifest]);
        Directory.GetFiles(sut.GetBucketDirectory(), "*.tmp").ShouldBeEmpty();
    }

    [Fact]
    public async Task WriteAsync_StoresOnlyGameMetadata()
    {
        var sut = CreateSut();

        await sut.WriteAsync(SampleManifest(tipo: "Beta"));

        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(sut.GetBucketDirectory(), "demo-game.json")));
        doc.RootElement.EnumerateObject().Select(p => p.Name).ShouldBe(["gameId", "id", "name", "version", "tipo"]);
    }

    [Theory]
    [InlineData("""{"Game.exe":{"size":1024,"sha256":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","lastModifiedUtcTicks":123456789}}""")]
    [InlineData("""{"../evil.exe":{"size":-1,"sha256":"bad-hash"}}""")]
    [InlineData("\"not an object\"")]
    [InlineData("[1, null]")]
    [InlineData("null")]
    public async Task ReadAllAsync_WhenManifestHasFilesField_IgnoresItAndReturnsMetadata(string files)
    {
        var sut = CreateSut();
        var payload = $$"""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"Demo Game","version":"1.0.0","tipo":"Beta","files":{{files}}}""";
        await WriteRawManifestAsync(sut, payload);

        var all = await sut.ReadAllAsync();

        all.ShouldBe([SampleManifest(tipo: "Beta")]);
        (await File.ReadAllTextAsync(Path.Combine(sut.GetBucketDirectory(), "demo-game.json"))).ShouldBe(payload);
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
    [InlineData("""{"gameId":"other-game","id":"11111111-1111-1111-1111-111111111111","name":"Other Game","version":"1.0.0"}""")]
    [InlineData("""{"gameId":"demo-game","id":"not-a-guid","name":"Demo Game","version":"1.0.0"}""")]
    [InlineData("""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"","version":"1.0.0"}""")]
    [InlineData("""{"gameId":"demo-game","id":"11111111-1111-1111-1111-111111111111","name":"Different Name","version":"1.0.0"}""")]
    public async Task ReadAllAsync_WhenManifestIsCorruptedOrInvalid_SkipsIt(string payload)
    {
        var sut = CreateSut();
        await WriteRawManifestAsync(sut, payload);

        var all = await sut.ReadAllAsync();

        all.ShouldBeEmpty();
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
    public async Task RemoveAsync_DeletesExistingManifestAndEmptyBucketAndIsIdempotentWhenMissing()
    {
        var sut = CreateSut();
        var manifest = SampleManifest();
        await sut.WriteAsync(manifest);
        var bucketDir = sut.GetBucketDirectory();

        await sut.RemoveAsync(manifest.GameId);
        await sut.RemoveAsync(manifest.GameId);

        Directory.Exists(bucketDir).ShouldBeFalse();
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
        (await sut.ReadAllAsync()).ShouldBeEmpty();

        await sut.WriteAsync(SampleManifest(version: "2.0.0", tipo: "Beta"));
        (await sut.ReadAllAsync()).ShouldBe([SampleManifest(version: "2.0.0", tipo: "Beta")]);

        await sut.RemoveAsync("demo-game");
        (await sut.ReadAllAsync()).ShouldBeEmpty();

        _gamesRoot = rootA;
        (await sut.ReadAllAsync()).ShouldBe([SampleManifest(version: "1.0.0")]);
    }

    [Fact]
    public async Task ReadAllAsync_WithDifferentCasingAndTrailingSeparatorOnSameRoot_ResolvesSameManifest()
    {
        var sut = CreateSut();
        var root = _temp.Combine("Games-Root");
        _gamesRoot = root;
        await sut.WriteAsync(SampleManifest(version: "1.0.0"));

        _gamesRoot = root.ToUpperInvariant() + Path.DirectorySeparatorChar;
        var all = await sut.ReadAllAsync();

        all.ShouldBe([SampleManifest(version: "1.0.0")]);
    }

    private static async Task WriteRawManifestAsync(FileInstalledGameManifestStore store, string payload)
    {
        Directory.CreateDirectory(store.GetBucketDirectory());
        await File.WriteAllTextAsync(Path.Combine(store.GetBucketDirectory(), "demo-game.json"), payload);
    }
}
