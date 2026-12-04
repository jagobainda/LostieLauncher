namespace LostieLauncher.Services;

public interface INetworkCostService
{
    public NetworkCost GetInternetConnectionCost();
}

public enum NetworkCost
{
    Unknown,
    Unmetered,
    Metered
}
