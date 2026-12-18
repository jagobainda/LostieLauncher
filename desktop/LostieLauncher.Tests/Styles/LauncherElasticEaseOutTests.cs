using LostieLauncher.Styles;

namespace LostieLauncher.Tests.Styles;

public sealed class LauncherElasticEaseOutTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.05, 0.28186821402792905)]
    [InlineData(0.1, 0.5730054388117918)]
    [InlineData(0.2, 1)]
    [InlineData(0.3, 1.1540503846407644)]
    [InlineData(0.5, 1.0536398335014912)]
    [InlineData(0.65, 0.9876570878565867)]
    [InlineData(0.9, 0.9968882343177191)]
    [InlineData(1, 1)]
    public void Ease_WithOneOscillationAndSpringinessFive_MatchesWpfElasticEaseOut(double progress, double expected)
    {
        var sut = new LauncherElasticEaseOut { Oscillations = 1, Springiness = 5 };

        var eased = sut.Ease(progress);

        eased.ShouldBe(expected, 1e-12);
    }

    [Theory]
    [InlineData(0.1, 1.3301592387673535)]
    [InlineData(0.25, 0.829812706032933)]
    [InlineData(0.5, 1.1289943249449825)]
    [InlineData(0.75, 1.0540709678389732)]
    public void Ease_WithWpfDefaults_MatchesWpfElasticEaseOut(double progress, double expected)
    {
        var sut = new LauncherElasticEaseOut();

        var eased = sut.Ease(progress);

        eased.ShouldBe(expected, 1e-12);
    }

    [Theory]
    [InlineData(0.1, 0.3636038969321074)]
    [InlineData(0.5, 1.3535533905932737)]
    public void Ease_WithZeroSpringiness_MatchesWpfElasticEaseOut(double progress, double expected)
    {
        var sut = new LauncherElasticEaseOut { Oscillations = 1, Springiness = 0 };

        var eased = sut.Ease(progress);

        eased.ShouldBe(expected, 1e-12);
    }
}
