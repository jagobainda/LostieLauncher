using LostieLauncher.Converters;
using System.Globalization;

namespace LostieLauncher.Tests.Converters;

public sealed class BoolToVisibilityConverterTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(null, false)]
    [InlineData("True", false)]
    [InlineData(1, false)]
    public void Convert_WhenNotInverted_ReturnsTrueOnlyForTrue(object? value, bool expected)
    {
        var sut = new BoolToVisibilityConverter();

        var result = sut.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(null, true)]
    [InlineData("True", true)]
    [InlineData(1, true)]
    public void Convert_WhenInverted_ReturnsFalseOnlyForTrue(object? value, bool expected)
    {
        var sut = new BoolToVisibilityConverter { Invert = true };

        var result = sut.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        result.ShouldBe(expected);
    }

    [Fact]
    public void ConvertBack_Always_ThrowsNotSupportedException()
    {
        var sut = new BoolToVisibilityConverter();

        Should.Throw<NotSupportedException>(() => sut.ConvertBack(true, typeof(bool), null, CultureInfo.InvariantCulture));
    }
}
