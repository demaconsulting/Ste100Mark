### Validation

![SelfTest Structure](SelfTestView.svg)

#### Purpose

`Validation` orchestrates the self-validation test suite. Its single responsibility is to run a
fixed set of internal tests that exercise the tool's own functionality, print a summary to the
provided `Context`, and optionally serialize the results to a file. It does not define the
tool's requirements; it verifies that the tool behaves correctly in the deployment environment.

#### Data Model

`Validation` holds no instance state. The class is `internal static`; all state is local to
`Run` and the private test methods. **MinimumNameWidth**: `int` constant (19) and
**MinimumValueWidth**: `int` constant (50) — the minimum widths of the name and value columns of
the information table.

#### Key Methods

**Run**: Entry point for the self-validation suite.

- *Parameters*: `Context context` — the output channel and results configuration.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: A summary has been printed; if `context.ResultsFile` was set, a results
  file has been written or an error has been recorded for an unsupported extension.

Calls `PrintValidationHeader`, constructs a `TestResults` object named
`"Ste100Mark Self-Validation"`, runs six self-check runners in this order (`RunVersionTest`,
`RunHelpTest`, `RunLintCleanFileTest`, `RunLintViolationFileTest`,
`RunLintJsonOutputTest`, and `RunLintFileAccessTest`), prints totals (using `WriteError` if any tests failed), and calls
`WriteResultsFile` if `context.ResultsFile` is set.

**Invocation contract of the runners**: `Program.Run` takes a `Context` and returns `void`; only
`Program.Main` takes the raw arguments and returns an exit code. Each runner therefore builds the
argument list of its scenario, creates its own `Context` with `Context.Create(args)` inside a
`using`, passes that context to `Program.Run`, and reads `Context.ExitCode` from it (the version,
help, clean-file, and violation-file runners; the JSON runner ignores the exit code) before the
context is disposed, which closes its log file. Every scenario passes `--silent` and `--log`, so
the output of the run goes to a log file in a `TemporaryDirectory` and not to the console of the
outer run, and the runner reads that log to check the content. The runners never call
`Program.Main`, so `HelpCommand` is not involved. The lint runners switch the current directory
to the temporary directory around the call and restore it in a `finally` block.

**PrintValidationHeader**: Writes the report heading and the information table.

- *Parameters*: `Context context` — the output channel and heading depth.
- *Returns*: `void`.

Writes a heading at `context.HeadingDepth`, then a two-column Markdown table of the tool
version, machine name, OS version, .NET runtime, and UTC time stamp. The name column is
`MinimumNameWidth` (19) characters wide and the value column `MinimumValueWidth` (50), or as wide
as the longest entry when one is longer. The header, the separator, and every row are padded to
these same computed widths, so all lines of the table have the same width.

**RunVersionTest**: Verifies that `--version` produces a version string. Expected outcome: the
self-check passes when the `ExitCode` of the test `Context` is `0` after `Program.Run` and the
captured log contains a
semantic-version-like string; it fails when the exit code is non-zero, the version
string is missing, or an exception occurs.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Creates a `TemporaryDirectory`, constructs a log path with `PathHelpers.SafePathCombine`,
creates a `Context` from `["--silent", "--log", logFile, "--version"]`, passes it to
`Program.Run`, reads the log, and
asserts the content matches a semver-like regex (`\b\d+\.\d+\.\d+`). Records pass or fail.
Any exception is caught by a broad `catch (Exception)` and recorded via `HandleTestException`.

**RunHelpTest**: Verifies that `--help` produces usage text. Expected outcome: the self-check
passes when the `ExitCode` of the test `Context` is `0` after `Program.Run` and the captured log
contains both `"Usage:"`
and `"Options:"`; it fails when the exit code is non-zero, either marker is
missing, or an exception occurs.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Creates a `TemporaryDirectory`, constructs a log path with `PathHelpers.SafePathCombine`,
creates a `Context` from `["--silent", "--log", logFile, "--help"]`, passes it to `Program.Run`,
reads the log, and
asserts the content contains both `"Usage:"` and `"Options:"`. Records pass or fail. Any
exception is caught by a broad `catch (Exception)` and recorded via `HandleTestException`.

**RunLintCleanFileTest**: Verifies that linting a clean Markdown file produces a zero exit
code. Expected outcome: the self-check passes when the linter returns exit code `0` for a
compliant Markdown file; it fails when the linter reports any non-zero exit code or an
exception occurs.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Creates a `TemporaryDirectory`, writes a short compliant Markdown file, temporarily switches
the current directory to the temp directory (so the linter's glob resolution finds the file by
its relative name), creates a `Context` from
`[relativeFile, "--silent", "--log", logFile]` (no `--validate`, so `Program.Run` reaches
`RunToolLogic` instead of `Validation.Run`), passes it to `Program.Run`, and asserts
`Context.ExitCode` is `0`. Records pass
or fail. Any exception is caught by a broad `catch (Exception)` and recorded via
`HandleTestException`.

**RunLintViolationFileTest**: Verifies that linting a Markdown file with multiple known
violations reports every expected rule code and returns a non-zero exit code. Expected outcome:
the self-check passes when the linter returns a non-zero exit code and the log contains all of
`STE100-4.1`, `STE100-8.1`, `STE100-4.2`, and `STE100-DICT`; it fails when the linter returns
exit code `0`, any expected rule code is missing, or an exception occurs.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Writes a Markdown file containing a too-long sentence, a semicolon, a contraction, and a
disallowed dictionary term ("utilize"), runs the linter the same way as
`RunLintCleanFileTest`, and asserts `Context.ExitCode` is non-zero and that the log content
contains `STE100-4.1`, `STE100-8.1`, `STE100-4.2`, and `STE100-DICT`. Records pass or fail. Any
exception is caught by a broad `catch (Exception)` and recorded via `HandleTestException`.

**RunLintJsonOutputTest**: Verifies that `--format json` produces valid, parseable JSON.
Expected outcome: the self-check passes when the captured log parses successfully as JSON; it
fails when the output is not valid JSON or an exception occurs.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Writes a Markdown file, creates a `Context` the same way as `RunLintCleanFileTest` with
`--format json` appended to the arguments and passes it to `Program.Run` (the exit code is not
checked),
reads the log content, and parses it with `System.Text.Json.JsonDocument.Parse`. A
`JsonException` on a parse failure is caught by the broad `catch (Exception)` and recorded via
`HandleTestException` like any other test failure.

**RunLintFileAccessTest**: Verifies that `--file-access within` refuses a file that the configuration
names outside the allowed roots. Expected outcome: the self-check passes when the run exits with 1 and the log names
the refused file; it fails when the exit code is another value, the log does not name the file, or an exception occurs.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Creates a temporary folder with a working folder `work` and a valid dictionary `outside.yaml` beside it. The
working folder holds a compliant Markdown file and a `.ste100mark.yaml` that names `../outside.yaml` as the
dictionary file. It switches the current directory to `work`, so the only default root is the working folder, and
creates a `Context` with `--file-access within`, `--silent`, and `--log`, passes it to `Program.Run`, and reads
`Context.ExitCode` and the log. The exit code must be 1 and the log must contain `outside.yaml`.

**WriteResultsFile**: Serializes `testResults` to `context.ResultsFile`.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Determines the format from the file extension: `.trx` uses `TrxSerializer.Serialize`; `.xml`
uses `JUnitSerializer.Serialize`. Any other extension calls `context.WriteError` with a
descriptive message and returns without writing. Before writing, it calls
`PathHelpers.CreateParentDirectory` so the folder of the results file is created when it does
not exist. Folder-creation and file-write exceptions are caught by a broad
`catch (Exception)` and reported via `context.WriteError`.

**CreateTestResult**: Creates a `TestResult` pre-populated with class and code-base metadata.

- *Parameters*: `string testName`.
- *Returns*: `DemaConsulting.TestResults.TestResult` with `ClassName = "Validation"` and
  `CodeBase = "Ste100Mark"`.

**FinalizeTestResult**: Sets elapsed duration and appends the result to the collection.

- *Parameters*: `DemaConsulting.TestResults.TestResult test`, `DateTime startTime`,
  `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

**HandleTestException**: Records a test failure from a caught exception.

- *Parameters*: `DemaConsulting.TestResults.TestResult test`, `Context context`,
  `string testName`, `Exception ex`.
- *Returns*: `void`.

Sets `test.Outcome` to `Failed`, records `ex.Message` as `test.ErrorMessage`, and calls
`context.WriteError` with a failure message.

**TemporaryDirectory** (nested class): Manages a temporary directory for test execution.
Implements `IDisposable`. The constructor calls `Directory.CreateDirectory` and wraps
`IOException`, `UnauthorizedAccessException`, and `ArgumentException` in
`InvalidOperationException`. `Dispose` attempts best-effort deletion of the directory tree;
`IOException` and `UnauthorizedAccessException` during cleanup are silently ignored.

#### Error Handling

`Run` throws `ArgumentNullException` if `context` is null. Each test runner wraps its body in
a broad `catch (Exception)` to ensure test-suite robustness: any unexpected exception is
recorded as a test failure via `HandleTestException` and execution continues with the next test.
`WriteResultsFile` catches file-write exceptions and reports them via `context.WriteError`.

An unsupported `context.ResultsFile` extension is treated as a user error: `WriteError` is
called with a descriptive message
(e.g., `"Error: Unsupported results file format '.json'. Use .trx or .xml extension."`) and
the method returns without writing a file, causing `context.ExitCode` to return 1.

#### Dependencies

- **Context** — output channel for header lines, test result lines, and summary totals, and the
  `Context.Create` factory that builds the context of each self-check run.
- **Program** — `Program.Run(Context)` is called within each test runner to exercise the tool.
- **PathHelpers** — `SafePathCombine` constructs log file paths inside temporary directories;
  `CreateParentDirectory` creates the folder of the results file.
- **DemaConsulting.TestResults** — `TestResults`, `TestResult`, and `TestOutcome` types for
  accumulating and representing self-validation results.
- **DemaConsulting.TestResults.IO** — `TrxSerializer` and `JUnitSerializer` for serializing
  results to `.trx` and `.xml` files.

#### Callers

- **Program** — calls `Validation.Run(context)` when the `--validate` flag is set.
