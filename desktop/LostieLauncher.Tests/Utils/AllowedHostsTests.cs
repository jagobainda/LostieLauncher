using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public sealed class AllowedHostsTests
{
    private readonly AllowedHosts _sut = new(["ericlostie-launcher.jagoba.dev", "  cdn.jagoba.dev  ", "", "   "]);

    [Theory]
    [InlineData("ericlostie-launcher.jagoba.dev")]
    [InlineData("ERICLOSTIE-LAUNCHER.JAGOBA.DEV")]
    [InlineData("cdn.jagoba.dev")]
    [InlineData("CDN.JAGOBA.DEV")]
    public void Allows_WhenHostMatchesCaseInsensitively_ReturnsTrue(string host) =>
        _sut.Allows(host).ShouldBeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" cdn.jagoba.dev ")]
    [InlineData("sub.cdn.jagoba.dev")]
    [InlineData("cdn.jagoba.dev.evil.example")]
    [InlineData("notcdn.jagoba.dev")]
    [InlineData("evil.example")]
    public void Allows_WhenHostDoesNotMatch_ReturnsFalse(string? host) =>
        _sut.Allows(host).ShouldBeFalse();

    [Fact]
    public void Constructor_WhenHostsIsNull_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new AllowedHosts(null!));
}
