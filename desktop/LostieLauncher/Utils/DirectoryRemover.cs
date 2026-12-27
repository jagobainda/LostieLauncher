using LostieLauncher.Models;

namespace LostieLauncher.Utils;

public static class DirectoryRemover
{
    private const int DefaultMaxAttempts = 3;
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromMilliseconds(300);

    public static DirectoryDeletionResult Delete(string path, bool continuePastBlocked = false) =>
        Delete(path, DefaultMaxAttempts, DefaultRetryDelay, continuePastBlocked);

    internal static DirectoryDeletionResult Delete(string path, int maxAttempts, TimeSpan retryDelay, bool continuePastBlocked = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);

        var deletedEntries = 0;

        for (var attempt = 1; ; attempt++)
        {
            if (!Directory.Exists(path)) return new DirectoryDeletionResult(true, attempt, DeletedEntries: deletedEntries);

            var pass = new DeletionPass(continuePastBlocked);
            DeleteTree(path, pass);
            deletedEntries += pass.DeletedEntries;

            if (pass.BlockedEntries == 0) return new DirectoryDeletionResult(true, attempt, DeletedEntries: deletedEntries);

            if (attempt >= maxAttempts)
                return new DirectoryDeletionResult(false, attempt, pass.FirstBlockedPath, pass.FirstError, deletedEntries, pass.BlockedEntries);

            var backoff = retryDelay * attempt;
            Logs.InfoLogManager($"Delete attempt {attempt}/{maxAttempts} left {pass.BlockedEntries} blocked item(s), the first at '{pass.FirstBlockedPath}' ({pass.FirstError?.Message}), retrying in {backoff.TotalMilliseconds:0} ms...");
            if (backoff > TimeSpan.Zero) Thread.Sleep(backoff);
        }
    }

    private static void DeleteTree(string directory, DeletionPass pass)
    {
        var blockedBefore = pass.BlockedEntries;

        try
        {
            if (!IsReparsePoint(directory))
            {
                foreach (var file in Directory.EnumerateFiles(directory).TakeWhile(_ => !pass.IsStopped)) pass.TryDelete(file, File.Delete);

                foreach (var subdirectory in Directory.EnumerateDirectories(directory).TakeWhile(_ => !pass.IsStopped)) DeleteTree(subdirectory, pass);
            }
        }
        catch (Exception ex)
        {
            pass.AddBlocked(directory, ex);
            return;
        }

        if (pass.BlockedEntries == blockedBefore) pass.TryDelete(directory, Directory.Delete);
    }

    private static void ClearReadOnly(string path)
    {
        try
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReadOnly) == 0) return;

            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private static bool IsReparsePoint(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return true;
        }
    }

    private sealed class DeletionPass(bool continuePastBlocked)
    {
        public int DeletedEntries { get; private set; }
        public int BlockedEntries { get; private set; }
        public bool IsStopped => BlockedEntries > 0 && !continuePastBlocked;
        public string? FirstBlockedPath { get; private set; }
        public Exception? FirstError { get; private set; }

        public void TryDelete(string path, Action<string> delete)
        {
            try
            {
                ClearReadOnly(path);
                delete(path);
                DeletedEntries++;
            }
            catch (Exception ex)
            {
                AddBlocked(path, ex);
            }
        }

        public void AddBlocked(string path, Exception error)
        {
            BlockedEntries++;
            FirstBlockedPath ??= path;
            FirstError ??= error;
        }
    }
}
