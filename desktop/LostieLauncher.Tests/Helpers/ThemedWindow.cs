using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using LostieLauncher.Models;

namespace LostieLauncher.Tests.Helpers;

public static class ThemedWindow
{
    public static Window Create(Control content, AppTheme theme)
    {
        var window = new Window { Width = 600, Height = 600, Content = content };
        window.Resources.MergedDictionaries.Add(Load(theme));
        return window;
    }

    public static void ChangeTheme(this Window window, AppTheme theme) => window.Resources.MergedDictionaries[0] = Load(theme);

    private static ResourceInclude Load(AppTheme theme) => new((Uri?)null) { Source = new Uri($"avares://LostieLauncher/Themes/{theme}.axaml") };
}
