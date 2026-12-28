using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;

namespace LostieLauncher.Views.Components;

public partial class NewsCardComponent : UserControl
{
    public NewsCardComponent() => InitializeComponent();

    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<NewsCardComponent, string>(nameof(Title), string.Empty);

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly StyledProperty<string> DescriptionProperty =
        AvaloniaProperty.Register<NewsCardComponent, string>(nameof(Description), string.Empty);

    public string Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DescriptionProperty) RenderDescription();
        else if (change.Property == TagProperty) TagBadge.IsVisible = !string.IsNullOrWhiteSpace(Tag);
    }

    private void RenderDescription()
    {
        DescriptionText.Reset(Description);

        foreach (var segment in LinkTextParser.Parse(Description))
        {
            var run = new Run(LineBreakHints.Add(segment.Text));
            if (segment.IsLink) DescriptionText.AddLink(segment, [run]);
            else DescriptionText.AddText([run]);
        }
    }

    public static new readonly StyledProperty<string> TagProperty =
        AvaloniaProperty.Register<NewsCardComponent, string>(nameof(Tag), string.Empty);

    public new string Tag
    {
        get => GetValue(TagProperty);
        set => SetValue(TagProperty, value);
    }

    public static readonly StyledProperty<DateTime> DateProperty =
        AvaloniaProperty.Register<NewsCardComponent, DateTime>(nameof(Date));

    public DateTime Date
    {
        get => GetValue(DateProperty);
        set => SetValue(DateProperty, value);
    }
}
