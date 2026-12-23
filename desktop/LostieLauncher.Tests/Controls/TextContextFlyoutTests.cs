using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using System.Globalization;
using System.Runtime.InteropServices;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class TextContextFlyoutTests(AvaloniaApplicationFixture fixture)
{
    private const uint UnicodeTextFormat = 13;

    [Fact]
    public Task Items_UseTheTextsOfWindows() => WithTextBox("test alpha", 0, 0, (_, _, flyout) =>
    {
        var texts = Items(flyout).Select(item => $"{item.Header}").ToArray();

        texts.ShouldAllBe(text => text.Contains('_') && !text.Contains('&'));
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es") texts.ShouldBe(["Cor_tar", "_Copiar", "_Pegar"]);
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en") texts.ShouldBe(["Cu_t", "_Copy", "_Paste"]);
    });

    [Theory]
    [InlineData("", 0, 0, false, '\0', false, false)]
    [InlineData("test alpha", 3, 3, false, '\0', false, false)]
    [InlineData("test alpha", 2, 7, false, '\0', true, true)]
    [InlineData("test alpha", 7, 2, false, '\0', true, true)]
    [InlineData("test alpha", 2, 7, true, '\0', false, true)]
    [InlineData("test alpha", 2, 7, false, '●', false, false)]
    public Task Items_WhenTheMenuOpens_AreEnabledOnlyIfTheirActionIsPossible(string text, int start, int end, bool isReadOnly, char passwordChar, bool canCut, bool canCopy) => WithTextBox(text, start, end, (window, textBox, flyout) =>
    {
        (textBox.IsReadOnly, textBox.PasswordChar) = (isReadOnly, passwordChar);

        OpenWithTheKeyboard(window);

        flyout.IsOpen.ShouldBeTrue();
        Items(flyout).Select(item => item.IsEnabled).ShouldBe([canCut, canCopy, !isReadOnly && IsClipboardFormatAvailable(UnicodeTextFormat)]);
    });

    [Theory]
    [InlineData(false, 2, 7, 4, true, 2, 7)]
    [InlineData(false, 2, 7, 9, true, 9, 9)]
    [InlineData(false, 0, 0, 4, true, 4, 4)]
    [InlineData(true, 2, 7, 4, true, 2, 7)]
    [InlineData(true, 2, 7, 9, false, 2, 7)]
    [InlineData(true, 0, 0, 4, false, 0, 0)]
    public Task RightClick_InAndOutOfTheSelection_OpensTheMenuAndPlacesTheCaret(bool isReadOnly, int start, int end, int clicked, bool expectedOpen, int expectedStart, int expectedEnd) => WithTextBox("test alpha", start, end, (window, textBox, flyout) =>
    {
        textBox.IsReadOnly = isReadOnly;
        window.FocusManager!.Focus(null);

        Click(window, textBox, clicked, MouseButton.Right);
        var isOpen = flyout.IsOpen;
        flyout.Hide();

        (isOpen, textBox.SelectionStart, textBox.SelectionEnd, textBox.IsFocused).ShouldBe((expectedOpen, expectedStart, expectedEnd, true));
    });

    [Fact]
    public Task Keyboard_OnAReadOnlyFieldWithoutSelection_DoesNotOpenTheMenu() => WithTextBox("test alpha", 3, 3, (window, textBox, flyout) =>
    {
        textBox.IsReadOnly = true;

        OpenWithTheKeyboard(window);

        flyout.IsOpen.ShouldBeFalse();
    });

    [Fact]
    public Task Keyboard_OpensTheMenuUnderTheStartOfTheSelection() => WithTextBox("test alpha", 7, 2, (window, textBox, flyout) =>
    {
        var presenter = Presenter(textBox);
        var expected = presenter.TranslatePoint(presenter.TextLayout.HitTestTextPosition(2).BottomLeft, textBox)!.Value;

        OpenWithTheKeyboard(window);
        var withTheKeyboard = new Point(flyout.HorizontalOffset, flyout.VerticalOffset);
        flyout.Hide();
        Click(window, textBox, 4, MouseButton.Right);

        withTheKeyboard.ShouldBe(expected);
        (flyout.HorizontalOffset, flyout.VerticalOffset).ShouldBe((0, 0));
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Escape_WhenNothingIsHighlighted_OnlyClosesTheMenu(bool isEnabled) => WithTextBox("test alpha", 2, 7, (window, textBox, flyout) =>
    {
        var reachedTheWindow = false;
        window.KeyDown += (_, e) => reachedTheWindow |= e.Key == Key.Escape && !e.Handled;
        OpenWithTheKeyboard(window);
        var highlighted = Items(flyout).Count(item => item.IsSelected);
        foreach (var item in Items(flyout)) item.IsEnabled = isEnabled;

        Press(window, Key.Escape, "\u001b");

        (highlighted, flyout.IsOpen, reachedTheWindow, textBox.IsFocused, textBox.Text).ShouldBe((0, false, false, true, "test alpha"));
    });

    [Theory]
    [InlineData(Key.Down, false, 1)]
    [InlineData(Key.Down, true, 0)]
    [InlineData(Key.Up, true, 2)]
    public Task Arrow_WhenNothingIsHighlighted_StartsAtAnEndOfTheEnabledItems(Key key, bool canCut, int expected) => WithTextBox("test alpha", 2, 7, (window, _, flyout) =>
    {
        OpenWithTheKeyboard(window);
        Press(window, Key.Down);
        Press(window, Key.Down);
        Press(window, Key.Escape);
        OpenWithTheKeyboard(window);
        (Items(flyout)[0].IsEnabled, Items(flyout)[1].IsEnabled, Items(flyout)[2].IsEnabled) = (canCut, true, true);

        Press(window, key);

        Items(flyout).FindIndex(item => item.IsSelected).ShouldBe(expected);
    });

    [Theory]
    [InlineData(false, "teha")]
    [InlineData(true, "test alpha")]
    public Task AccessKey_RunsItsItemOnlyIfItIsEnabled(bool isReadOnly, string expected) => WithTextBox("test alpha", 2, 8, (window, textBox, flyout) =>
    {
        textBox.IsReadOnly = isReadOnly;
        OpenWithTheKeyboard(window);
        var header = $"{Items(flyout)[0].Header}";

        Press(window, Key.None, header[header.IndexOf('_') + 1].ToString());

        (textBox.Text, flyout.IsOpen).ShouldBe((expected, isReadOnly));
    });

    [Fact]
    public Task Alt_ClosesTheMenuAndIsHandled() => WithTextBox("test alpha", 2, 7, (window, textBox, flyout) =>
    {
        var isHandled = false;
        OpenWithTheKeyboard(window);
        Items(flyout)[0].Parent.ShouldBeOfType<MenuFlyoutPresenter>().AddHandler(InputElement.KeyDownEvent, (_, e) => isHandled = e.Handled, handledEventsToo: true);

        Press(window, Key.LeftAlt);

        (flyout.IsOpen, textBox.IsFocused, isHandled).ShouldBe((false, true, true));
    });

    [Fact]
    public Task Click_WithTheMenuOpen_ClosesItAndReachesTheField() => WithTextBox("test alpha", 2, 7, (window, textBox, flyout) =>
    {
        OpenWithTheKeyboard(window);

        Click(window, textBox, 9, MouseButton.Left);

        (flyout.IsOpen, textBox.SelectionStart, textBox.SelectionEnd).ShouldBe((false, 9, 9));
    });

    [Fact]
    public Task Selection_IsVisibleWhileTheMenuIsOpen() => WithTextBox("test alpha", 2, 7, (window, textBox, flyout) =>
    {
        OpenWithTheKeyboard(window);
        var whileOpen = Presenter(textBox).ShowSelectionHighlight;
        flyout.Hide();
        window.FocusManager!.Focus(null);

        (whileOpen, Presenter(textBox).ShowSelectionHighlight).ShouldBe((true, false));
    });

    [Theory]
    [InlineData(2, 7)]
    [InlineData(10, 10)]
    public Task Escape_WithTheMenuOpen_LeavesTheFieldAsItWas(int start, int end) => WithTextBox("test alpha", start, end, (window, _, _) =>
    {
        var before = Render(window);
        OpenWithTheKeyboard(window);

        Press(window, Key.Escape);

        Render(window).ShouldBe(before);
    });

    [Theory]
    [InlineData(2, 7)]
    [InlineData(10, 10)]
    public Task Click_OnAnotherControlWithTheMenuOpen_LeavesTheFieldAsWhenItLosesTheFocus(int start, int end) => WithTextBox("test alpha", start, end, (window, textBox, flyout) =>
    {
        var other = new Border { Focusable = true, Background = Brushes.Transparent, Height = 50 };
        window.Content = null;
        window.Content = new StackPanel { Children = { textBox, other } };
        other.Focus();
        var (withoutFocus, blinkInterval) = (Render(window), textBox.CaretBlinkInterval);
        textBox.Focus();
        OpenWithTheKeyboard(window);

        window.MouseDown(other.TranslatePoint(new Point(5, 5), window)!.Value, MouseButton.Left);

        (flyout.IsOpen, other.IsFocused, textBox.CaretBlinkInterval).ShouldBe((false, true, blinkInterval));
        Render(window).ShouldBe(withoutFocus);
    });

    [Fact]
    public Task Caret_StopsBlinkingOnlyWhileTheMenuIsOpen() => WithTextBox("test alpha", 2, 2, (window, textBox, flyout) =>
    {
        var before = Presenter(textBox).CaretBlinkInterval;
        OpenWithTheKeyboard(window);
        var whileOpen = Presenter(textBox).CaretBlinkInterval;
        Press(window, Key.Escape);

        (before > TimeSpan.Zero, whileOpen, Presenter(textBox).CaretBlinkInterval).ShouldBe((true, TimeSpan.Zero, before));
    });

    private static List<MenuItem> Items(TextContextFlyout flyout) => [.. flyout.Items.OfType<MenuItem>()];

    private static TextPresenter Presenter(TextBox textBox) => textBox.GetVisualDescendants().OfType<TextPresenter>().Single();

    private static byte[] Render(Window window)
    {
        using var frame = window.CaptureRenderedFrame().ShouldNotBeNull();
        using var image = new MemoryStream();
        frame.Save(image, PngBitmapEncoderOptions.Default);
        return image.ToArray();
    }

    private static void OpenWithTheKeyboard(Window window)
    {
        window.KeyPress(Key.Apps, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(Key.Apps, RawInputModifiers.None, PhysicalKey.None, null);
    }

    private static void Click(Window window, TextBox textBox, int character, MouseButton button)
    {
        var presenter = Presenter(textBox);
        var point = presenter.TranslatePoint(presenter.TextLayout.HitTestTextPosition(character).TopLeft + new Point(1, 5), window)!.Value;
        window.MouseDown(point, button);
        window.MouseUp(point, button);
    }

    private static void Press(Window window, Key key, string? symbol = null) => window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, symbol);

    private Task WithTextBox(string text, int start, int end, Action<Window, LauncherTextBox, TextContextFlyout> act) => fixture.Dispatch(() =>
    {
        var textBox = new LauncherTextBox { Text = text, Theme = (ControlTheme)Application.Current!.FindResource("DialogTextInputStyle")! };
        var window = ThemedWindow.Create(textBox, AppTheme.Volcarona);
        window.Show();
        textBox.Focus();
        (textBox.SelectionStart, textBox.SelectionEnd) = (start, end);

        act(window, textBox, textBox.ContextFlyout.ShouldBeOfType<TextContextFlyout>());

        window.Close();
    });

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool IsClipboardFormatAvailable(uint format);
}
