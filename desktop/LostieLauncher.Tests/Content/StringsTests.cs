using LostieLauncher.Content;

namespace LostieLauncher.Tests.Content;

public class StringsTests
{
    [Theory]
    [InlineData(typeof(Esp))]
    [InlineData(typeof(Eng))]
    [InlineData(typeof(Cat))]
    [InlineData(typeof(Eus))]
    [InlineData(typeof(Gal))]
    [InlineData(typeof(Por))]
    [InlineData(typeof(Val))]
    [InlineData(typeof(Fra))]
    public void IconOnlyButtonLabels_InEveryLanguage_DescribeDistinctActions(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        var labels = new[] { strings.TooltipClose, strings.TooltipMinimize, strings.TooltipClearFaqSearch };

        labels.ShouldAllBe(label => !string.IsNullOrWhiteSpace(label));
        labels.Distinct().Count().ShouldBe(labels.Length);
    }

    [Theory]
    [InlineData(typeof(Esp))]
    [InlineData(typeof(Eng))]
    [InlineData(typeof(Cat))]
    [InlineData(typeof(Eus))]
    [InlineData(typeof(Gal))]
    [InlineData(typeof(Por))]
    [InlineData(typeof(Val))]
    [InlineData(typeof(Fra))]
    public void WelcomeDialogDescription_InEveryLanguage_DisclosesNetworkRequestsAndLocalLogs(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;
        var description = strings.WelcomeDialogDescription;

        description.ShouldContain("Twitch");
        description.ShouldContain("IP");
        description.ShouldContain("6");
        description.ShouldNotContain("Kirin");
        description.ShouldNotContain("No recopilamos ninguna información");
        description.ShouldNotContain("We don't collect any information");
        description.ShouldNotContain("No recollim cap tipus");
        description.ShouldNotContain("Ez dugu inolako informaziorik");
        description.ShouldNotContain("Non recollemos ningún tipo");
        description.ShouldNotContain("Não coletamos nenhum tipo");
        description.ShouldNotContain("Nous ne collectons aucune information");
    }

    [Theory]
    [InlineData(typeof(Esp))]
    [InlineData(typeof(Eng))]
    [InlineData(typeof(Cat))]
    [InlineData(typeof(Eus))]
    [InlineData(typeof(Gal))]
    [InlineData(typeof(Por))]
    [InlineData(typeof(Val))]
    [InlineData(typeof(Fra))]
    public void GameIntegrityMismatchMessages_InEveryLanguage_ArePopulatedAndPreserveGamePlaceholder(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        strings.GameIntegrityMismatchMessage.ShouldNotBeNullOrWhiteSpace();
        strings.GameIntegrityMismatchMessage.ShouldContain("{0}");
        strings.GameIntegrityMismatchReinstallMessage.ShouldNotBeNullOrWhiteSpace();
        strings.GameIntegrityMismatchReinstallMessage.ShouldContain("{0}");
        string.Format(strings.GameIntegrityMismatchMessage, "Demo").ShouldContain("Demo");
        string.Format(strings.GameIntegrityMismatchReinstallMessage, "Demo").ShouldContain("Demo");
    }
}
