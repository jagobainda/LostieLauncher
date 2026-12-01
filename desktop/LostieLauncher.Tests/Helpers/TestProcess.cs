using System.Diagnostics;

namespace LostieLauncher.Tests.Helpers;

public static class TestProcess
{
    public static Process StartBlocking() => Process.Start(new ProcessStartInfo("cmd.exe", "/c pause")
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardInput = true,
        RedirectStandardOutput = true
    })!;
}
