using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Styling;

namespace LostieLauncher.Controls;

public sealed class ComboBoxDropDown : AvaloniaObject
{
    private static readonly TimeSpan SlideDuration = TimeSpan.FromMilliseconds(150);

    public static readonly AttachedProperty<bool> IsEnabledProperty = AvaloniaProperty.RegisterAttached<ComboBoxDropDown, ComboBox, bool>("IsEnabled");

    static ComboBoxDropDown() => IsEnabledProperty.Changed.AddClassHandler<ComboBox>(OnIsEnabledChanged);

    private ComboBoxDropDown()
    {
    }

    public static bool GetIsEnabled(ComboBox comboBox) => comboBox.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(ComboBox comboBox, bool value) => comboBox.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(ComboBox comboBox, AvaloniaPropertyChangedEventArgs e)
    {
        comboBox.TemplateApplied -= OnTemplateApplied;
        comboBox.AttachedToVisualTree -= OnAttachedToVisualTree;
        if (e.NewValue is not true) return;

        comboBox.TemplateApplied += OnTemplateApplied;
        comboBox.AttachedToVisualTree += OnAttachedToVisualTree;
    }

    private static void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not ComboBox comboBox || TopLevel.GetTopLevel(comboBox)?.Screens?.Primary is not { } primary) return;

        comboBox.SetValue(ComboBox.MaxDropDownHeightProperty, primary.Bounds.Height / primary.Scaling / 3, BindingPriority.Style);
    }

    private static void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (e.NameScope.Find<Popup>("PART_Popup") is not { } popup || e.NameScope.Find<Border>("PopupBorder") is not { RenderTransform: TranslateTransform } border) return;

        popup.Opened += (_, _) => _ = SlideIn(border);
    }

    private static Task SlideIn(Border border)
    {
        var height = border.Bounds.Height + border.Margin.Top + border.Margin.Bottom;
        var slide = new Animation
        {
            Duration = SlideDuration,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(TranslateTransform.YProperty, -height) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(TranslateTransform.YProperty, 0d) } }
            }
        };
        return slide.RunAsync(border);
    }
}
