using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using LostieLauncher.Content;
using LostieLauncher.Controls;
using LostieLauncher.Core;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Utils;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Tests.Views.Dialogs;

[Collection(AvaloniaCollection.Name)]
public class KeyDialogTests(AvaloniaApplicationFixture fixture)
{
    private const string ValidKey = "ABCD-1234-EFGH-5678-IJKL";

    private static readonly IStrings Strings = new Esp();
    private static readonly GameDownloadArgs Download = new("id", "v1", "/game.zip");

    [Fact]
    public Task SpecialVersion_WithAValidKeyAndEnter_ReturnsTheKeyAndClearsTheField() => fixture.Dispatch(() =>
    {
        TextBox? keyBox = null;

        var key = ShowSpecialVersion(dialog =>
        {
            keyBox = dialog.KeyField.KeyBox;
            keyBox.Text = ValidKey;
            Press(dialog, Key.Enter);
        });

        key.ShouldBe(ValidKey);
        keyBox.ShouldNotBeNull().Text.ShouldBeNullOrEmpty();
    });

    [Theory]
    [InlineData("")]
    [InlineData("bad")]
    public Task SpecialVersion_WithAnInvalidKey_StaysOpenWithTheErrorUntilCancelled(string input) => fixture.Dispatch(() =>
    {
        var afterConfirming = (IsVisible: false, HasError: false);
        TextBox? keyBox = null;

        var key = ShowSpecialVersion(dialog =>
        {
            keyBox = dialog.KeyField.KeyBox;
            keyBox.Text = input;
            Press(dialog, Key.Enter);
            afterConfirming = (dialog.IsVisible, dialog.KeyField.KeyError.IsVisible);
            Press(dialog, Key.Escape);
        });

        afterConfirming.ShouldBe((true, true));
        key.ShouldBeNull();
        keyBox.ShouldNotBeNull().Text.ShouldBeNullOrEmpty();
    });

    [Fact]
    public Task SpecialVersion_WhenTheErrorIsClicked_TabReturnsToTheKey() => fixture.Dispatch(() =>
    {
        var keyIsFocused = (AfterClicking: true, AfterTab: false);

        ShowSpecialVersion(dialog =>
        {
            var keyBox = dialog.KeyField.KeyBox;
            Press(dialog, Key.Enter);
            Dispatcher.UIThread.RunJobs();
            var position = dialog.KeyField.KeyError.TranslatePoint(new Point(5, 5), dialog).ShouldNotBeNull();
            dialog.MouseDown(position, MouseButton.Left);
            dialog.MouseUp(position, MouseButton.Left);
            keyIsFocused.AfterClicking = keyBox.IsFocused;
            Press(dialog, Key.Tab);
            keyIsFocused.AfterTab = keyBox.IsFocused;
            dialog.Close();
        });

        keyIsFocused.ShouldBe((false, true));
    });

    [Fact]
    public Task SpecialVersion_WithAValidKeyAndClosedByTheSystem_ReturnsNothingAndClearsTheField() => fixture.Dispatch(() =>
    {
        TextBox? keyBox = null;

        var key = ShowSpecialVersion(dialog =>
        {
            keyBox = dialog.KeyField.KeyBox;
            keyBox.Text = ValidKey;
            dialog.Close();
        });

        key.ShouldBeNull();
        keyBox.ShouldNotBeNull().Text.ShouldBeNullOrEmpty();
    });

    [Theory]
    [InlineData("", null)]
    [InlineData(ValidKey, ValidKey)]
    public Task DownloadConfirm_WhenConfirmed_ReturnsTheArgumentsWithTheKey(string input, string? expectedKey) => fixture.Dispatch(() =>
    {
        var result = ShowDownloadConfirm(TestData.Game(), dialog =>
        {
            dialog.KeyField.KeyBox.Text = input;
            Press(dialog, Key.Enter);
        });

        result.ShouldBe(Download with { Key = expectedKey });
    });

    [Fact]
    public Task DownloadConfirm_WithAnInvalidKey_StaysOpenAndCancellingReturnsNothing() => fixture.Dispatch(() =>
    {
        var afterConfirming = (IsVisible: false, HasError: false);
        TextBox? keyBox = null;

        var result = ShowDownloadConfirm(TestData.Game(), dialog =>
        {
            keyBox = dialog.KeyField.KeyBox;
            keyBox.Text = "bad";
            Press(dialog, Key.Enter);
            afterConfirming = (dialog.IsVisible, dialog.KeyField.KeyError.IsVisible);
            Press(dialog, Key.Escape);
        });

        afterConfirming.ShouldBe((true, true));
        result.ShouldBeNull();
        keyBox.ShouldNotBeNull().Text.ShouldBeNullOrEmpty();
    });

    [Theory]
    [InlineData("https://lostiefangames.blogspot.com/", true)]
    [InlineData("", false)]
    public Task DownloadConfirm_ShowsTheGameAndItsPageOnlyWhenItHasOne(string url, bool expectedPageVisible) => fixture.Dispatch(() =>
    {
        string?[] texts = [];
        var pageVisible = !expectedPageVisible;
        var game = new GameInfo { Nombre = "Test Game", PesoGB = 0.5, Url = url };

        ShowDownloadConfirm(game, dialog =>
        {
            texts = [dialog.TitleText.Text, dialog.GameTitleText.Text, dialog.DownloadPathText.Text, dialog.GameSizeText.Text];
            pageVisible = dialog.ViewPageButton.IsVisible;
            dialog.Close();
        });

        texts.ShouldBe([Strings.DownloadDialogTitle, game.Nombre, @"C:\Games", game.PesoFormateado]);
        pageVisible.ShouldBe(expectedPageVisible);
    });

    [Theory]
    [InlineData("https://evil.example/logo.png", false)]
    [InlineData("/public/imgs/4.png", true)]
    public Task DownloadConfirm_RequestsOnlyLogosFromTheCdnAndOtherwiseShowsTheIcon(string logo, bool isAllowed) => fixture.Dispatch(() =>
    {
        var loader = Substitute.For<IRemoteImageLoader>();
        loader.LoadAsync(Arg.Any<Uri>()).Returns(Task.FromResult<Bitmap?>(null));
        var shown = (Logo: (Uri?)null, Fallback: isAllowed);
        Application.Current!.Resources[RemoteImage.LoaderResourceKey] = loader;

        try
        {
            ShowDownloadConfirm(TestData.Game(logo: logo), dialog =>
            {
                shown = (dialog.GameLogoImage.Uri, dialog.GameLogoFallback.IsVisible);
                dialog.Close();
            });
        }
        finally
        {
            Application.Current.Resources.Remove(RemoteImage.LoaderResourceKey);
        }

        shown.ShouldBe((isAllowed ? new Uri(Endpoints.CdnBaseUri, logo) : null, !isAllowed));
        loader.ReceivedCalls().Count().ShouldBe(isAllowed ? 1 : 0);
        if (isAllowed) loader.Received(1).LoadAsync(new Uri(Endpoints.CdnBaseUri, logo));
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task KeyDialogs_RequestCaptureExclusionBeforeOpening(bool specialVersion) => fixture.Dispatch(() =>
    {
        var steps = new List<string>();
        using var capture = Logs.Capture((_, message) =>
        {
            if (message.Contains("capture", StringComparison.Ordinal)) steps.Add("exclude");
        });
        using var subscription = Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) =>
        {
            if (window is SpecialVersionDialog or DownloadConfirmDialog) steps.Add("open");
        });

        if (specialVersion) ShowSpecialVersion(dialog => dialog.Close());
        else ShowDownloadConfirm(TestData.Game(), dialog => dialog.Close());

        steps.ShouldBe(["exclude", "open"]);
    });

    [Fact]
    public Task KeyDialogs_WithoutAVisibleOwner_AreShownAsTopmostWindows() => fixture.Dispatch(() =>
    {
        _ = TestData.SettingsViewModel();
        var shown = (Topmost: false, Owner: (WindowBase?)new Window());
        using var subscription = Window.WindowOpenedEvent.AddClassHandler<SpecialVersionDialog>((dialog, _) =>
        {
            shown = (dialog.Topmost, dialog.Owner);
            Dispatcher.UIThread.Post(dialog.Close);
        });

        SpecialVersionDialog.Show(Strings, new Window());

        shown.ShouldBe((true, null));
    });

    [Fact]
    public Task KeyDialogs_DoNotLogTheKey() => fixture.Dispatch(() =>
    {
        var messages = new List<string>();
        using var capture = Logs.Capture((_, message) => messages.Add(message));

        ShowSpecialVersion(dialog =>
        {
            dialog.KeyField.KeyBox.Text = ValidKey;
            Press(dialog, Key.Enter);
        });
        ShowDownloadConfirm(TestData.Game(), dialog =>
        {
            dialog.KeyField.KeyBox.Text = ValidKey;
            Press(dialog, Key.Enter);
        });

        messages.ShouldNotBeEmpty();
        messages.ShouldAllBe(message => !message.Contains(ValidKey));
    });

    [Theory]
    [InlineData(2, true)]
    [InlineData(0, false)]
    public Task DownloadConfirm_WhenEscapeIsPressedInItsPath_ClosesOnlyWithoutItsMenu(int selected, bool hasMenu) => fixture.Dispatch(() =>
    {
        var result = (Opened: false, IsMenuOpen: true, IsDialogVisible: !hasMenu);

        ShowDownloadConfirm(TestData.Game(), dialog =>
        {
            var path = dialog.DownloadPathText;
            path.Focus();
            path.SelectionEnd = selected;
            Press(dialog, Key.Apps);
            dialog.KeyRelease(Key.Apps, RawInputModifiers.None, PhysicalKey.None, null);
            result.Opened = path.ContextFlyout!.IsOpen;
            Press(dialog, Key.Escape);
            (result.IsMenuOpen, result.IsDialogVisible) = (path.ContextFlyout!.IsOpen, dialog.IsVisible);
            dialog.Close();
        });

        result.ShouldBe((hasMenu, false, hasMenu));
    });

    private static string? ShowSpecialVersion(Action<SpecialVersionDialog> answer)
    {
        var owner = ShowOwner(answer);

        var key = SpecialVersionDialog.Show(Strings, owner);

        owner.Close();
        return key;
    }

    private static GameDownloadArgs? ShowDownloadConfirm(GameInfo game, Action<DownloadConfirmDialog> answer)
    {
        var owner = ShowOwner(answer);

        var result = DownloadConfirmDialog.Show(game, Download, @"C:\Games", Strings, owner);

        owner.Close();
        return result;
    }

    private static Window ShowOwner<TDialog>(Action<TDialog> answer) where TDialog : Window
    {
        _ = TestData.SettingsViewModel();
        var owner = new Window();
        owner.Show();
        Dispatcher.UIThread.Post(() =>
        {
            if (owner.OwnedWindows is [TDialog dialog]) answer(dialog);
        });
        return owner;
    }

    private static void Press(Window window, Key key) => window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
}
