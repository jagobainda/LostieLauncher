# Desktop MVVM and threading

Use CommunityToolkit.Mvvm as the existing ViewModels do.

- ViewModels derive from `ObservableObject` and use the partial-property form
  of `[ObservableProperty]`, not annotated private backing fields.
- Use `[NotifyPropertyChangedFor(nameof(...))]` for derived properties when
  the generator can raise the notification.
- Use `[RelayCommand]` and its `CanExecute` option. Refresh guards with
  `NotifyCanExecuteChanged()` when their inputs change.
- Communicate through state notifications or explicit events. A ViewModel
  does not reach into a View.
- Code-behind handles visual concerns: initialization, injected DataContext,
  window chrome, keyboard bindings, styled properties and scrolling.
  A ViewModel requests a visual effect with an event; unsubscribe when the
  DataContext changes, following `LibraryView`.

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
