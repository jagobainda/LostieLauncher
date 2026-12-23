using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LostieLauncher.Content;

namespace LostieLauncher.Views.Components;

public partial class SpecialKeyField : UserControl
{
    private const char MaskCharacter = '●';

    private string _showKey = string.Empty;
    private string _hideKey = string.Empty;

    private bool IsRevealed => KeyBox.PasswordChar == default;

    public SpecialKeyField()
    {
        InitializeComponent();
        KeyBox.PasswordChar = MaskCharacter;
    }

    internal void SetText(IStrings strings, string label)
    {
        KeyLabel.Text = label;
        KeyError.Text = strings.DownloadKeyInvalidMessage;
        _showKey = strings.ShowKey;
        _hideKey = strings.HideKey;
        UpdateToggle();
    }

    internal bool TryGetKey(bool optional, out string? key)
    {
        if (SpecialVersionKey.TryNormalize(KeyBox.Text ?? string.Empty, optional, out key)) return true;

        KeyError.IsVisible = true;
        KeyError.BringIntoView();
        AnnounceError();
        return false;
    }

    internal void Clear() => KeyBox.Clear();

    private void AnnounceError()
    {
        KeyError.Focus();
        KeyBox.Focus();
        ControlAutomationPeer.CreatePeerForElement(KeyError).RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, null, KeyError.Text);
    }

    private void KeyBox_TextChanging(object? sender, TextChangingEventArgs e) => KeyError.IsVisible = false;

    private void ToggleVisibilityButton_Click(object? sender, RoutedEventArgs e)
    {
        KeyBox.PasswordChar = IsRevealed ? MaskCharacter : default;
        KeyBox.SelectionStart = KeyBox.SelectionEnd = 0;
        UpdateToggle();
    }

    private void UpdateToggle()
    {
        var label = IsRevealed ? _hideKey : _showKey;
        ToolTip.SetTip(ToggleVisibilityButton, label);
        AutomationProperties.SetName(ToggleVisibilityButton, label);
        VisibilityIcon.Kind = IsRevealed ? "EyeOff" : "Eye";
    }
}
