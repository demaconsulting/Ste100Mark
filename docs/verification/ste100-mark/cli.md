## Cli

### Verification Approach

The `Cli` subsystem is verified by integration tests defined in `CliSubsystemTests.cs`, plus
selected lint-flow unit tests in `LinterTests.cs` (in the Ste100MarkCore test project, run through a
test host, `LintRunHost`, that parses the same options as `Context` and runs the lint over the public
API of the library the way `Program.RunToolLogic` does) for behaviors whose externally visible effect is
produced only when the parsed CLI state reaches the lint orchestration. The test host is test code and
not a member of the library; that the real tool agrees with the library is verified by the parity
scenarios in the `Program` and Ste100Mark system verification. Each integration test
exercises `Context.Create` and `Program.Run` together, treating the pair as the observable
subsystem interface. Tests pass controlled argument arrays and assert on captured console output,
file-system side-effects, parsed context state, and exit codes. `Validation` (part of the
`SelfTest` subsystem) executes its real logic in scenarios that exercise the `--validate` path; no
mocking is applied at any level.

The help command is verified through `HelpCommand.Create`, which writes to in-memory writers, with
the real catalog that the tool ships: the library cards, the tool cards, and the overlays composed.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All listed CLI integration and lint-flow tests pass with zero failures.
- Each supported CLI flag and alias produces its documented externally visible behavior.
- Errors are routed to stderr, while normal output routing remains on stdout unless `--silent` is
  active.
- Exit codes are 0 for successful flows and non-zero for rejected arguments, reported errors, and
  strict-mode lint failures.
- The `help` command prints a requested topic from the composed help cards of the library and the tool.

### Test Scenarios

**CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits**: Arguments `[`"`--version`"`]`
are passed through `Context.Create` and `Program.Run`; standard output contains the version
string and exit code is 0. This scenario verifies `Ste100Mark-Cli-ArgumentParsing`,
`Ste100Mark-Cli-Version`, and `Ste100Mark-Cli-ExitCode`.

**CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag**: Arguments
`[`"`-v`"`]` are passed through `Context.Create` and `Program.Run`; standard output contains the
version string and exit code is 0. This scenario verifies `Ste100Mark-Cli-Version`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits**: Arguments `[`"`--help`"`]` are
passed through `Context.Create` and `Program.Run`; standard output contains help text and exit
code is 0. This scenario verifies `Ste100Mark-Cli-ArgumentParsing`, `Ste100Mark-Cli-Help`, and
`Ste100Mark-Cli-ExitCode`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag**: Arguments
`[`"`-?`"`]` are passed; standard output contains help text and exit code is 0. This scenario
verifies `Ste100Mark-Cli-Help`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag**: Arguments
`[`"`-h`"`]` are passed; standard output contains help text and exit code is 0. This scenario
verifies `Ste100Mark-Cli-Help`.

**CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits**: Arguments
`[`"`--validate`"`]` are passed; standard output contains `"Total Tests:"` and exit code is 0.
This scenario verifies `Ste100Mark-Cli-ArgumentParsing`, `Ste100Mark-Cli-Validate`, and
`Ste100Mark-Cli-ExitCode`.

**CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput**: Arguments
`[`"`--version`"`,`"`--silent`"`]` are passed; standard output and standard error are empty and
exit code is 0, confirming `--silent` suppresses console output. This scenario verifies
`Ste100Mark-Cli-ArgumentParsing`, `Ste100Mark-Cli-OutputChannels`, and `Ste100Mark-Cli-Silent`.

**CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile**: Arguments
`[`"`--validate`"`,`"`--silent`"`,`"`--results`"`,`"`<tmp>.trx`"`]` are passed; a results file
is created at the specified path and exit code is 0. This scenario verifies
`Ste100Mark-Cli-ArgumentParsing` and `Ste100Mark-Cli-Results`.

**CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile**: Arguments
`[`"`--validate`"`,`"`--silent`"`,`"`--result`"`,`"`<tmp>.trx`"`]` are passed; a results file is
created at the specified path and exit code is 0. This scenario verifies
`Ste100Mark-Cli-ResultAlias`.

**CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth**: Arguments
`[`"`--validate`"`,`"`--silent`"`,`"`--depth`"`,`"`2`"`,`"`--log`"`,`"`<tmp>.log`"`]` are
passed; `Context.HeadingDepth` is 2, the log contains a level-2 heading, and exit code is 0.
This scenario verifies `Ste100Mark-Cli-ArgumentParsing` and `Ste100Mark-Cli-Depth`.

**CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile**: Arguments
`[`"`--version`"`,`"`--log`"`,`"`<tmp>.log`"`]` are passed; a log file is created at the
specified path and contains version output. This scenario verifies `Ste100Mark-Cli-ArgumentParsing`
and `Ste100Mark-Cli-Log`.

**CliSubsystem_ConfigFlow_ContextAndProgram_AcceptsExplicitConfigPath**: Arguments
`[`"`--config`"`,`"`custom.ste100mark.yaml`"`]` are parsed through `Context.Create`; the explicit
configuration path is preserved in `Context.ConfigFile`. This scenario verifies
`Ste100Mark-Cli-ArgumentParsing` and `Ste100Mark-Cli-Config`.

**CliSubsystem_FormatFlow_ContextAndProgram_SelectsJsonOutputAndSuppressesBanner**: Arguments
`[`"`<tmp>.md`"`,`"`--format`"`,`"`json`"`]` are passed through `Context.Create` and
`Program.Run`; `Context.Format` is JSON, stdout begins with a JSON document, the normal banner is
suppressed, and exit code is 0. This scenario verifies `Ste100Mark-Cli-ArgumentParsing` and
`Ste100Mark-Cli-Format`.

**CliSubsystem_DetailedFormatFlow_ContextAndProgram_SuppressesBannerAndWritesDetailedJson**:
A temporary project with one dictionary entry and one finding is linted through `Context.Create`
and `Program.Run` with `--format json-detailed --context-lines 1`; `Context.Format` is the
detailed format, the banner is suppressed, and stdout is one JSON document whose `schema` is
`ste100mark-detailed/1` and whose `contextLines` is 1. This scenario verifies
`Ste100Mark-Cli-FormatJsonDetailed` and `Ste100Mark-Cli-ContextLines`.

**CliSubsystem_StrictFlow_ContextAndProgram_ParsesStrictFlag**: Arguments `[`"`--strict`"`]` are
parsed through `Context.Create`; `Context.Strict` is true. This scenario verifies
`Ste100Mark-Cli-ArgumentParsing` and `Ste100Mark-Cli-Strict`.

**CliSubsystem_AllowEmptyFlow_ContextAndProgram_ParsesAllowEmptyFlag**: Arguments
`[`"`--allow-empty`"`]` are parsed through `Context.Create`; `Context.AllowEmpty` is true. This
scenario verifies `Ste100Mark-Cli-ArgumentParsing` and `Ste100Mark-Cli-AllowEmpty`.

**CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr**: A `Context` is created with no
arguments and `WriteError` is called with a known message; standard error receives the message and
`ExitCode` becomes 1. This scenario verifies `Ste100Mark-Cli-OutputChannels`,
`Ste100Mark-Cli-ErrorOutput`, and `Ste100Mark-Cli-ExitCode`.

**CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero**: Arguments
`[`"`--unknown-flag`"`]` are passed directly to `Program.Main`; exit code is 1 and standard error
contains an error message including the unknown flag. This scenario verifies
`Ste100Mark-Cli-ErrorOutput`, `Ste100Mark-Cli-InvalidArgs`, and `Ste100Mark-Cli-ExitCode`.

**Run_MissingExplicitConfigFile_ReportsErrorWithoutThrowing**: The lint is run through the test host with a
context created from `[`"`--config`"`,`"`missing.yaml`"`,`"`--silent`"`]`; the call does not
throw, and `ExitCode` becomes 1 for the missing explicit configuration file, which the library reports
as a `LintConfigurationException` and the host writes as an error. This scenario
verifies `Ste100Mark-Cli-Config`.

**Run_WarnOnlyFinding_WithoutStrict_ProducesSuccessExitCode**: The lint is run through the test host with a
warn-only Markdown file and no `--strict` flag; exit code remains 0. This scenario verifies
`Ste100Mark-Cli-Strict`.

**Run_WarnOnlyFinding_WithStrict_ProducesFailureExitCode**: The lint is run through the test host with the same
warn-only Markdown file and `--strict`; exit code becomes 1 without requiring an error-severity
finding. This scenario verifies `Ste100Mark-Cli-Strict` and `Ste100Mark-Cli-ExitCode`.

**Run_NoFilesMatchViaGlobs_ProducesNoFilesMatchedExitCode**: The lint is run through the test host with a
positional glob matching zero files and no `--allow-empty` flag; `ExitCode` becomes
`Context.NoFilesMatchedExitCode` (2). This scenario verifies `Ste100Mark-Cli-ExitCode`.

**Run_NoFilesMatchWithAllowEmpty_ProducesSuccessExitCode**: The lint is run through the test host with the same
zero-match glob plus `--allow-empty`; `ExitCode` becomes 0. This scenario verifies
`Ste100Mark-Cli-AllowEmpty` and `Ste100Mark-Cli-ExitCode`.

**Ste100Mark_LintWithNoMatchingFilesAndAllowEmpty_ReturnsZeroExitCode**: The published CLI is run
against a zero-match glob with `--allow-empty`; exit code is 0. This scenario verifies
`Ste100Mark-Cli-AllowEmpty`.

**CliSubsystem_ListRulesFlow_ContextAndProgram_ParsesListRulesFlag**: Arguments
`[`"`--list-rules`"`]` are parsed through `Context.Create`; `Context.ListRules` is true. This
scenario verifies `Ste100Mark-Cli-ArgumentParsing` and `Ste100Mark-Cli-ListRules`.

**Ste100Mark_ListRulesFlag_Provided_OutputsRuleCatalogJson**: The published CLI is run with
`--list-rules` and no other arguments in an empty working directory containing no Markdown
files; exit code is 0 and stdout parses as a JSON array containing every expected rule code.
This scenario verifies `Ste100Mark-Cli-ListRules`.

**CliSubsystem_HelpCommand_TopicRequested_PrintsTopic**: Arguments `["help", "command-line"]` are
offered to `HelpCommand.TryRun`, which answers with the command-line topic and exit code 0. This
scenario is tested by `CliSubsystem_HelpCommand_TopicRequested_PrintsTopic`.

**CliSubsystem_FileAccessFlow_ContextAndProgram_ConfinesConfiguredFiles**: Arguments
`clean.md --file-access within --silent --log <file>` are parsed through `Context.Create` in a working folder whose
configuration names a dictionary in a sibling folder; `Context.FileAccess.Mode` is `within`, `Program.Run` fails with
`ExitCode` 1, and the log names the refused dictionary. This scenario verifies `Ste100Mark-Cli-FileAccess`.

**CliSubsystem_AllowRootFlow_ContextAndProgram_AllowsTheNamedFolder**: The same project is run with
`--allow-root .` and `--allow-root ../outside`; the roots are recorded in order, the mode is `within`, and the run
succeeds with `ExitCode` 0. This scenario verifies `Ste100Mark-Cli-FileAccess`.
