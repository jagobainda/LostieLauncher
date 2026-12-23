using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Threading;
using LostieLauncher.Content;
using LostieLauncher.Views.Components;

namespace LostieLauncher.Tests.Views.Components;

[Collection(AvaloniaCollection.Name)]
public class SpecialKeyFieldTests(AvaloniaApplicationFixture fixture)
{
    private const string ValidKey = "ABCD-1234-EFGH-5678-IJKL";

    private static readonly IStrings Strings = new Esp();

    [Fact]
    public Task ToggleVisibility_KeepsTheKeyAndChangesTheButton() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        field.KeyBox.Text = ValidKey;
        var hidden = DescribeToggle(field);

        Click(field.ToggleVisibilityButton);
        var revealed = DescribeToggle(field);
        Click(field.ToggleVisibilityButton);

        hidden.ShouldBe((true, Strings.ShowKey, Strings.ShowKey, "Eye"));
        revealed.ShouldBe((false, Strings.HideKey, Strings.HideKey, "EyeOff"));
        DescribeToggle(field).ShouldBe(hidden);
        field.KeyBox.Text.ShouldBe(ValidKey);
        window.Close();
    });

    [Fact]
    public Task ToggleVisibility_WithASelection_MovesTheCaretToTheStart() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        field.KeyBox.Text = ValidKey;
        field.KeyBox.SelectAll();

        Click(field.ToggleVisibilityButton);

        (field.KeyBox.CaretIndex, field.KeyBox.SelectionStart, field.KeyBox.SelectionEnd).ShouldBe((0, 0, 0));
        window.Close();
    });

    [Fact]
    public Task HiddenKey_CannotBeCopiedCutUndoneOrReadByAssistiveTechnology() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        field.KeyBox.Focus();
        window.KeyTextInput(ValidKey);
        field.KeyBox.SelectAll();
        var peer = ControlAutomationPeer.CreatePeerForElement(field.KeyBox);

        (field.KeyBox.CanCopy, field.KeyBox.CanCut, field.KeyBox.CanUndo).ShouldBe((false, false, false));
        peer.IsPassword().ShouldBeTrue();
        peer.GetProvider<IValueProvider>().ShouldNotBeNull().Value.ShouldNotBeNull().ShouldNotContain("ABCD");
        Click(field.ToggleVisibilityButton);
        field.KeyBox.SelectAll();
        field.KeyBox.CanCopy.ShouldBeTrue();
        window.Close();
    });

    [Theory]
    [InlineData(Key.Delete, 24, $"{ValidKey} ignored")]
    [InlineData(Key.Back, 8, $"ignored {ValidKey}")]
    public Task HiddenKey_AfterAControlDeletion_ReturnsTheRemainingKeyWithoutUndo(Key key, int caret, string text) => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        field.KeyBox.Focus();
        window.KeyTextInput(text);
        field.KeyBox.CaretIndex = caret;

        window.KeyPress(key, RawInputModifiers.Control, PhysicalKey.None, null);
        window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.None, null);

        field.TryGetKey(optional: false, out var result).ShouldBeTrue();
        result.ShouldBe(ValidKey);
        (field.KeyBox.CanUndo, field.KeyBox.CanCopy, DescribeToggle(field).Item1).ShouldBe((false, false, true));
        window.Close();
    });

    [Fact]
    public Task KeyBox_DeclaresAPasswordWithoutInputMethod() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();

        TextInputOptions.GetContentType(field.KeyBox).ShouldBe(TextInputContentType.Password);
        InputMethod.GetIsInputMethodEnabled(field.KeyBox).ShouldBeFalse();
        ControlAutomationPeer.CreatePeerForElement(field.KeyBox).GetName().ShouldBe("Label");
        window.Close();
    });

    [Fact]
    public Task TryGetKey_WithAValidKey_ReturnsItWithoutError() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        field.KeyBox.Text = $" {ValidKey} ";

        field.TryGetKey(optional: false, out var key).ShouldBeTrue();

        key.ShouldBe(ValidKey);
        field.KeyError.IsVisible.ShouldBeFalse();
        window.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task TryGetKey_WithoutKey_DependsOnWhetherItIsOptional(bool optional) => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();

        var accepted = field.TryGetKey(optional, out var key);

        accepted.ShouldBe(optional);
        key.ShouldBeNull();
        field.KeyError.IsVisible.ShouldBe(!optional);
        window.Close();
    });

    [Fact]
    public Task TryGetKey_EveryTimeItFails_AnnouncesTheErrorAndReturnsTheFocusToTheKey() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        var announcements = new List<object?>();
        var errorWasFocused = 0;
        field.KeyError.GotFocus += (_, _) => errorWasFocused++;
        ControlAutomationPeer.CreatePeerForElement(field.KeyError).PropertyChanged += (_, e) =>
        {
            if (e.Property == AutomationElementIdentifiers.NameProperty) announcements.Add(e.NewValue);
        };
        field.KeyBox.Text = "bad";

        field.TryGetKey(optional: true, out _).ShouldBeFalse();
        field.TryGetKey(optional: true, out _).ShouldBeFalse();

        announcements.ShouldBe([Strings.DownloadKeyInvalidMessage, Strings.DownloadKeyInvalidMessage]);
        errorWasFocused.ShouldBe(2);
        AutomationProperties.GetLiveSetting(field.KeyError).ShouldBe(AutomationLiveSetting.Polite);
        field.KeyBox.IsFocused.ShouldBeTrue();
        window.Close();
    });

    [Fact]
    public Task Error_WhenTheKeyChanges_IsHidden_ButNotWhenItIsRevealed() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        field.KeyBox.Text = "bad";
        field.TryGetKey(optional: true, out _);

        Click(field.ToggleVisibilityButton);
        var visibleAfterToggling = field.KeyError.IsVisible;
        field.KeyBox.Focus();
        window.KeyTextInput("x");

        visibleAfterToggling.ShouldBeTrue();
        field.KeyError.IsVisible.ShouldBeFalse();
        window.Close();
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task KeyBox_WhenTheFocusLeavesAndReturnsWithTab_KeepsTheKeyAndTheCaret(bool revealed) => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        if (revealed) Click(field.ToggleVisibilityButton);
        field.KeyBox.Focus();
        window.KeyTextInput("abcd");
        Press(window, Key.Left);

        Press(window, Key.Tab);
        var leftTheKey = !field.KeyBox.IsFocused;
        Press(window, Key.Tab, RawInputModifiers.Shift);
        window.KeyTextInput("X");

        leftTheKey.ShouldBeTrue();
        field.KeyBox.Text.ShouldBe("abcXd");
        (field.KeyBox.PasswordChar == default).ShouldBe(revealed);
        window.Close();
    });

    [Fact]
    public Task Clear_RemovesTheKey() => fixture.Dispatch(() =>
    {
        var (window, field) = ShowField();
        field.KeyBox.Text = ValidKey;

        field.Clear();

        field.KeyBox.Text.ShouldBeNullOrEmpty();
        field.KeyBox.CanUndo.ShouldBeFalse();
        window.Close();
    });

    private static (Window Window, SpecialKeyField Field) ShowField()
    {
        var field = new SpecialKeyField();
        field.SetText(Strings, "Label");
        var window = new Window { Width = 400, Height = 200, Content = field };
        window.Show();
        return (window, field);
    }

    private static (bool IsMasked, object? ToolTip, string? Name, string? Icon) DescribeToggle(SpecialKeyField field) => (
        field.KeyBox.PasswordChar != default,
        ToolTip.GetTip(field.ToggleVisibilityButton),
        AutomationProperties.GetName(field.ToggleVisibilityButton),
        field.VisibilityIcon.Kind);

    private static void Click(Button button)
    {
        button.Focus();
        Press((Window)TopLevel.GetTopLevel(button)!, Key.Space);
        ((Window)TopLevel.GetTopLevel(button)!).KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None) => window.KeyPress(key, modifiers, PhysicalKey.None, null);
}
