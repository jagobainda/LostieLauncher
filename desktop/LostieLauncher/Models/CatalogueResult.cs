namespace LostieLauncher.Models;

public enum CatalogueOutcome
{
    Loaded,
    Blocked,
    Failed
}

public sealed record CatalogueResult(CatalogueOutcome Outcome, List<GameInfo> Games)
{
    public static CatalogueResult Loaded(List<GameInfo> games) => new(CatalogueOutcome.Loaded, games);
    public static CatalogueResult Blocked() => new(CatalogueOutcome.Blocked, []);
    public static CatalogueResult Failed() => new(CatalogueOutcome.Failed, []);
}
