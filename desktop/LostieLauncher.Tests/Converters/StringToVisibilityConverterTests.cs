using LostieLauncher.Converters;
using System.Globalization;

namespace LostieLauncher.Tests.Converters;

public sealed class StringToVisibilityConverterTests
{
    private readonly StringToVisibilityConverter _sut = new();

    [Theory]
    [InlineData("text", true)]
    [InlineData(" ", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData(5, false)]
    public void Convert_WhenValueIsGiven_ReturnsTrueOnlyForNonEmptyStrings(object? value, bool expected)
    {
        var result = _sut.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        result.ShouldBe(expected);
    }

    [Fact]
    public void ConvertBack_Always_ThrowsNotSupportedException() =>
        Should.Throw<NotSupportedException>(() => _sut.ConvertBack(true, typeof(string), null, CultureInfo.InvariantCulture));
}
