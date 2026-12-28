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
    public void UpdateRequiredMessage_InEveryLanguage_NamesTheVersion(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        var message = string.Format(strings.UpdateRequiredMessage, "1.2.3");

        message.ShouldContain("1.2.3");
        message.ShouldNotBe(string.Format(strings.UpdateAvailableMessage, "1.2.3"));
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
    public void UninstallErrorSeveralMessage_InEveryLanguage_NamesTheGameTheFolderAndTheCount(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        var message = string.Format(strings.UninstallErrorSeveralMessage, "Demo", @"C:\games\folder", 27);

        message.ShouldContain("Demo");
        message.ShouldContain(@"C:\games\folder");
        message.ShouldContain("27");
        message.ShouldNotContain("{");
    }

    [Fact]
    public void UninstallErrorSeveralMessage_IsTranslatedInEveryLanguage()
    {
        IStrings[] catalogues = [new Esp(), new Eng(), new Cat(), new Eus(), new Gal(), new Por(), new Val(), new Fra()];

        catalogues.Select(strings => strings.UninstallErrorSeveralMessage).Distinct().Count().ShouldBe(catalogues.Length);
    }
}
