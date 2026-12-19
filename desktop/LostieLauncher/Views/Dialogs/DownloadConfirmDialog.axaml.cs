using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LostieLauncher.Content;
using LostieLauncher.Core;
using LostieLauncher.Models;

namespace LostieLauncher.Views.Dialogs;

public partial class DownloadConfirmDialog : Window
{
    private readonly string _gameUrl = string.Empty;
    private bool _confirmed;
    private string? _resultKey;

    public DownloadConfirmDialog() => InitializeComponent();

    private DownloadConfirmDialog(GameInfo game, string downloadPath, IStrings strings) : this()
    {
        _gameUrl = game.Url;

        TitleText.Text = strings.DownloadDialogTitle;
        GameTitleText.Text = game.Nombre;
        DescriptionText.Text = string.IsNullOrWhiteSpace(game.Descripcion)
            ? strings.DownloadDialogNoDescription
            : game.Descripcion;

        ViewPageText.Text = strings.DownloadDialogViewPage;
        ViewPageButton.IsVisible = !string.IsNullOrWhiteSpace(game.Url);

        PathLabel.Text = strings.DownloadDialogPath;
        DownloadPathText.Text = downloadPath;

        GameSizeLabel.Text = $"{strings.DownloadDialogGameSize}:";
        GameSizeText.Text = game.PesoFormateado;

        FreeSpaceLabel.Text = $"{strings.DownloadDialogFreeSpace}:";
        FreeSpaceText.Text = GetFreeSpace(downloadPath);

        KeyField.SetText(strings, strings.DownloadDialogKey);

        DownloadButton.Content = strings.BtnDownload;
        CancelButton.Content = strings.BtnCancel;

        if (CdnLogoUrl.Resolve(Endpoints.CdnBaseUri, game.Logo) is { } logoUri)
        {
            GameLogoImage.Uri = logoUri;
            GameLogoImage.IsVisible = true;
            GameLogoFallback.IsVisible = false;
        }

        KeyboardShortcuts.RegisterDialog(
            this,
            onConfirm: ConfirmDownload,
            onCancel: Close);
        KeyDialogCapture.Exclude(this);
        Closed += (_, _) => KeyField.Clear();
    }

    private void ConfirmDownload()
    {
        if (!KeyField.TryGetKey(optional: true, out _resultKey)) return;

        Logs.DebugLogManager(_resultKey is null ? "Download confirmed." : "Download confirmed. Key provided.");
        _confirmed = true;
        Close();
    }

    public static GameDownloadArgs? Show(GameInfo game, GameDownloadArgs args, string downloadPath, IStrings strings, Window? owner = null)
    {
        var dialog = new DownloadConfirmDialog(game, downloadPath, strings);
        dialog.ShowAndWait(owner);

        return dialog._confirmed ? args with { Key = dialog._resultKey } : null;
    }

    private static string GetFreeSpace(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root)) return "—";

            var drive = new DriveInfo(root);
            var freeGB = drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);

            return DownloadSizeFormatter.FormatGigabytes(freeGB);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return "—";
        }
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 1 && e.Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => Close();

    private void DownloadButton_Click(object? sender, RoutedEventArgs e) => ConfirmDownload();

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Logs.DebugLogManager("Download confirm dialog cancelled by user.");
        Close();
    }

    private void ViewPageButton_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_gameUrl)) return;

        UrlLauncher.OpenHttps(_gameUrl);
    }
}
