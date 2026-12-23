using Avalonia.Controls;
using Avalonia.Threading;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Views.Partials;

public partial class LibraryView : UserControl
{
    private LibraryViewModel? _viewModel;

    public LibraryView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null) _viewModel.ScrollToGameRequested -= ScrollToGame;
        _viewModel = DataContext as LibraryViewModel;
        if (_viewModel is null) return;

        _viewModel.ScrollToGameRequested += ScrollToGame;
        if (_viewModel.PendingScrollGameId is { } gameId) ScrollToGame(gameId);
    }

    private void ScrollToGame(string gameId)
    {
        var viewModel = _viewModel;
        Dispatcher.UIThread.Post(() =>
        {
            if (viewModel != _viewModel) return;
            var game = viewModel?.Games.FirstOrDefault(game => game.GameId == gameId);
            if (game is not null) GamesItemsControl.ContainerFromItem(game)?.BringIntoView();
        }, DispatcherPriority.Loaded);
    }
}
