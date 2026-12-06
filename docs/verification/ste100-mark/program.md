## Program

### Verification Approach

`Program` is verified with unit tests defined in `ProgramTests.cs`. Because `Program` directly
instantiates `Context` from real arguments and calls `Validation.Run` when needed, no mocking
is required. Tests pass controlled argument arrays and assert on captured console output and
exit codes.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All unit tests pass with zero failures.
- Exit code 0 is returned for all valid flag combinations.
- Exit code 1 is returned when invalid arguments are supplied to `Program.Main`.
- Exit code 1 and one `Error:` line on stderr are returned by `Program.Main` for an invalid
  argument and for a log file that cannot be opened.
- Argument, operation, file-system, bad-data, and YAML parse exceptions are classed as expected
  errors; other exceptions are not.
- `Program.Version` returns a non-empty, non-null string.
- `--list-rules` displays the rule catalog as a single parseable JSON document with no banner
  text, and exits with code 0.
- `Program.Main` answers the `help` command before the options are parsed, and the usage
  information ends with the pointer to the help command.

### Test Scenarios

**Program_Run_WithVersionFlag_DisplaysVersionOnly**: `Program.Run` is called with a context
created from `["--version"]`; the output contains the version string, "Copyright" does not
appear, the banner prefix does not appear, and exit code is 0, confirming version-only output
with no banner. This scenario is tested by `Program_Run_WithVersionFlag_DisplaysVersionOnly`.

**Program_Run_WithListRulesFlag_DisplaysRuleCatalogOnly**: `Program.Run` is called with a context
created from `["--list-rules"]`; the output parses as a JSON array containing every expected
rule code (including `STE100-4.1` and `STE100-DICT`), "Copyright" does not appear, the banner
prefix does not appear, and exit code is 0, confirming rule-catalog-only output with no banner,
dispatched at the same priority position as `--version` and before the main lint path. This
scenario is tested by `Program_Run_WithListRulesFlag_DisplaysRuleCatalogOnly`.

**Program_Run_WithHelpFlag_DisplaysUsageInformation**: `Program.Run` is called with a context
from `["--help"]`; because version dispatch did not trigger, the banner is printed before help
text, and the output contains "Usage:", "Options:", `--version`, `--help`, `--config`,
`--format`, `--strict`, `--allow-empty`, `--list-rules`, `globs`, and the `help [topic]` usage
line, and ends with the pointer to the help command. Exit code is 0. This scenario is tested by
`Program_Run_WithHelpFlag_DisplaysUsageInformation`.

**Program_Main_WithHelpVerb_PrintsHelpIndex**: `Program.Main` is invoked with `["help"]`, which
is not an option; the captured console output contains the help topic index (the
`Help topics (ste100mark help <topic>):` header and an id and description row for every root topic) and no
banner, and
the exit code is 0, confirming the help command is answered before the options are parsed. This
scenario is tested by `Program_Main_WithHelpVerb_PrintsHelpIndex`.

**Program_Run_WithValidateFlag_RunsValidation**: `Program.Run` is called with a context from
`["--validate"]`; because version and help dispatch did not trigger, the banner is printed and the
output contains "Total Tests:" with exit code 0, confirming self-validation runs before the main
lint path. This scenario is tested by `Program_Run_WithValidateFlag_RunsValidation`.

**Program_Run_NoArguments_DisplaysDefaultBehavior**: `Program.Run` is called with a context from
`Context.Create([])` while the current directory is an isolated working directory containing one
compliant Markdown file; the output contains the tool name and copyright notice and exit code is
0, confirming the default dispatch path reaches the main lint tool logic after banner printing
and that the default `**/*.md` file selection genuinely matches and cleanly lints that file. This
scenario is tested by `Program_Run_NoArguments_DisplaysDefaultBehavior`.

**Program_Version_ReturnsNonEmptyString**: The `Program.Version` static property is read; the
returned string is non-empty and non-null, confirming the version is resolvable from the
assembly attributes. This scenario is tested by `Program_Version_ReturnsNonEmptyString`.

**Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode**: `Program.Main` is invoked with
`["--invalid-argument"]`; the exit code is 1, confirming that invalid arguments are caught and
handled without re-throwing. This scenario is tested by
`Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode`.

**Program_IsExpectedError_ExpectedFailure_ReturnsTrue**: `Program.IsExpectedError` is called
with an `ArgumentException`, `InvalidOperationException`, `IOException`,
`FileNotFoundException`, `DirectoryNotFoundException`, `UnauthorizedAccessException`,
`FormatException`, `InvalidDataException`, and YamlDotNet's `YamlException`; it returns true for
each. This verifies only the classification: these types take the expected-error catch of
`Program.Main`, whose report and exit code are verified end to end by the two `Program_Main_*`
error scenarios. This scenario is tested by
`Program_IsExpectedError_ExpectedFailure_ReturnsTrue`.

**Program_IsExpectedError_UnexpectedFailure_ReturnsFalse**: `Program.IsExpectedError` is
called with a `NullReferenceException`; it returns false, so the failure is not classed as
expected and stays on the unexpected-error path. This scenario is tested by
`Program_IsExpectedError_UnexpectedFailure_ReturnsFalse`.

**Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne**: `Program.Main` is invoked
with a `--log` path whose folder name is taken by an existing file; standard error holds one
line that starts with `Error: Failed to open log file` and the exit code is 1, confirming a
file failure goes through the expected-error catch of `Main`. This scenario is tested by
`Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne`.

**Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName**: `Program.Main` is invoked
with `["--invalid-argument"]`; the exit code is 1 and standard error is exactly
`Error: Unsupported argument '--invalid-argument'`, with no `(Parameter 'args')` suffix. This
scenario is tested by `Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName`.

**Program_Run_WithShortVersionFlag_DisplaysVersion**: `Program.Run` is called with a context
from `["-v"]`; the output contains the version string and exit code is 0. This scenario is
tested by `Program_Run_WithShortVersionFlag_DisplaysVersion`.

**Program_Run_WithShortHelpFlag_DisplaysUsage**: `Program.Run` is called with a context from
`["-h"]`; the output contains "Usage:" and "Options:" and exit code is 0. This scenario is
tested by `Program_Run_WithShortHelpFlag_DisplaysUsage`.

**Program_Run_WithQuestionMarkFlag_DisplaysUsage**: `Program.Run` is called with a context from
`["-?"]`; the output contains "Usage:" and "Options:" and exit code is 0. This scenario is
tested by `Program_Run_WithQuestionMarkFlag_DisplaysUsage`.

**Banner Suppression in JSON Lint Mode**: `Program.Run` suppresses the banner only when the main
lint path runs with `context.Format == OutputFormat.Json` and neither help nor validation is
selected, so stdout stays a single parseable JSON document. No existing `ProgramTests.cs` test
currently covers this precedence rule directly.

**Dispatch Precedence Between Version, ListRules, Help, Validate, and Lint**: `Program.Run`
evaluates version
first, then `--list-rules`, then banner suppression/printing, then help, then validation, and
finally main lint logic.
Existing tests cover the version path (`Program_Run_WithVersionFlag_DisplaysVersionOnly`,
`Program_Run_WithShortVersionFlag_DisplaysVersion`), the list-rules path
(`Program_Run_WithListRulesFlag_DisplaysRuleCatalogOnly`), help paths
(`Program_Run_WithHelpFlag_DisplaysUsageInformation`, `Program_Run_WithShortHelpFlag_DisplaysUsage`,
`Program_Run_WithQuestionMarkFlag_DisplaysUsage`), validation path
(`Program_Run_WithValidateFlag_RunsValidation`), and default lint-path entry
(`Program_Run_NoArguments_DisplaysDefaultBehavior`), but no current test exercises combined-flag
precedence such as `--help --format json` or `--validate --format json`.
