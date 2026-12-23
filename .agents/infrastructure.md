# Shared infrastructure

- [CI](../.github/workflows/ci.yml) has three desktop jobs on `windows-latest`
  and four Android jobs on `ubuntu-latest`. Each job sets its platform's working
  directory. New jobs use the same convention and a platform-prefixed name.
- Keep build and test commands in each platform's `build-and-validation.md`
  synchronized with CI. A formatting apply command is not the verification gate.
- [Dependabot](../.github/dependabot.yml) scans NuGet in `/desktop`, Gradle in
  `/android` and GitHub Actions in `/`. Add an ecosystem without repointing
  another one. Velopack is explicitly excluded and maintained manually. The
  Avalonia packages must share one version, so their updates stay grouped.
- [Desktop vulnerability scan](../.github/workflows/desktop-vulnerability-scan.yml)
  runs the desktop NuGet vulnerability check weekly and on manual dispatch,
  reusing [check-vulnerable-packages.ps1](../desktop/scripts/check-vulnerable-packages.ps1)
  with [CI](../.github/workflows/ci.yml).
- [Dependency submission](../.github/workflows/dependency-submission.yml)
  sends the resolved Android Gradle graph to GitHub on every push to
  `development` and on manual runs, so Dependabot alerts and security updates
  also cover transitive Gradle dependencies. Alerts, security updates, secret
  scanning and push protection are repository settings, not files.
- [CODEOWNERS](../.github/CODEOWNERS) covers project files, Gradle build files,
  the version catalogue and workflows. Preserve pattern scope when moving files.
- Root [.editorconfig](../.editorconfig) defines the baseline and `root = true`.
  Platform files inherit it and hold language-specific rules without `root`.
- [.gitattributes](../.gitattributes) enforces LF for `gradlew` and shell scripts,
  CRLF for Windows scripts, and binary treatment for packaged assets. It also
  makes GitHub Linguist count the handwritten Markdown, desktop `.axaml` and
  Android XML, which it leaves out by default. Preserve it.
- Run .NET commands from `desktop/` and Gradle commands from `android/`.
  `desktop/global.json` pins the .NET 11 SDK (`rollForward: latestFeature`,
  also read by CI) and selects the test runner. `desktop/nuget.config` maps all
  NuGet packages exclusively to `nuget.org`.
  The Android wrapper and build configuration live under `android/`.
