# Desktop themes

Apply the [shared theme rules](../../.agents/localization-and-themes.md).

- [Themes/](../LostieLauncher/Themes/) holds one resource dictionary per theme.
  Keep identical color and brush key sets in all dictionaries.
- Add or rename a role across every theme. A brush that a theme lacks neither
  breaks the build nor throws: the control is painted without it.
  `ViewThemeTests` creates every type in `Views/` with every theme and fails
  with the missing keys.
- Reference brushes in XAML with `DynamicResource`, including reusable styles
  and components, so that a theme change repaints what is on screen.
- A new theme needs an `AppTheme` member, a complete dictionary, and an update
  to the product's theme list.
- `App` loads the default theme at startup. `SettingsViewModel.ApplyTheme` then
  replaces it with the chosen one, `avares://LostieLauncher/Themes/{theme}.axaml`,
  and goes back to the default if that file cannot be loaded. Keep enum names
  and filenames synchronized.
- `App.axaml` sets `RequestedThemeVariant`, so the light or dark mode of
  Windows does not change the controls that keep the Fluent look.
