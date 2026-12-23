using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace LostieLauncher.Controls;

public sealed class TextContextFlyout : MenuFlyout
{
    private const nint EditMenuResource = 1;
    private const uint CutCommand = 0x0300;
    private const uint CopyCommand = 0x0301;
    private const uint PasteCommand = 0x0302;
    private const uint UnicodeTextFormat = 13;

    private readonly MenuItem _cut = new() { InputGesture = TextBox.CutGesture };
    private readonly MenuItem _copy = new() { InputGesture = TextBox.CopyGesture };
    private readonly MenuItem _paste = new() { InputGesture = TextBox.PasteGesture };

    public TextContextFlyout()
    {
        Placement = PlacementMode.AnchorAndGravity;
        PlacementAnchor = PopupAnchor.TopLeft;
        PlacementGravity = PopupGravity.BottomRight;
        OverlayDismissEventPassThrough = true;

        var editMenu = LoadMenuW(NativeLibrary.Load("user32.dll"), EditMenuResource);
        Add(_cut, ReadText(editMenu, CutCommand), textBox => textBox.Cut());
        Add(_copy, ReadText(editMenu, CopyCommand), textBox => textBox.Copy());
        Add(_paste, ReadText(editMenu, PasteCommand), textBox => textBox.Paste());
        DestroyMenu(editMenu);
    }

    protected override Control CreatePresenter()
    {
        var presenter = base.CreatePresenter();
        presenter.Focusable = true;
        presenter.KeyDown += HandleKey;
        return presenter;
    }

    protected override void OnOpening(CancelEventArgs args)
    {
        if (Target is TextBox textBox)
        {
            _cut.IsEnabled = textBox.CanCut;
            _copy.IsEnabled = textBox.CanCopy;
            _paste.IsEnabled = textBox.CanPaste && IsClipboardFormatAvailable(UnicodeTextFormat);
            args.Cancel = textBox is { IsReadOnly: true, CanCopy: false };
        }

        ((MenuFlyoutPresenter)Popup.Child!).SelectedIndex = -1;

        base.OnOpening(args);
    }

    protected override void OnClosed()
    {
        (Target as LauncherTextBox)?.OnContextMenuClosed();

        base.OnClosed();
    }

    private void Add(MenuItem item, string text, Action<TextBox> action)
    {
        item.Header = text.Replace('&', '_');
        item.Click += (_, _) => action((TextBox)Target!);
        Items.Add(item);
    }

    private void HandleKey(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            Hide();
            e.Handled = true;
            return;
        }

        var enabled = Items.OfType<MenuItem>().Where(item => item.IsEnabled).ToList();

        if (e.Key is Key.Up or Key.Down && !enabled.Any(item => item.IsSelected))
        {
            (e.Key == Key.Down ? enabled.FirstOrDefault() : enabled.LastOrDefault())?.Focus();
            e.Handled = true;
            return;
        }

        if (enabled.FirstOrDefault(item => HasAccessKey(item, e.KeySymbol)) is not { } chosen) return;

        chosen.RaiseEvent(new(MenuItem.ClickEvent));
        Hide();
        e.Handled = true;
    }

    private static bool HasAccessKey(MenuItem item, string? key) =>
        !string.IsNullOrEmpty(key) && $"{item.Header}".Contains($"_{key}", StringComparison.OrdinalIgnoreCase);

    private static string ReadText(nint menu, uint command)
    {
        var text = new char[64];
        return new string(text, 0, GetMenuStringW(menu, command, text, text.Length, 0));
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint LoadMenuW(nint module, nint name);

    [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int GetMenuStringW(nint menu, uint item, [Out] char[] text, int size, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool DestroyMenu(nint menu);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool IsClipboardFormatAvailable(uint format);
}
