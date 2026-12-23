using LostieLauncher.Converters;
using LostieLauncher.Models;
using System.Globalization;

namespace LostieLauncher.Tests.Converters;

public sealed class EnumDescriptionConverterTests
{
    private readonly EnumDescriptionConverter _sut = new();

    [Theory]
    [InlineData(AppLanguage.Esp, "Español")]
    [InlineData(AppLanguage.Eus, "Euskera")]
    [InlineData(AppLanguage.Fra, "Français")]
    [InlineData(AppTheme.Volcarona, "Volcarona")]
    [InlineData((AppLanguage)99, "99")]
    [InlineData(42, "42")]
    [InlineData("text", "text")]
    [InlineData(null, "")]
    public void Convert_WhenValueIsGiven_ReturnsTheDescriptionOrTheText(object? value, string expected)
    {
        var result = _sut.Convert(value, typeof(string), null, CultureInfo.InvariantCulture);

        result.ShouldBe(expected);
    }

    [Fact]
    public void ConvertBack_Always_ThrowsNotSupportedException() =>
        Should.Throw<NotSupportedException>(() => _sut.ConvertBack("Español", typeof(AppLanguage), null, CultureInfo.InvariantCulture));
}
