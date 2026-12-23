using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace LostieLauncher.Controls;

public sealed class LauncherIcon : Decorator
{
    public static readonly StyledProperty<IconPack> PackProperty = AvaloniaProperty.Register<LauncherIcon, IconPack>(nameof(Pack));

    public static readonly StyledProperty<string?> KindProperty = AvaloniaProperty.Register<LauncherIcon, string?>(nameof(Kind));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<LauncherIcon>();

    private readonly ShapePath _glyph = new() { Stretch = Stretch.Uniform, UseLayoutRounding = false };
    private IDisposable? _glyphData;

    static LauncherIcon()
    {
        WidthProperty.OverrideDefaultValue<LauncherIcon>(16);
        HeightProperty.OverrideDefaultValue<LauncherIcon>(16);
        HorizontalAlignmentProperty.OverrideDefaultValue<LauncherIcon>(HorizontalAlignment.Left);
        VerticalAlignmentProperty.OverrideDefaultValue<LauncherIcon>(VerticalAlignment.Top);
    }

    public LauncherIcon()
    {
        _glyph.Bind(Shape.FillProperty, this.GetObservable(ForegroundProperty));
        Child = new Viewbox { Stretch = Stretch.Uniform, UseLayoutRounding = false, Child = _glyph };
    }

    public IconPack Pack
    {
        get => GetValue(PackProperty);
        set => SetValue(PackProperty, value);
    }

    public string? Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PackProperty || change.Property == KindProperty) UpdateGlyph();
    }

    private void UpdateGlyph()
    {
        _glyphData?.Dispose();
        _glyphData = Kind is { } kind ? _glyph.Bind(ShapePath.DataProperty, this.GetResourceObservable($"Icon.{Pack}.{kind}")) : null;
    }
}
