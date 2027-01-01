## SelfTest

![SelfTest Structure](SelfTestView.svg)

### Overview

The `SelfTest` subsystem provides the self-validation framework for the Ste100Mark.
It is invoked when the user passes `--validate` on the command line. The subsystem runs a
built-in suite of tests that exercise the tool's own capabilities, prints a pass/fail summary,
and optionally writes the results to a TRX or JUnit XML file for CI/CD integration. The
`SelfTest` subsystem contains one unit: `Validation`.

### Interfaces

**Validation.Run**: Runs all self-validation tests, prints a summary, and optionally writes a
results file.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Accepts a `Context` argument. Prints a Markdown-formatted heading (depth
  controlled by `context.HeadingDepth`) and a table of environment metadata, executes the six
  test runners in this order (`RunVersionTest`, `RunHelpTest`, `RunLintCleanFileTest`,
  `RunLintViolationFileTest`, `RunLintJsonOutputTest`, and `RunLintFileAccessTest`), prints aggregate totals
  (`Total Tests:`, `Passed:`, `Failed:`), and writes a results file if `context.ResultsFile` is
  set. Calls
  `context.WriteError` for each failed test and for unsupported results file extensions,
  causing `context.ExitCode` to return 1.
- *Constraints*: Throws `ArgumentNullException` if `context` is null. Each test runner wraps
  its execution in a broad `catch (Exception)` handler so that one test failure does not prevent
  remaining tests from running.

### Design

The `SelfTest` subsystem contains only the `Validation` unit. When `Program.Run` detects the
`--validate` flag, it calls `Validation.Run(context)`. The flow within `Validation.Run` is:

1. `PrintValidationHeader` writes a Markdown heading and a table containing tool version,
   machine name, OS description, .NET runtime description, and timestamp.
2. A `DemaConsulting.TestResults.TestResults` object is constructed to accumulate results.
3. Each test runner runs in the order below, creates a `TemporaryDirectory`, and constructs
   a log file path via `PathHelpers.SafePathCombine`. It creates its own `Context` from
   controlled arguments (always `--silent` and `--log`, so the output goes to the log file),
   passes that context to `Program.Run`, reads `Context.ExitCode` where the scenario needs it,
   reads the log, and asserts the expected content is present. `Program.Run` takes a `Context` and
   returns `void`; the runners never call `Program.Main`. Pass or fail is recorded; any
   exception is caught and recorded via `HandleTestException` so execution continues with the
   next test. The runners are:
   1. `RunVersionTest` (`Ste100Mark_VersionDisplay`): `--version`; the exit code is 0 and the
      log holds a version string.
   2. `RunHelpTest` (`Ste100Mark_HelpDisplay`): `--help`; the exit code is 0 and the log holds
      `Usage:` and `Options:`.
   3. `RunLintCleanFileTest` (`Ste100Mark_LintCleanFileNoDiagnostics`): lints a short compliant
      Markdown file; the exit code is 0.
   4. `RunLintViolationFileTest` (`Ste100Mark_LintViolationFileDetectsIssues`): lints a file
      with a long sentence, a semicolon, a contraction, and a disallowed word; the exit code is
      not 0 and the log holds `STE100-4.1`, `STE100-8.1`, `STE100-4.2`, and `STE100-DICT`.
   5. `RunLintJsonOutputTest` (`Ste100Mark_LintJsonOutputIsValidJson`): lints a file with
      `--format json`; the log parses as one JSON document.
   6. `RunLintFileAccessTest` (`Ste100Mark_LintFileAccessRefusesOutsideRoot`): lints with
      `--file-access within` a project whose configuration names a dictionary outside the working
      folder; the exit code is 1 and the log names the refused file.

   The four lint runners switch the current directory to the temporary directory (or to its working folder) and restore
   it afterward, so the glob is a relative file name.
4. Totals are printed; `WriteError` is used for the failed count if any tests failed.
5. If `context.ResultsFile` is set, `WriteResultsFile` serializes the results. An unsupported
   file extension causes `WriteError` to be called and no file is written.

The `TemporaryDirectory` nested class manages temporary directory creation and deletion. Its
constructor wraps `IOException`, `UnauthorizedAccessException`, and `ArgumentException` in
`InvalidOperationException`. Its `Dispose` method attempts best-effort deletion; `IOException`
and `UnauthorizedAccessException` during cleanup are silently ignored.
