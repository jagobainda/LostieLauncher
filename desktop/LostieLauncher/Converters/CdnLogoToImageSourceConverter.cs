using LostieLauncher.Core;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace LostieLauncher.Converters;

public sealed class CdnLogoToImageSourceConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string logo || CdnLogoUrl.Resolve(Endpoints.CdnBaseUri, logo) is not { } uri) return null;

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
