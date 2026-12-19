using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public class UpdateRequirementPolicyTests
{
    [Theory]
    [InlineData("0.9.5", "0.9.3", "0.9.4")]
    [InlineData("0.9.4", "0.9.3", "0.9.4")]
    [InlineData("0.9.4", "0.9.4-pre.5", "0.9.4")]
    [InlineData("0.9.4-pre.5", "0.9.4-pre.4", "0.9.4-pre.5")]
    [InlineData("0.9.4-pre.10", "0.9.4-pre.9", "0.9.4-pre.10")]
    public void Decide_InstalledBelowMinimumAndOfferedReachesIt_IsRequired(string offered, string installed, string minimum) =>
        UpdateRequirementPolicy.Decide(offered, installed, minimum).ShouldBe(UpdateRequirement.Required);

    [Theory]
    [InlineData("0.9.5", "0.9.4", "0.9.4")]
    [InlineData("0.9.6", "0.9.5", "0.9.4")]
    [InlineData("0.9.4", "0.9.4-pre.5", "0.9.4-pre.5")]
    [InlineData("0.9.4", "0.9.4-pre.5", "0.9.4-pre.4")]
    public void Decide_InstalledMeetsMinimum_IsOptional(string offered, string installed, string minimum) =>
        UpdateRequirementPolicy.Decide(offered, installed, minimum).ShouldBe(UpdateRequirement.Optional);

    [Fact]
    public void Decide_NoMinimum_IsOptional() =>
        UpdateRequirementPolicy.Decide("0.9.5", "0.9.3", null).ShouldBe(UpdateRequirement.Optional);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    public void Decide_UnknownInstalledVersion_IsOptional(string? installed) =>
        UpdateRequirementPolicy.Decide("0.9.5", installed, "0.9.4").ShouldBe(UpdateRequirement.Optional);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("latest")]
    [InlineData("0.9")]
    [InlineData("v0.9.4")]
    [InlineData("0.9.6")]
    [InlineData("99999999999.0.0")]
    public void Decide_InvalidOrUnreachableMinimum_IsInvalidMinimum(string minimum) =>
        UpdateRequirementPolicy.Decide("0.9.5", "0.9.3", minimum).ShouldBe(UpdateRequirement.InvalidMinimum);

    [Fact]
    public void Decide_StableMinimumAndPrereleaseOffer_IsInvalidMinimum() =>
        UpdateRequirementPolicy.Decide("0.9.4-pre.5", "0.9.4-pre.4", "0.9.4").ShouldBe(UpdateRequirement.InvalidMinimum);
}
