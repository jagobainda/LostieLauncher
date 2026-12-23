using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using LostieLauncher.Models;
using System.Globalization;

namespace LostieLauncher.Converters;

public class NotificationTypeToBrushConverter : IValueConverter
{
    private static readonly ImmutableSolidColorBrush InfoBrush = new(Color.FromRgb(0x4C, 0xAF, 0x50));
    private static readonly ImmutableSolidColorBrush WarningBrush = new(Color.FromRgb(0xFF, 0xC1, 0x07));
    private static readonly ImmutableSolidColorBrush ExclamationBrush = new(Color.FromRgb(0xF4, 0x43, 0x36));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is NotificationType type ? type switch
    {
        NotificationType.Warning => WarningBrush,
        NotificationType.Exclamation => ExclamationBrush,
        _ => InfoBrush
    } : InfoBrush;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
