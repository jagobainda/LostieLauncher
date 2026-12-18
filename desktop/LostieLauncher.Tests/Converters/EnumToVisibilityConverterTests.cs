using LostieLauncher.Converters;
using LostieLauncher.Models;
using System.Globalization;

namespace LostieLauncher.Tests.Converters;

public sealed class EnumToVisibilityConverterTests
{
    private readonly EnumToVisibilityConverter _sut = new() { TargetValue = nameof(GameDownloadStatus.Downloading) };

    [Theory]
    [InlineData(GameDownloadStatus.Downloading, true)]
    [InlineData(GameDownloadStatus.Paused, false)]
    [InlineData("Downloading", true)]
    [InlineData("downloading", false)]
    [InlineData(null, false)]
    public void Convert_WhenValueIsGiven_ReturnsTrueOnlyWhenItsTextMatchesTheTarget(object? value, bool expected)
    {
        var result = _sut.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        result.ShouldBe(expected);
    }

    [Fact]
    public void Convert_WhenTargetValueIsNotSet_ReturnsFalse()
    {
        var sut = new EnumToVisibilityConverter();

        var result = sut.Convert(GameDownloadStatus.Available, typeof(bool), null, CultureInfo.InvariantCulture);

        result.ShouldBe(false);
    }

    [Fact]
    public void ConvertBack_Always_ThrowsNotSupportedException() =>
        Should.Throw<NotSupportedException>(() => _sut.ConvertBack(true, typeof(GameDownloadStatus), null, CultureInfo.InvariantCulture));
}
