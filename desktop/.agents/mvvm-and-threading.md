# Desktop MVVM and threading

Use CommunityToolkit.Mvvm as the existing ViewModels do.

- ViewModels derive from `ObservableObject` and use the partial-property form
  of `[ObservableProperty]`, not annotated private backing fields.
- Use `[NotifyPropertyChangedFor(nameof(...))]` for derived properties when
  the generator can raise the notification.
- Use `[RelayCommand]` and its `CanExecute` option. Refresh guards with
  `NotifyCanExecuteChanged()` when their inputs change.
- An asynchronous command disables its button while it runs, and Avalonia takes
  the focus away from a disabled control. `CheckForUpdatesCommand` ends in a
  dialog that returns the focus to its button, so it allows concurrent
  executions and ignores the ones that arrive during a check.
- Communicate through state notifications or explicit events. A ViewModel
  does not reach into a View.
- Code-behind handles visual concerns: initialization, injected DataContext,
  window chrome, keyboard bindings, styled properties and scrolling.
  A ViewModel requests a visual effect with an event; unsubscribe when the
  DataContext changes, following `LibraryView`.
- An endless animation in a `ControlTheme` keeps running after its view is
  removed, and keeps the view alive, if its control never reached the visual
  tree, as in a hidden panel. Put it behind a class that a binding turns off, as
  `SkeletonBlockStyle` does with `loading`. The skeletons bind it to
  `ILoadingViewModel.IsLoading`; a removed view loses its `DataContext`, so the
  class goes away even if the content was still loading.
- `LineBreakHints` marks with invisible characters where a text can break, only
  in the text that is drawn. Names, tooltips and links use the original text. A
  line never ends after a `/` in the middle of a word, so a URL moves whole to
  the next line; one longer than the line breaks at any character, as long words
  do. Hyphens and the other marks still allow a break.

## Installed games

- `GamesViewModel` reads the installed games without waiting for the catalogue,
  so they can be played at once. When `LibraryViewModel.Games` changes, it
  updates the same cards. Only the automatic updates wait for
  `LibraryLoadedTask`.
- Loads run one at a time. A load reads again if a game was installed or
  uninstalled, or the download directory changed, while it was reading.
- A refresh keeps the card of a game whose identifier, version and type did not
  change, because the card holds the state of an uninstall in progress. The
  skeletons only show while there are no cards.
- Changing the download directory removes the cards at once: an action on one of
  them would affect the new directory.

## Main window

- Windows does not rescale a window hidden in the tray when the display scale
  changes. `MainWindow` sets its minimum and maximum to its own size, so that
  Windows cannot give it another one, and fits it to its current screen when it
  is shown, restored or moved and when the screens change. After a move or a
  `WindowState` change the fit is posted, because Windows has not finished
  placing the window when it reports them.
- The fit brings the window inside the work area only if its size in pixels or
  the work area under it changed. Other screens do not count.
- While the user drags the window, between `WM_ENTERSIZEMOVE` and
  `WM_EXITSIZEMOVE`, nothing resizes or moves it: doing so could send it back
  and forth between two screens. When the drag ends, only a change of its size
  in pixels moves it, so it stays where it was dropped.
- When the main window leaves the screen or returns to it, `ResetToolTips`
  closes its tooltips, stops the pending ones and forgets that the keyboard was
  used last. Otherwise the tooltip returns with the window, opened by the focus
  or by the last known pointer position. It also runs on return because a dialog
  can use the keyboard while the main window is hidden or minimized.

## Async and threading

- Service and utility awaits use `.ConfigureAwait(false)`.
- Do not block with `.Result` or `.Wait()`, or wrap blocking work in `Task.Run`
  just to simulate an asynchronous API. Accept cancellation for long operations.
- Restrict `async void` to event handlers, with exception handling and logging.
- Marshal bound-state changes to the UI thread through the injected
  `IUiDispatcher`: `Invoke` runs on the UI thread and waits, `TryInvoke` does
  the same and returns whether there was a UI to run on, `Post` queues without
  waiting, and `CheckAccess()` tells whether the caller is already on the UI
  thread. ViewModels and services do not marshal through `Dispatcher.UIThread`
  or another dispatcher of their own:

```csharp
if (!_uiDispatcher.TryInvoke(() => InstalledGames.Add(info))) return;
```

- Without an `Application`, `AvaloniaUiDispatcher` reports `CheckAccess()` as
  true, skips `TryInvoke` work and returns false, runs `Invoke` work on the
  calling thread and discards `Post` work. ViewModels that must do nothing
  without a UI use `TryInvoke`; `UpdateNotifier` and `DownloadLocationNotifier`
  use `Invoke`.
- Dialogs are synchronous: `SynchronousDialog` and `FolderPicker` keep the UI
  thread running with `Dispatcher.UIThread.PushFrame` until the user answers.
  Open them on the UI thread, through their adapters.
- A `CustomMessageBox` with `isDismissible: false` cancels only
  `WindowCloseReason.WindowClosing`, so hiding the main window, exiting or
  ending the Windows session still closes it. If the dialog that owns it
  closes, Avalonia closes it too and `Show` displays it again.
- ViewModels change the main window through `IMainWindowState`, never through
  the application lifetime's `MainWindow`.
- Use `Interlocked` / `Volatile` for shared counters where appropriate.
- Tests inject `SynchronousUiDispatcher` from [testing.md](testing.md), which
  runs the work inline, instead of pumping the real UI dispatcher.
