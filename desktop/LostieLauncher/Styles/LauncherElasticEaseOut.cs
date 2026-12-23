using Avalonia.Animation.Easings;

namespace LostieLauncher.Styles;

public sealed class LauncherElasticEaseOut : Easing
{
    public int Oscillations { get; init; } = 3;

    public double Springiness { get; init; } = 3;

    public override double Ease(double progress) => 1 - EaseIn(1 - progress);

    private double EaseIn(double progress)
    {
        var oscillations = Math.Max(0, Oscillations);
        var springiness = Math.Max(0, Springiness);
        var exponential = springiness == 0 ? progress : (Math.Exp(springiness * progress) - 1) / (Math.Exp(springiness) - 1);
        return exponential * Math.Sin((2 * Math.PI * oscillations + Math.PI / 2) * progress);
    }
}
