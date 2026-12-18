using Avalonia.Controls;
using Avalonia.Input;
using System.Windows.Input;

namespace LostieLauncher.Utils;

public static class KeyboardShortcuts
{
    public static void Bind(InputElement target, Key key, KeyModifiers modifiers, Action action) => target.KeyDown += (_, e) =>
    {
        if (e.Key != key || e.KeyModifiers != modifiers) return;

        action();
        e.Handled = true;
    };

    public static void BindCommand(InputElement target, Key key, KeyModifiers modifiers, ICommand command) => Bind(target, key, modifiers, () =>
    {
        if (command.CanExecute(null)) command.Execute(null);
    });

    public static void RegisterDialog(
        Window window,
        Action? onConfirm = null,
        Action? onCancel = null,
        Action? onYes = null,
        Action? onNo = null)
    {
        if (onConfirm != null) Bind(window, Key.Enter, KeyModifiers.None, onConfirm);
        if (onCancel != null) Bind(window, Key.Escape, KeyModifiers.None, onCancel);
        if (onYes != null) Bind(window, Key.Y, KeyModifiers.None, onYes);
        if (onNo != null) Bind(window, Key.N, KeyModifiers.None, onNo);
    }
}
