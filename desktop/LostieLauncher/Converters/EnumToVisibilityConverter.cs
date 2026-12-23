using Avalonia.Data.Converters;
using System.Globalization;

namespace LostieLauncher.Converters;

public class EnumToVisibilityConverter : IValueConverter
{
    public string TargetValue { get; set; } = string.Empty;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return false;

        return value.ToString() == TargetValue;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
