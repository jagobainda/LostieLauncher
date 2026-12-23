using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Models;
using LostieLauncher.Tests.Views.Components;

namespace LostieLauncher.Tests.Views;

[Collection(AvaloniaCollection.Name)]
public class ViewThemeTests(AvaloniaApplicationFixture fixture)
{
    private static readonly string[] StyledStates = [":pointerover", ":pressed", ":checked", ":selected", ":indeterminate", ":focus-visible", ":disabled"];

    public static readonly MatrixTheoryData<Type, AppTheme> ViewsAndThemes = new(
        typeof(App).Assembly.GetTypes().Where(type => type.Namespace?.StartsWith("LostieLauncher.Views") == true && type.IsAssignableTo(typeof(Control))),
        Enum.GetValues<AppTheme>());

    [Theory]
    [MemberData(nameof(ViewsAndThemes))]
    public Task View_WithEveryTheme_FindsAllItsResources(Type view, AppTheme theme) => fixture.Dispatch(() =>
    {
        var dictionaries = Application.Current!.Resources.MergedDictionaries;
        var original = Themes(dictionaries);
        var missing = new MissingResources();
        try
        {
            foreach (var previous in original) dictionaries.Remove(previous);
            TestData.SettingsViewModel(TestData.AppSettings(theme: theme));
            dictionaries.Insert(0, missing);
            missing.Keys.Clear();
            var control = ComponentAppearanceTests.Create(view);
            var window = control as Window ?? new Window { Content = control };
            window.Closing += (_, e) => e.Cancel = false;

            window.Show();
            ShowEveryState(window);
            window.Close();

            Themes(dictionaries).Single().Source!.OriginalString.ShouldEndWith($"/{theme}.axaml");
            missing.Keys.ShouldBeEmpty();
        }
        finally
        {
            dictionaries.Remove(missing);
            foreach (var loaded in Themes(dictionaries)) dictionaries.Remove(loaded);
            foreach (var previous in original) dictionaries.Add(previous);
        }
    });

    private static List<ResourceInclude> Themes(IEnumerable<IResourceProvider> dictionaries) =>
        [.. dictionaries.OfType<ResourceInclude>().Where(dictionary => dictionary.Source?.OriginalString.Contains("Themes/") == true)];

    private static void ShowEveryState(Window window)
    {
        List<Control> Controls() => [.. window.GetVisualDescendants().OfType<Control>()];

        int shown;
        do
        {
            var controls = Controls();
            shown = controls.Count;
            foreach (var control in controls) control.IsVisible = true;
            foreach (var comboBox in controls.OfType<ComboBox>()) comboBox.IsDropDownOpen = true;
            window.UpdateLayout();
        } while (Controls().Count > shown);

        foreach (var state in StyledStates)
        {
            foreach (var control in Controls()) ((IPseudoClasses)control.Classes).Set(state, true);
            Dispatcher.UIThread.RunJobs();
            foreach (var control in Controls()) ((IPseudoClasses)control.Classes).Set(state, false);
        }
    }

    private sealed class MissingResources : ResourceProvider
    {
        public SortedSet<string> Keys { get; } = [];

        public override bool HasResources => true;

        public override bool TryGetResource(object key, ThemeVariant? theme, out object? value)
        {
            value = null;
            if (key is string name && !Application.Current!.Styles.TryGetResource(key, theme, out _)) Keys.Add(name);
            return false;
        }
    }
}
