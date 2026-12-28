using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Views;

public partial class MainWindow : Window
{
    private const uint EnterSizeMoveMessage = 0x0231;
    private const uint ExitSizeMoveMessage = 0x0232;

    private readonly Size _size;
    private (PixelRect WorkingArea, PixelSize Size) _fitted;
    private bool _isDragged;
    private bool _placed;

    public MainWindow()
    {
        InitializeComponent();
        this.EnableSystemMenu();
        this.EnableArrowNavigation();
        this.EnableKeyboardToolTips();
        this.KeepFocusWhenScrolling();
        this.MoveFocusOutOfHiddenControls();
        _size = new Size(Width, Height);
        Screens.Changed += (_, _) => FitToScreen();
        PositionChanged += (_, _) =>
        {
            if (!_isDragged) Dispatcher.UIThread.Post(() => FitToScreen());
        };
        Win32Properties.AddWndProcHookCallback(this, FitAfterDragging);
    }

    public MainWindow(MainViewModel viewModel) : this()
    {
        DataContext = viewModel;
        RegisterShortcuts(viewModel);
        Logs.DebugLogManager("MainWindow initialized and shortcuts registered.");
    }

    public override void Show()
    {
        if (!_placed) this.MoveToScreenUnderCursor();
        _placed = true;

        base.Show();
        FitToScreen();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsVisibleProperty || change.Property == WindowStateProperty) this.ResetToolTips();
        if (change.Property == WindowStateProperty) Dispatcher.UIThread.Post(() => FitToScreen());
    }

    internal nint FitAfterDragging(nint window, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message is EnterSizeMoveMessage or ExitSizeMoveMessage) _isDragged = message == EnterSizeMoveMessage;
        if (message == ExitSizeMoveMessage) Dispatcher.UIThread.Post(() => FitToScreen(wasDragged: true));

        return 0;
    }

    private void FitToScreen(bool wasDragged = false)
    {
        if (_isDragged || !IsVisible || WindowState == WindowState.Minimized || (Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } screen) return;

        var size = this.ResizeWithin(screen, _size);
        if (size != _fitted.Size || (!wasDragged && screen.WorkingArea != _fitted.WorkingArea)) this.MoveInside(screen.WorkingArea, size);
        _fitted = (screen.WorkingArea, size);
    }

    private void RegisterShortcuts(MainViewModel vm)
    {
        KeyboardShortcuts.BindCommand(this, Key.D1, KeyModifiers.Alt, vm.NavigateToHomeCommand);
        KeyboardShortcuts.BindCommand(this, Key.D2, KeyModifiers.Alt, vm.NavigateToGamesCommand);
        KeyboardShortcuts.BindCommand(this, Key.D3, KeyModifiers.Alt, vm.NavigateToLibraryCommand);
        KeyboardShortcuts.BindCommand(this, Key.D4, KeyModifiers.Alt, vm.NavigateToSettingsCommand);

        KeyboardShortcuts.BindCommand(this, Key.F5, KeyModifiers.None, vm.RefreshDataCommand);
        KeyboardShortcuts.BindCommand(this, Key.G, KeyModifiers.Control, vm.OpenSavedGamesCommand);
        KeyboardShortcuts.Bind(this, Key.Escape, KeyModifiers.None, MinimizeToTray);

        KeyboardShortcuts.Bind(this, Key.M, KeyModifiers.Control, () => WindowState = WindowState.Minimized);
        KeyboardShortcuts.Bind(this, Key.Q, KeyModifiers.Control | KeyModifiers.Shift, () => (Application.Current as App)?.RequestShutdown());
    }

    private void MinimizeToTray() => Hide();

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.WindowClosing)
        {
            Logs.DebugLogManager("MainWindow closing — minimizing to tray.");
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 1 && e.Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void ContentHost_GettingFocus(object? sender, FocusChangingEventArgs e)
    {
        if (e.NavigationMethod == NavigationMethod.Pointer && e.NewFocusedElement == sender) e.TryCancel();
    }

    private void MinimizeButton_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => Hide();
}
