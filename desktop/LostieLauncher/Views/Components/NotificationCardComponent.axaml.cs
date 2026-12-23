using Avalonia;
using Avalonia.Controls;
using LostieLauncher.Models;

namespace LostieLauncher.Views.Components;

public partial class NotificationCardComponent : UserControl
{
    public NotificationCardComponent() => InitializeComponent();

    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<NotificationCardComponent, string>(nameof(Title), string.Empty);

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly StyledProperty<string> MessageProperty =
        AvaloniaProperty.Register<NotificationCardComponent, string>(nameof(Message), string.Empty);

    public string Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public static readonly StyledProperty<NotificationType> NotificationTypeProperty =
        AvaloniaProperty.Register<NotificationCardComponent, NotificationType>(nameof(NotificationType));

    public NotificationType NotificationType
    {
        get => GetValue(NotificationTypeProperty);
        set => SetValue(NotificationTypeProperty, value);
    }

    public static readonly StyledProperty<DateTime> DateProperty =
        AvaloniaProperty.Register<NotificationCardComponent, DateTime>(nameof(Date));

    public DateTime Date
    {
        get => GetValue(DateProperty);
        set => SetValue(DateProperty, value);
    }
}
