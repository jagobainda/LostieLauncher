namespace LostieLauncher.Models;

public enum UninstallOutcome
{
    Completed,

    FilesNotFound,

    FilesLeftBehind,

    NothingDeleted,

    GameRunning,

    GameUpdating,

    RegistryUpdateFailed
}

public sealed record UninstallResult(UninstallOutcome Outcome, string? BlockingPath = null, int RemainingEntries = 0);
