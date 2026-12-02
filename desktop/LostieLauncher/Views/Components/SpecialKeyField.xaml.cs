using LostieLauncher.Content;
using MahApps.Metro.IconPacks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace LostieLauncher.Views.Components;

public partial class SpecialKeyField : UserControl
{
    private string _showKey = string.Empty;
    private string _hideKey = string.Empty;

    private bool IsRevealed => VisibleKeyBox.Visibility == Visibility.Visible;

    public SpecialKeyField() => InitializeComponent();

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
        var input = IsRevealed ? VisibleKeyBox.Text : MaskedKeyBox.Password;
        if (SpecialVersionKey.TryNormalize(input, optional, out key)) return true;

        if (IsRevealed) VisibleKeyBox.Focus();
        else MaskedKeyBox.Focus();

        KeyError.Visibility = Visibility.Visible;
        KeyError.BringIntoView();
        UIElementAutomationPeer.CreatePeerForElement(KeyError)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        return false;
    }

    internal void Clear()
    {
        MaskedKeyBox.Clear();
        VisibleKeyBox.Clear();
    }

    private void KeyBox_Changed(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Visibility: Visibility.Visible } && KeyError is not null)
            KeyError.Visibility = Visibility.Collapsed;
    }

    private void ToggleVisibilityButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsRevealed)
        {
            MaskedKeyBox.Password = VisibleKeyBox.Text;
            VisibleKeyBox.Visibility = Visibility.Collapsed;
            MaskedKeyBox.Visibility = Visibility.Visible;
            VisibleKeyBox.Clear();
        }
        else
        {
            VisibleKeyBox.Text = MaskedKeyBox.Password;
            MaskedKeyBox.Visibility = Visibility.Collapsed;
            VisibleKeyBox.Visibility = Visibility.Visible;
            MaskedKeyBox.Clear();
        }

        UpdateToggle();
    }

    private void UpdateToggle()
    {
        var label = IsRevealed ? _hideKey : _showKey;
        ToggleVisibilityButton.ToolTip = label;
        AutomationProperties.SetName(ToggleVisibilityButton, label);
        VisibilityIcon.Kind = IsRevealed ? PackIconMaterialKind.EyeOff : PackIconMaterialKind.Eye;
    }
}
