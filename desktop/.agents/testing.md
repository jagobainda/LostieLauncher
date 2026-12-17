# Desktop testing

Apply the [shared testing rules](../../.agents/testing.md).
Tests live in [LostieLauncher.Tests/](../LostieLauncher.Tests/), mirroring app
folders, normally one `<Type>Tests.cs` per type. The stack is xUnit v3,
NSubstitute and Shouldly; package versions live in the test project file.

## WPF boundary

- Do not instantiate windows, load view XAML or pump a real dispatcher.
- Tests that require `Application.Current.Resources` use
  `[Collection(WpfCollection.Name)]` and the existing
  [WpfApplicationFixture](../LostieLauncher.Tests/Helpers/WpfApplicationFixture.cs).
  It creates the shared `Application` and configures resource assembly lookup.
  Theme resource dictionaries are an existing supported use; a blanket ban on
  all XAML loading would contradict these tests.
- Do not create another `Application` in an individual test.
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
| `WpfApplicationFixture` | shared Application and resource lookup |

`GlobalUsings.cs` already imports the test frameworks, helpers and common BCL
namespaces. Do not re-add unused imports: `IDE0005` is an error.

The test project treats warnings as errors and currently suppresses only
`xUnit1031` and `xUnit1051`. Do not add suppressions to make tests compile.
Run tests with the commands in [build-and-validation.md](build-and-validation.md).
