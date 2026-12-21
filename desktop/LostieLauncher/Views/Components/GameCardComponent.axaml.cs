using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Styles;
using System.Windows.Input;

namespace LostieLauncher.Views.Components;

public partial class GameCardComponent : UserControl
{
    private const string Ejecting = "ejecting";
    private const double TakeoverTravel = 16;
    private static readonly TimeSpan TakeoverEntrance = TimeSpan.FromMilliseconds(600);
    private static readonly TimeSpan TakeoverHold = TimeSpan.FromMilliseconds(1200);
    private static readonly TimeSpan PulseStep = TimeSpan.FromMilliseconds(800);
    private static readonly TimeSpan PulseLength = TimeSpan.FromSeconds(3);

    private readonly DispatcherTimer _takeoverHoldTimer = new() { Interval = TakeoverHold };
    private readonly Dictionary<(Animatable Target, AvaloniaProperty Property), CancellationTokenSource> _animations = [];
    private bool _isTakenOver;

    public GameCardComponent()
    {
        InitializeComponent();
        UpdateDownloadArgs();
        TakeoverGlyph.Styles.Add(EjectLoop);
        _takeoverHoldTimer.Tick += (_, _) =>
        {
            _takeoverHoldTimer.Stop();
            HideTakeover();
        };
    }

    private static Style EjectLoop => new(selector => selector.OfType<LauncherIcon>().Class(Ejecting))
    {
        Animations =
        {
            new Animation
            {
                Duration = GameCardTakeoverPolicy.EjectLoop,
                IterationCount = IterationCount.Infinite,
                Children =
                {
                    Frame(0, (TranslateTransform.YProperty, 0), (OpacityProperty, 1)),
                    Frame(1, (TranslateTransform.YProperty, -TakeoverTravel), (OpacityProperty, 0))
                }
            }
        }
    };

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DownloadStatusProperty) OnDownloadStatusChanged(change.GetOldValue<GameDownloadStatus>(), change.GetNewValue<GameDownloadStatus>());
        else if (change.Property == IsUninstallingProperty) OnIsUninstallingChanged(change.GetNewValue<bool>());
        else if (change.Property == IsDepartingProperty && change.GetNewValue<bool>()) _ = Animate(this, OpacityProperty, Fade(this, 0, GameCardTakeoverPolicy.EjectLoop));
        else if (change.Property == GameIdProperty || change.Property == LatestVersionProperty || change.Property == RutaRelativaProperty) UpdateDownloadArgs();
    }

    private void OnDownloadStatusChanged(GameDownloadStatus previous, GameDownloadStatus current)
    {
        if (current == GameDownloadStatus.Downloading) StartPulse();
        else if (previous == GameDownloadStatus.Downloading) StopPulse();

        if (!IsLoaded || GameCardTakeoverPolicy.ForStatusChange(previous, current) is not { } takeover) return;

        ShowTakeover(takeover);
        _takeoverHoldTimer.Stop();
        _takeoverHoldTimer.Start();
    }

    private void OnIsUninstallingChanged(bool isUninstalling)
    {
        if (isUninstalling) ShowTakeover(GameCardTakeover.Uninstalling);
        else HideTakeover();
    }

    private void StartPulse() => _ = Animate(PulseBorder, OpacityProperty, new Animation
    {
        Duration = PulseLength,
        Easing = new PulseEasing(),
        FillMode = FillMode.Forward,
        Children = { Frame(0, (OpacityProperty, 0.3)), Frame(1, (OpacityProperty, 1)) }
    });

    private void StopPulse()
    {
        Stop(PulseBorder, OpacityProperty);
        PulseBorder.Opacity = 0;
    }

    private void ShowTakeover(GameCardTakeover takeover)
    {
        _isTakenOver = true;
        var (kind, brush) = takeover switch
        {
            GameCardTakeover.InstallStarted => ("Download", "PrimaryFgBrush"),
            GameCardTakeover.InstallFinished => ("Check", "SuccessBrush"),
            _ => ("Eject", "SecondaryFgDimBrush")
        };
        TakeoverGlyph.Kind = kind;
        TakeoverGlyph.Bind(LauncherIcon.ForegroundProperty, TakeoverGlyph.GetResourceObservable(brush));
        TakeoverLabel.IsVisible = takeover == GameCardTakeover.Uninstalling;
        CardContent.IsEnabled = false;
        _ = Animate(CardContent, OpacityProperty, Fade(CardContent, 0));
        _ = Animate(TakeoverPanel, OpacityProperty, Fade(TakeoverPanel, 1));
        AnimateGlyph(takeover);
    }

    private void HideTakeover()
    {
        _isTakenOver = false;
        CardContent.IsEnabled = true;
        _ = Animate(CardContent, OpacityProperty, Fade(CardContent, 1));
        _ = ResetGlyphOnceHiddenAsync(Animate(TakeoverPanel, OpacityProperty, Fade(TakeoverPanel, 0)));
    }

    private async Task ResetGlyphOnceHiddenAsync(Task<bool> fadeOut)
    {
        if (await fadeOut && !_isTakenOver) ResetGlyph();
    }

    private void AnimateGlyph(GameCardTakeover takeover)
    {
        ResetGlyph();
        var spring = new LauncherElasticEaseOut { Oscillations = 1, Springiness = 5 };

        switch (takeover)
        {
            case GameCardTakeover.InstallStarted:
                _ = Animate(TakeoverGlyph, TranslateTransform.YProperty, Tween(TakeoverEntrance, spring, (TranslateTransform.YProperty, -TakeoverTravel, 0)));
                _ = Animate(TakeoverGlyph, OpacityProperty, Tween(GameCardTakeoverPolicy.TakeoverFade, new LinearEasing(), (OpacityProperty, 0, 1)));
                break;
            case GameCardTakeover.InstallFinished:
                _ = Animate(TakeoverGlyph, ScaleTransform.ScaleXProperty, Tween(TakeoverEntrance, spring, (ScaleTransform.ScaleXProperty, 0, 1), (ScaleTransform.ScaleYProperty, 0, 1)));
                break;
            case GameCardTakeover.Uninstalling:
                TakeoverGlyph.Classes.Add(Ejecting);
                break;
        }
    }

    private void ResetGlyph()
    {
        TakeoverGlyph.Classes.Remove(Ejecting);
        Stop(TakeoverGlyph, TranslateTransform.YProperty);
        Stop(TakeoverGlyph, ScaleTransform.ScaleXProperty);
        Stop(TakeoverGlyph, OpacityProperty);
    }

    private async Task<bool> Animate(Animatable target, AvaloniaProperty property, Animation animation)
    {
        Stop(target, property);
        var run = new CancellationTokenSource();
        _animations[(target, property)] = run;
        await animation.RunAsync(target, run.Token);
        return !run.IsCancellationRequested;
    }

    private void Stop(Animatable target, AvaloniaProperty property)
    {
        if (_animations.Remove((target, property), out var run)) run.Cancel();
    }

    private static Animation Fade(Visual target, double to, TimeSpan delay = default) => new()
    {
        Delay = delay,
        Duration = GameCardTakeoverPolicy.TakeoverFade,
        FillMode = FillMode.Forward,
        Children = { Frame(0, (OpacityProperty, target.Opacity)), Frame(1, (OpacityProperty, to)) }
    };

    private static Animation Tween(TimeSpan duration, Easing easing, params ReadOnlySpan<(AvaloniaProperty Property, double From, double To)> values)
    {
        var from = new KeyFrame { Cue = new Cue(0) };
        var to = new KeyFrame { Cue = new Cue(1) };
        foreach (var value in values)
        {
            from.Setters.Add(new Setter(value.Property, value.From));
            to.Setters.Add(new Setter(value.Property, value.To));
        }
        return new Animation { Duration = duration, Easing = easing, Children = { from, to } };
    }

    private static KeyFrame Frame(double cue, params ReadOnlySpan<(AvaloniaProperty Property, double Value)> values)
    {
        var frame = new KeyFrame { Cue = new Cue(cue) };
        foreach (var value in values) frame.Setters.Add(new Setter(value.Property, value.Value));
        return frame;
    }

    private void UpdateDownloadArgs() => DownloadArgs = new GameDownloadArgs(GameId, LatestVersion, RutaRelativa);

    public static readonly DirectProperty<GameCardComponent, GameDownloadArgs?> DownloadArgsProperty =
        AvaloniaProperty.RegisterDirect<GameCardComponent, GameDownloadArgs?>(nameof(DownloadArgs), card => card.DownloadArgs);

    public GameDownloadArgs? DownloadArgs
    {
        get;
        private set => SetAndRaise(DownloadArgsProperty, ref field, value);
    }

    public static readonly StyledProperty<string?> GameLogoProperty =
        AvaloniaProperty.Register<GameCardComponent, string?>(nameof(GameLogo));

    public string? GameLogo
    {
        get => GetValue(GameLogoProperty);
        set => SetValue(GameLogoProperty, value);
    }

    public static readonly StyledProperty<string> GameTitleProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(GameTitle), string.Empty);

    public string GameTitle
    {
        get => GetValue(GameTitleProperty);
        set => SetValue(GameTitleProperty, value);
    }

    public static readonly StyledProperty<GameCardMode> CardModeProperty =
        AvaloniaProperty.Register<GameCardComponent, GameCardMode>(nameof(CardMode), GameCardMode.Library);

    public GameCardMode CardMode
    {
        get => GetValue(CardModeProperty);
        set => SetValue(CardModeProperty, value);
    }

    public static readonly StyledProperty<string> GameIdProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(GameId), string.Empty);

    public string GameId
    {
        get => GetValue(GameIdProperty);
        set => SetValue(GameIdProperty, value);
    }

    public static readonly StyledProperty<string> GameSizeProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(GameSize), string.Empty);

    public string GameSize
    {
        get => GetValue(GameSizeProperty);
        set => SetValue(GameSizeProperty, value);
    }

    public static readonly StyledProperty<string> LatestVersionProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(LatestVersion), string.Empty);

    public string LatestVersion
    {
        get => GetValue(LatestVersionProperty);
        set => SetValue(LatestVersionProperty, value);
    }

    public static readonly StyledProperty<string> RutaRelativaProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(RutaRelativa), string.Empty);

    public string RutaRelativa
    {
        get => GetValue(RutaRelativaProperty);
        set => SetValue(RutaRelativaProperty, value);
    }

    public static readonly StyledProperty<GameDownloadStatus> DownloadStatusProperty =
        AvaloniaProperty.Register<GameCardComponent, GameDownloadStatus>(nameof(DownloadStatus), GameDownloadStatus.Available);

    public GameDownloadStatus DownloadStatus
    {
        get => GetValue(DownloadStatusProperty);
        set => SetValue(DownloadStatusProperty, value);
    }

    public static readonly StyledProperty<double> DownloadProgressProperty =
        AvaloniaProperty.Register<GameCardComponent, double>(nameof(DownloadProgress));

    public double DownloadProgress
    {
        get => GetValue(DownloadProgressProperty);
        set => SetValue(DownloadProgressProperty, value);
    }

    public static readonly StyledProperty<string> DownloadSpeedTextProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(DownloadSpeedText), string.Empty);

    public string DownloadSpeedText
    {
        get => GetValue(DownloadSpeedTextProperty);
        set => SetValue(DownloadSpeedTextProperty, value);
    }

    public static readonly StyledProperty<string> DownloadRemainingTextProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(DownloadRemainingText), string.Empty);

    public string DownloadRemainingText
    {
        get => GetValue(DownloadRemainingTextProperty);
        set => SetValue(DownloadRemainingTextProperty, value);
    }

    public static readonly StyledProperty<ICommand?> DownloadCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(DownloadCommand));

    public ICommand? DownloadCommand
    {
        get => GetValue(DownloadCommandProperty);
        set => SetValue(DownloadCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> PauseDownloadCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(PauseDownloadCommand));

    public ICommand? PauseDownloadCommand
    {
        get => GetValue(PauseDownloadCommandProperty);
        set => SetValue(PauseDownloadCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> CancelDownloadCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(CancelDownloadCommand));

    public ICommand? CancelDownloadCommand
    {
        get => GetValue(CancelDownloadCommandProperty);
        set => SetValue(CancelDownloadCommandProperty, value);
    }

    public static readonly StyledProperty<string> InstalledVersionProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(InstalledVersion), string.Empty);

    public string InstalledVersion
    {
        get => GetValue(InstalledVersionProperty);
        set => SetValue(InstalledVersionProperty, value);
    }

    public static readonly StyledProperty<string> UpdateVersionProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(UpdateVersion), string.Empty);

    public string UpdateVersion
    {
        get => GetValue(UpdateVersionProperty);
        set => SetValue(UpdateVersionProperty, value);
    }

    public static readonly StyledProperty<bool> HasUpdateProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(HasUpdate));

    public bool HasUpdate
    {
        get => GetValue(HasUpdateProperty);
        set => SetValue(HasUpdateProperty, value);
    }

    public static readonly StyledProperty<bool> IsUpdatingProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(IsUpdating));

    public bool IsUpdating
    {
        get => GetValue(IsUpdatingProperty);
        set => SetValue(IsUpdatingProperty, value);
    }

    public static readonly StyledProperty<bool> IsLaunchingProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(IsLaunching));

    public bool IsLaunching
    {
        get => GetValue(IsLaunchingProperty);
        set => SetValue(IsLaunchingProperty, value);
    }

    public static readonly StyledProperty<bool> IsUninstallingProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(IsUninstalling));

    public bool IsUninstalling
    {
        get => GetValue(IsUninstallingProperty);
        set => SetValue(IsUninstallingProperty, value);
    }

    public static readonly StyledProperty<bool> IsDepartingProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(IsDeparting));

    public bool IsDeparting
    {
        get => GetValue(IsDepartingProperty);
        set => SetValue(IsDepartingProperty, value);
    }

    public static readonly StyledProperty<ICommand?> PlayCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(PlayCommand));

    public ICommand? PlayCommand
    {
        get => GetValue(PlayCommandProperty);
        set => SetValue(PlayCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> UpdateCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(UpdateCommand));

    public ICommand? UpdateCommand
    {
        get => GetValue(UpdateCommandProperty);
        set => SetValue(UpdateCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> LibraryUpdateCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(LibraryUpdateCommand));

    public ICommand? LibraryUpdateCommand
    {
        get => GetValue(LibraryUpdateCommandProperty);
        set => SetValue(LibraryUpdateCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> OpenFolderCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(OpenFolderCommand));

    public ICommand? OpenFolderCommand
    {
        get => GetValue(OpenFolderCommandProperty);
        set => SetValue(OpenFolderCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> OpenHelpFolderCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(OpenHelpFolderCommand));

    public ICommand? OpenHelpFolderCommand
    {
        get => GetValue(OpenHelpFolderCommandProperty);
        set => SetValue(OpenHelpFolderCommandProperty, value);
    }

    public static readonly StyledProperty<bool> HasHelpFolderProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(HasHelpFolder));

    public bool HasHelpFolder
    {
        get => GetValue(HasHelpFolderProperty);
        set => SetValue(HasHelpFolderProperty, value);
    }

    public static readonly StyledProperty<ICommand?> UninstallCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(UninstallCommand));

    public ICommand? UninstallCommand
    {
        get => GetValue(UninstallCommandProperty);
        set => SetValue(UninstallCommandProperty, value);
    }

    public static readonly StyledProperty<string> PlaytimeTextProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(PlaytimeText), string.Empty);

    public string PlaytimeText
    {
        get => GetValue(PlaytimeTextProperty);
        set => SetValue(PlaytimeTextProperty, value);
    }

    public static readonly StyledProperty<string> TipoProperty =
        AvaloniaProperty.Register<GameCardComponent, string>(nameof(Tipo), string.Empty);

    public string Tipo
    {
        get => GetValue(TipoProperty);
        set => SetValue(TipoProperty, value);
    }

    public static readonly StyledProperty<bool> IsSpecialVersionProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(IsSpecialVersion));

    public bool IsSpecialVersion
    {
        get => GetValue(IsSpecialVersionProperty);
        set => SetValue(IsSpecialVersionProperty, value);
    }

    public static readonly StyledProperty<bool> CanSwitchSpecialVersionProperty =
        AvaloniaProperty.Register<GameCardComponent, bool>(nameof(CanSwitchSpecialVersion), true);

    public bool CanSwitchSpecialVersion
    {
        get => GetValue(CanSwitchSpecialVersionProperty);
        set => SetValue(CanSwitchSpecialVersionProperty, value);
    }

    public static readonly StyledProperty<ICommand?> SwitchToSpecialVersionCommandProperty =
        AvaloniaProperty.Register<GameCardComponent, ICommand?>(nameof(SwitchToSpecialVersionCommand));

    public ICommand? SwitchToSpecialVersionCommand
    {
        get => GetValue(SwitchToSpecialVersionCommandProperty);
        set => SetValue(SwitchToSpecialVersionCommandProperty, value);
    }

    private sealed class PulseEasing : Easing
    {
        private static readonly SineEaseInOut Sine = new();

        public override double Ease(double progress)
        {
            var elapsed = PulseLength * progress;
            var reversed = (int)(elapsed / PulseStep) % 2 == 1;
            var step = elapsed.Ticks % PulseStep.Ticks / (double)PulseStep.Ticks;
            return Sine.Ease(reversed ? 1 - step : step);
        }
    }
}
