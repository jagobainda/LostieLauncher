namespace LostieLauncher.Models;

public enum UninstallOutcome
{
    Completed,

    FilesNotFound,

    FilesLeftBehind,

    NothingDeleted,

    GameRunning,

    RegistryUpdateFailed
}

public sealed record UninstallResult(UninstallOutcome Outcome, string? BlockingPath = null);
