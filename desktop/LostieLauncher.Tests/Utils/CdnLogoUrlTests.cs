using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public sealed class CdnLogoUrlTests
{
    private static readonly Uri CdnBase = new("https://ericlostie-launcher.jagoba.dev");

    [Theory]
    [InlineData("/public/imgs/4.png", "https://ericlostie-launcher.jagoba.dev/public/imgs/4.png")]
    [InlineData("/logos/x.png", "https://ericlostie-launcher.jagoba.dev/logos/x.png")]
    [InlineData("/logos/my logo.png", "https://ericlostie-launcher.jagoba.dev/logos/my%20logo.png")]
    [InlineData("/logos//x.png", "https://ericlostie-launcher.jagoba.dev/logos/x.png")]
    public void Resolve_WhenLogoIsValidRootedPath_ReturnsCanonicalCdnHttpsUrl(string logo, string expected)
    {
        var absoluteUri = CdnLogoUrl.Resolve(CdnBase, logo)?.AbsoluteUri;

        absoluteUri.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/")]
    [InlineData("///")]
    [InlineData("logos/x.png")]
    [InlineData("@evil.example/x.png")]
    [InlineData(".evil.example/x.png")]
    [InlineData(":8443/x.png")]
    [InlineData("//evil.example/x.png")]
    [InlineData("https://evil.example/x.png")]
    [InlineData("http://ericlostie-launcher.jagoba.dev/x.png")]
    [InlineData("/\\evil.example/x.png")]
    [InlineData("/../secret.png")]
    [InlineData("/logos/../x.png")]
    [InlineData("/logos/./x.png")]
    [InlineData("/logos/x.png?extra=1")]
    [InlineData("/logos/x.png#frag")]
    [InlineData("/logos/x\n.png")]
    public void Resolve_WhenLogoIsHostileOrInvalid_ReturnsNull(string? logo) =>
        CdnLogoUrl.Resolve(CdnBase, logo).ShouldBeNull();

    [Fact]
    public void Resolve_WhenBaseUriIsNotHttps_ReturnsNull() =>
        CdnLogoUrl.Resolve(new Uri("http://ericlostie-launcher.jagoba.dev"), "/logos/x.png").ShouldBeNull();

    [Theory]
    [InlineData("https://ericlostie-launcher.jagoba.dev/public/imgs/4.png")]
    [InlineData("https://ERICLOSTIE-LAUNCHER.JAGOBA.DEV/public/imgs/4.png")]
    public void TryCreateAllowedUri_WhenUrlMatchesCdnOrigin_ReturnsTrue(string url)
    {
        var allowed = CdnLogoUrl.TryCreateAllowedUri(url, CdnBase, out var uri);

        allowed.ShouldBeTrue();
        uri.ShouldNotBeNull();
        uri.Scheme.ShouldBe(Uri.UriSchemeHttps);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/public/imgs/4.png")]
    [InlineData("http://ericlostie-launcher.jagoba.dev/public/imgs/4.png")]
    [InlineData("https://evil.example/public/imgs/4.png")]
    [InlineData("https://sub.ericlostie-launcher.jagoba.dev/public/imgs/4.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev.evil.example/public/imgs/4.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev@evil.example/public/imgs/4.png")]
    [InlineData("https://user:pass@ericlostie-launcher.jagoba.dev/public/imgs/4.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev:8443/public/imgs/4.png")]
    public void TryCreateAllowedUri_WhenUrlDoesNotMatchCdnOrigin_ReturnsFalse(string? url)
    {
        var allowed = CdnLogoUrl.TryCreateAllowedUri(url, CdnBase, out var uri);

        allowed.ShouldBeFalse();
        uri.ShouldBeNull();
    }
}
