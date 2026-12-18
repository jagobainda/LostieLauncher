using Avalonia.Media;
using LostieLauncher.Converters;
using LostieLauncher.Models;
using System.Globalization;

namespace LostieLauncher.Tests.Converters;

public sealed class NotificationTypeToBrushConverterTests
{
    private readonly NotificationTypeToBrushConverter _sut = new();

    [Theory]
    [InlineData(NotificationType.Info, "#FF4CAF50")]
    [InlineData(NotificationType.Warning, "#FFFFC107")]
    [InlineData(NotificationType.Exclamation, "#FFF44336")]
    [InlineData((NotificationType)99, "#FF4CAF50")]
    [InlineData("Warning", "#FF4CAF50")]
    [InlineData(null, "#FF4CAF50")]
    public void Convert_WhenValueIsGiven_ReturnsTheBrushOfItsType(object? value, string expectedColor)
    {
        var result = _sut.Convert(value, typeof(IBrush), null, CultureInfo.InvariantCulture);

        result.ShouldBeAssignableTo<ISolidColorBrush>().Color.ShouldBe(Color.Parse(expectedColor));
    }

    [Fact]
    public void ConvertBack_Always_ThrowsNotSupportedException() =>
        Should.Throw<NotSupportedException>(() => _sut.ConvertBack(Brushes.Red, typeof(NotificationType), null, CultureInfo.InvariantCulture));
}
