using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace LostieLauncher.Views;

public partial class SplashWindow : Window
{
    private static readonly TimeSpan ExitDuration = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan FlapStep = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan EmberPeak = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan EmberRise = TimeSpan.FromMilliseconds(600);
    private const double EmberTravel = 16;
    private const int FlapSteps = 4;

    private readonly Action _onIntroFinished;

    public SplashWindow() : this(() => { })
    {
    }

    public SplashWindow(Action onIntroFinished)
    {
        InitializeComponent();
        _onIntroFinished = onIntroFinished;
        this.MoveToScreenUnderCursor();
        this.EnableSystemMenu();
        Loaded += async (_, _) => await PlayAsync();
    }

    private (Shape Ember, int DelayMilliseconds)[] Embers =>
        [(Ember1, 100), (Ember2, 200), (Ember3, 300), (Ember4, 250), (Ember5, 400), (Ember6, 350)];

    private async Task PlayAsync()
    {
        await Task.WhenAll(
        [
            Flap(ScaleTransform.ScaleXProperty, rest: 1, raised: 0.55).RunAsync(LeftWing),
            Flap(ScaleTransform.ScaleXProperty, rest: 1, raised: 0.55).RunAsync(RightWing),
            Flap(TranslateTransform.YProperty, rest: 0, raised: -2).RunAsync(Moth),
            .. Embers.SelectMany(item => PlayEmber(item.Ember, TimeSpan.FromMilliseconds(item.DelayMilliseconds)))
        ]);

        _onIntroFinished();
        await Dispatcher.Yield(DispatcherPriority.Background);

        if (ActualTransparencyLevel == WindowTransparencyLevel.Transparent) await LeaveAsync();
        Close();
    }

    private static Task[] PlayEmber(Shape ember, TimeSpan delay) =>
    [
        Between(TranslateTransform.YProperty, 0, -EmberTravel, EmberRise, new QuadraticEaseOut(), delay).RunAsync(ember),
        Spark(delay).RunAsync(ember)
    ];

    private Task LeaveAsync()
    {
        var iconBottom = SplashIcon.TranslatePoint(new Point(0, SplashIcon.Bounds.Height), this)?.Y ?? 0;
        return Task.WhenAll(
            Between(TranslateTransform.YProperty, 0, -iconBottom, ExitDuration, new BackEaseIn()).RunAsync(SplashIcon),
            Between(OpacityProperty, 1, 0, ExitDuration, new LinearEasing()).RunAsync(Root));
    }

    private static Animation Flap(AvaloniaProperty property, double rest, double raised) => new()
    {
        Duration = FlapStep,
        IterationCount = new IterationCount(FlapSteps),
        PlaybackDirection = PlaybackDirection.Alternate,
        Easing = new SineEaseInOut(),
        Children = { Frame(0, rest, property), Frame(1, raised, property) }
    };

    private static Animation Spark(TimeSpan delay) => new()
    {
        Delay = delay,
        Duration = EmberRise,
        Children =
        {
            Frame(0, 0, ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty),
            Frame(EmberPeak / EmberRise, 1, ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty),
            Frame(1, 0, ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty)
        }
    };

    private static Animation Between(AvaloniaProperty property, double from, double to, TimeSpan duration, Easing easing, TimeSpan delay = default) => new()
    {
        Delay = delay,
        Duration = duration,
        Easing = easing,
        FillMode = FillMode.Forward,
        Children = { Frame(0, from, property), Frame(1, to, property) }
    };

    private static KeyFrame Frame(double cue, double value, params ReadOnlySpan<AvaloniaProperty> properties)
    {
        var frame = new KeyFrame { Cue = new Cue(cue) };
        foreach (var property in properties) frame.Setters.Add(new Setter(property, value));
        return frame;
    }
}
