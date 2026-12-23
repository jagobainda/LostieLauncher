# Desktop build and validation

Run commands from `desktop/`. [global.json](../global.json) pins the .NET 11
SDK (`rollForward: latestFeature`, also read by [CI](../../.github/workflows/ci.yml))
and selects the Microsoft.Testing.Platform runner. [nuget.config](../nuget.config)
restricts NuGet package resolution to `nuget.org` via package source mapping.

## Full CI gates

```powershell
dotnet restore LostieLauncher.slnx
dotnet format LostieLauncher.slnx --verify-no-changes --verbosity diagnostic
dotnet build LostieLauncher.slnx --no-restore --configuration Release
dotnet test LostieLauncher.slnx --no-build --configuration Release --verbosity normal
dotnet list LostieLauncher.slnx package --vulnerable --include-transitive --format json --output-version 1
```

- Avalonia sends anonymous build telemetry. This repository turns it off: set
  the `AVALONIA_TELEMETRY_OPTOUT` environment variable to `1` before building,
  as the CI jobs do.
- Formatting is a separate gate. To fix formatting, run
  `dotnet format LostieLauncher.slnx`, then repeat verification.
- The NuGet command produces a report; success of the command alone does not
  prove the absence of vulnerabilities. Both [CI](../../.github/workflows/ci.yml)
  and [the weekly vulnerability scan](../../.github/workflows/desktop-vulnerability-scan.yml)
  run [scripts/check-vulnerable-packages.ps1](../scripts/check-vulnerable-packages.ps1),
  which parses the JSON and fails if a top-level or transitive package contains
  vulnerability entries. Inspect both.
- Repository policy treats warnings as failures. The test project sets
  `TreatWarningsAsErrors`; the app's `.editorconfig` escalates `IDE0005`.
  Do not assume every compiler warning in the app is automatically an error.
- Running tests from the repository root misses the test-runner configuration
  and can select the unsupported VSTest path. Preserve `desktop/global.json`
  in this folder.

## Release boundary

`scripts/build-release.ps1` is the maintainer's packaging path, writing
`desktop/publish/` and `desktop/releases/`. Feature and fix work must not
change `VersionPrefix` or `VersionSuffix` in `LostieLauncher.csproj` or README
version badges.
