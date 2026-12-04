using System.Runtime.InteropServices;

namespace LostieLauncher.Services;

internal sealed class WindowsNetworkCostService : INetworkCostService
{
    private const ConnectionCost MeteredCosts = ConnectionCost.Fixed | ConnectionCost.Variable |
        ConnectionCost.OverDataLimit | ConnectionCost.Roaming | ConnectionCost.ApproachingDataLimit;

    public NetworkCost GetInternetConnectionCost()
    {
        try
        {
            var manager = (INetworkCostManager)new NetworkListManager();
            var result = manager.GetCost(out var cost, 0);
            if (result < 0)
            {
                Logs.InfoLogManager($"Windows could not determine the internet connection cost (HRESULT 0x{result:X8}).");
                return NetworkCost.Unknown;
            }

            if ((cost & MeteredCosts) != 0) return NetworkCost.Metered;
            return (cost & ConnectionCost.Unrestricted) != 0 ? NetworkCost.Unmetered : NetworkCost.Unknown;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            Logs.ErrorLogManager(ex);
            return NetworkCost.Unknown;
        }
    }

    [Flags]
    private enum ConnectionCost : uint
    {
        Unrestricted = 0x1,
        Fixed = 0x2,
        Variable = 0x4,
        OverDataLimit = 0x10000,
        Roaming = 0x40000,
        ApproachingDataLimit = 0x80000
    }

    [ComImport, Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")]
    private class NetworkListManager;

    [ComImport, Guid("DCB00008-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface INetworkCostManager
    {
        [PreserveSig]
        public int GetCost(out ConnectionCost cost, nint destination);
    }
}
