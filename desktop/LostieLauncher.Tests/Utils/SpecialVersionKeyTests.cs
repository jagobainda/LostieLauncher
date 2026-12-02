using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public class SpecialVersionKeyTests
{
    [Theory]
    [InlineData("", true, true, null)]
    [InlineData("  ", true, true, null)]
    [InlineData("", false, false, null)]
    [InlineData("  ", false, false, null)]
    [InlineData("abc123", true, false, null)]
    [InlineData("abc123", false, false, null)]
    [InlineData("ABCD-1234-EF H-5678-IJKL", false, false, null)]
    [InlineData("ABCD-1234-EFGH-5678-IJKÉ", false, false, null)]
    [InlineData("AbCd-1234-EFGH-5678-IjKl", true, true, "AbCd-1234-EFGH-5678-IjKl")]
    [InlineData("  AbCd-1234-EFGH-5678-IjKl  ", false, true, "AbCd-1234-EFGH-5678-IjKl")]
    public void TryNormalize_OptionalAndRequiredInputs_ReturnsOnlyAcceptedKeys(string input, bool optional, bool expected, string? expectedKey)
    {
        var accepted = SpecialVersionKey.TryNormalize(input, optional, out var key);

        accepted.ShouldBe(expected);
        key.ShouldBe(expectedKey);
    }
}
