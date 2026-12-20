using Avalonia;
using Avalonia.Controls;

namespace LostieLauncher.Views.Components;

public partial class ContentStatusBanner : UserControl
{
    public ContentStatusBanner() => InitializeComponent();

    public static readonly StyledProperty<bool> IsOfflineModeProperty =
        AvaloniaProperty.Register<ContentStatusBanner, bool>(nameof(IsOfflineMode));

    public bool IsOfflineMode
    {
        get => GetValue(IsOfflineModeProperty);
        set => SetValue(IsOfflineModeProperty, value);
    }

    public static readonly StyledProperty<bool> IsOutOfDateWarningVisibleProperty =
        AvaloniaProperty.Register<ContentStatusBanner, bool>(nameof(IsOutOfDateWarningVisible));

    public bool IsOutOfDateWarningVisible
    {
        get => GetValue(IsOutOfDateWarningVisibleProperty);
        set => SetValue(IsOutOfDateWarningVisibleProperty, value);
    }
}
