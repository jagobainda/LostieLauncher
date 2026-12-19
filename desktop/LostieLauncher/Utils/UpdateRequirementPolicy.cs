using NuGet.Versioning;

namespace LostieLauncher.Utils;

public enum UpdateRequirement
{
    Optional,

    Required,

    InvalidMinimum
}

public static class UpdateRequirementPolicy
{
    public static UpdateRequirement Decide(string offeredVersion, string? installedVersion, string? minimumVersion)
    {
        if (minimumVersion is null) return UpdateRequirement.Optional;

        if (!SemanticVersion.TryParse(minimumVersion, out var minimum)
            || !SemanticVersion.TryParse(offeredVersion, out var offered)
            || offered < minimum)
            return UpdateRequirement.InvalidMinimum;

        return installedVersion is not null && SemanticVersion.TryParse(installedVersion, out var installed) && installed < minimum
            ? UpdateRequirement.Required
            : UpdateRequirement.Optional;
    }
}
