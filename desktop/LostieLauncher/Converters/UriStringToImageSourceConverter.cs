using LostieLauncher.Core;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace LostieLauncher.Converters;

public class UriStringToImageSourceConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string url || !CdnLogoUrl.TryCreateAllowedUri(url, Endpoints.CdnBaseUri, out var uri)) return null;

        try
        {
            return new BitmapImage(uri);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
