using Avalonia;
using Avalonia.Controls;
using LostieLauncher.Services;

namespace LostieLauncher.Controls;

public sealed class RemoteImage : Image
{
    internal const string LoaderResourceKey = "RemoteImageLoader";

    public static readonly StyledProperty<Uri?> UriProperty = AvaloniaProperty.Register<RemoteImage, Uri?>(nameof(Uri));

    public Uri? Uri
    {
        get => GetValue(UriProperty);
        set => SetValue(UriProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(Image);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == UriProperty) _ = LoadAsync(change.GetNewValue<Uri?>());
    }

    private async Task LoadAsync(Uri? uri)
    {
        Source = null;
        if (uri is null || Application.Current?.FindResource(LoaderResourceKey) is not IRemoteImageLoader loader) return;

        var image = await loader.LoadAsync(uri);
        if (Uri == uri) Source = image;
    }
}
