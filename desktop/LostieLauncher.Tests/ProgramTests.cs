using LostieLauncher.Services;
using NuGet.Versioning;
using System.Runtime.CompilerServices;
using Velopack;

namespace LostieLauncher.Tests;

public class ProgramTests
{
    private readonly IWindowsStartupService _windowsStartupService = Substitute.For<IWindowsStartupService>();

    [Fact]
    public void CreateVelopackApp_DoesNotApplyDownloadedUpdatesOnStartup()
    {
        var sut = Program.CreateVelopackApp(_windowsStartupService);

        AutoApply(sut).ShouldBeFalse();
    }

    [Fact]
    public void CreateVelopackApp_WhenUninstalling_RemovesTheWindowsStartupEntry()
    {
        var sut = Program.CreateVelopackApp(_windowsStartupService);

        UninstallHook(sut)?.Invoke(SemanticVersion.Parse("1.0.0"));

        _windowsStartupService.Received(1).Disable();
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_autoApply")]
    private static extern ref bool AutoApply(VelopackApp app);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_uninstall")]
    private static extern ref VelopackHook? UninstallHook(VelopackApp app);
}
