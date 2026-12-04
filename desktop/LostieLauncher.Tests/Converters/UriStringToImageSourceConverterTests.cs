using LostieLauncher.Converters;
using System.Globalization;
using System.Windows.Media;

namespace LostieLauncher.Tests.Converters;

public sealed class UriStringToImageSourceConverterTests
{
    private readonly UriStringToImageSourceConverter _sut = new();

    [Theory]
    [InlineData("https://evil.example/x.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev@evil.example/x.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev.evil.example/x.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev:8443/x.png")]
    [InlineData("https://user:pass@ericlostie-launcher.jagoba.dev/x.png")]
    [InlineData("http://ericlostie-launcher.jagoba.dev/x.png")]
    [InlineData("not-a-url")]
    [InlineData("")]
    [InlineData("   ")]
    public void Convert_WhenUrlIsNotAllowedCdnHttps_ReturnsNull(string url)
    {
        var result = _sut.Convert(url, typeof(ImageSource), null!, CultureInfo.InvariantCulture);

        result.ShouldBeNull();
    }

    [Fact]
    public void Convert_WhenValueIsNotString_ReturnsNull()
    {
        var result = _sut.Convert(123, typeof(ImageSource), null!, CultureInfo.InvariantCulture);

        result.ShouldBeNull();
    }
}
