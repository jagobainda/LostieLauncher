using System.Windows;

namespace LostieLauncher.Views.Components;

public partial class ContentStatusBanner : UserControl
{
    public ContentStatusBanner() => InitializeComponent();

    public static readonly DependencyProperty IsOfflineModeProperty =
        DependencyProperty.Register(nameof(IsOfflineMode), typeof(bool), typeof(ContentStatusBanner), new PropertyMetadata(false));

    public bool IsOfflineMode
    {
        get => (bool)GetValue(IsOfflineModeProperty);
        set => SetValue(IsOfflineModeProperty, value);
    }

    public static readonly DependencyProperty IsOutOfDateWarningVisibleProperty =
        DependencyProperty.Register(nameof(IsOutOfDateWarningVisible), typeof(bool), typeof(ContentStatusBanner), new PropertyMetadata(false));

    public bool IsOutOfDateWarningVisible
    {
        get => (bool)GetValue(IsOutOfDateWarningVisibleProperty);
        set => SetValue(IsOutOfDateWarningVisibleProperty, value);
    }
}
