# Mandatory rule: no comments in code

Never write a single comment in source code: no `//`, `/* */`, XML doc `///`,
KDoc `/** */`, `<!-- -->` in XAML, Android XML resources or MSBuild files, or
`#` in PowerShell, YAML, TOML, properties or ignore files. This includes tests,
build files, configuration and scripts.

- If a comment would excuse or explain confusing code, fix the code instead in
  the simplest way (rename, extract, simplify).
- If it would record a technical decision that is not obvious from the code,
  write it down where [documentation.md](documentation.md) places rationale: the
  platform `docs/` folder (for example
  [android/docs/ui-behavior.md](../android/docs/ui-behavior.md)), the root
  [README](../README.md) or [CONTRIBUTING.md](../CONTRIBUTING.md).
- Separate arrange, act and assert in tests with blank lines, not labels.
- When you change code that carries an existing comment, remove the comment.

Exceptions:

- [desktop/scripts/build-release.ps1](../desktop/scripts/build-release.ps1)
  keeps its comments. Do not add, remove or rewrite them unless asked.
- Generated or vendored files that are not edited by hand, such as
  `android/gradlew`, `android/gradlew.bat`, the Gradle wrapper files and
  `android/gradle/gradle-daemon-jvm.properties`.

Why: agents read comments instead of the code, trust them and stop reviewing
the code critically, so bugs that contradict a comment go unnoticed.
