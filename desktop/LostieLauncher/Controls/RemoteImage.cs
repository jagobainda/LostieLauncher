using Avalonia;
using Avalonia.Controls;
using LostieLauncher.Core;
using LostieLauncher.Services;

namespace LostieLauncher.Controls;

public sealed class RemoteImage : Image
{
    internal const string LoaderResourceKey = "RemoteImageLoader";

    public static readonly StyledProperty<string?> LogoProperty = AvaloniaProperty.Register<RemoteImage, string?>(nameof(Logo));

    public static readonly DirectProperty<RemoteImage, Uri?> UriProperty = AvaloniaProperty.RegisterDirect<RemoteImage, Uri?>(nameof(Uri), image => image.Uri);

    public string? Logo
    {
        get => GetValue(LogoProperty);
        set => SetValue(LogoProperty, value);
    }

    public Uri? Uri
    {
        get;
        private set => SetAndRaise(UriProperty, ref field, value);
    }

    protected override Type StyleKeyOverride => typeof(Image);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LogoProperty) Uri = CdnLogoUrl.Resolve(Endpoints.CdnBaseUri, Logo);
        else if (change.Property == UriProperty) _ = LoadAsync(Uri);
    }

    private async Task LoadAsync(Uri? uri)
    {
        Source = null;
        if (uri is null || Application.Current?.FindResource(LoaderResourceKey) is not IRemoteImageLoader loader) return;

        var image = await loader.LoadAsync(uri);
        if (Uri == uri) Source = image;
    }
}
