# Desktop testing

Apply the [shared testing rules](../../.agents/testing.md).
Tests live in [LostieLauncher.Tests/](../LostieLauncher.Tests/), mirroring app
folders, normally one `<Type>Tests.cs` per type. The stack is xUnit v3,
NSubstitute and Shouldly; package versions live in the test project file.

## Avalonia boundary

- Tests that require the `Application`, its resources, windows, views or the UI
  thread use `[Collection(AvaloniaCollection.Name)]` and the shared
  [AvaloniaApplicationFixture](../LostieLauncher.Tests/Helpers/AvaloniaApplicationFixture.cs).
  It starts one Avalonia headless session for the test assembly with the real
  `App`, so `avares://` resources resolve.
- Instantiate windows, load view XAML and press keys only through that fixture,
  inside `fixture.Dispatch(...)`, and close every window the test opens.
- Do not create another `Application` or headless session, and do not use
  `Avalonia.Headless.XUnit`. The fixture implements `IAsyncDisposable`, not
  `IDisposable`, so `dotnet test` exits.
- The `Application` is shared: a test that changes themes or resources leaves
  them as it found them or does not depend on them.
- A test that changes the theme, also through `SettingsViewModel`, runs inside
  `fixture.Dispatch(...)`: the change reaches controls owned by the UI thread.
- The order of the test classes depends on the path of the test assembly, so it
  differs between machines. A test cannot rely on another one having run before.
- `ViewThemeTests` finds the types in `Views/` by reflection, so a new window,
  view or component is covered without listing it. It needs a constructor
  without parameters. If a style uses a theme key only in a new pseudo-class,
  add that pseudo-class to its `StyledStates`.
- Async ViewModel tests await commands (`ExecuteAsync`) and lifecycle tasks
  (`RefreshAsync()`, `LibraryLoadedTask`, or a `TaskCompletionSource`), and
  dispose ViewModels with background loops (such as `HomeViewModel`) via
  `IAsyncDisposable`.

## Test shape

- Names follow `Method_Scenario_ExpectedResult`.
- Use readonly NSubstitute fields and a `CreateSut()` factory.
- Separate arrange, act and assert with blank lines, without comments.
- Assert with Shouldly, verify calls with `Received(1)` / `DidNotReceive()`.
- Use `[Theory]` / `[InlineData]` for parallel cases.

## Existing helpers

| Helper in `Helpers/` | Purpose |
| --- | --- |
| `FakeHttpMessageHandler` | HTTP responses and request inspection |
| `HttpClientFactoryStub` | named clients |
| `PropertyChangedRecorder` | state notification assertions |
| `SynchronousUiDispatcher` | `IUiDispatcher` that runs the work inline |
| `TempDirectoryFixture` | isolated filesystem tests |
| `TestData` | shared fixtures (`AppSettings`, `Game`, `LocalGame`, `SettingsViewModel`, `SpecialVersionConfigText`, `ZipWithSingleEntry`) |
| `TestProcess` | short-lived child process for process-tracking tests |
| `AvaloniaApplicationFixture` | shared Avalonia headless `Application` and UI thread |
| `ThemedWindow` | window that hosts a control with a given theme |

`GlobalUsings.cs` already imports the test frameworks, helpers and common BCL
namespaces. Do not re-add unused imports: `IDE0005` is an error.

The test project treats warnings as errors and currently suppresses only
`xUnit1031` and `xUnit1051`. Do not add suppressions to make tests compile.
Run tests with the commands in [build-and-validation.md](build-and-validation.md).
