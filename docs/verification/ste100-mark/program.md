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
- Exit code 0 is returned for a successful run: `--version`, `--help`, `-h`, `-?`, `--list-rules`,
  `--validate`, and a lint run of a clean file.
- The exit code of a lint run equals the numeric value of `LintResult.Outcome`: 0 for a passing
  run, 1 for a failing run (lint findings, or strict warnings), and 2 for an empty file selection
  when `--allow-empty` is not set.
- Exit code 1 is returned when invalid arguments are supplied to `Program.Main`.
- Exit code 1 and one `Error:` line on stderr are returned by `Program.Main` for an invalid
  argument and for a log file that cannot be opened.
- Exit code 1, one error message that names the cause, no stack trace, and no lint report are returned by
  `Program.Main` for a configuration file that does not exist and for a configuration file with an invalid value.
- Argument, operation, lint configuration, file-system, bad-data, and YAML parse exceptions are classed as expected
  errors; other exceptions are not.
- `Program.Version` returns a non-empty, non-null string.
- `--list-rules` displays the rule catalog as a single parseable JSON document with no banner
  text, and exits with code 0.
- `Program.Main` answers the `help` command before the options are parsed, and the usage
  information ends with the pointer to the help command.
- The report that the tool writes for a lint run equals the string that `DiagnosticReporter.Format` of the library
  returns for the same run, in the text (after the banner), JSON, and detailed JSON formats, compared as complete
  normalized text, and the exit code equals the numeric value
  of `LintResult.Outcome` for a passing run, a failing run, and an empty file selection.

### Test Scenarios

**Program_Run_WithVersionFlag_DisplaysVersionOnly**: `Program.Run` is called with a context
created from `["--version"]`; the output contains the version string, "Copyright" does not
appear, the banner prefix does not appear, and exit code is 0, confirming version-only output
with no banner. This scenario is tested by `Program_Run_WithVersionFlag_DisplaysVersionOnly`.

**Program_Run_WithListRulesFlag_DisplaysRuleCatalogOnly**: `Program.Run` is called with a context
created from `["--list-rules"]`; the output parses as a JSON array whose rule codes include
`STE100-4.1` and `STE100-DICT`, "Copyright" does not appear, the banner
prefix does not appear, and exit code is 0, confirming rule-catalog-only output with no banner,
dispatched at the same priority position as `--version` and before the main lint path. The
scenario checks only those two rule codes, not the complete catalog. This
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
with an `ArgumentException`, `InvalidOperationException`, the `LintConfigurationException` of the
library, `IOException`,
`FileNotFoundException`, `DirectoryNotFoundException`, `UnauthorizedAccessException`,
`FormatException`, `InvalidDataException`, and SharpYaml's `YamlException`; it returns true for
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

**Program_Main_WithInvalidConfiguration_ReportsErrorAndReturnsOne**: A project folder holds a clean
Markdown file, and `Program.Main` is invoked with that file and `--config` for a configuration that cannot be
used: a path that does not exist, and a file with the invalid value `default-mode: nonsense`. In each case the
exit code is 1, standard error holds the message of the configuration problem (it names the file, or the
value) with no stack trace, and standard output holds no lint report. This scenario, one case for each
problem, is tested by `Program_Main_WithInvalidConfiguration_ReportsErrorAndReturnsOne`.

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

**Program_Run_ReportFormats_EqualCoreDiagnosticReporterOutput**: A project folder holds a Markdown
file with findings. The test creates a `Linter` of the library for the folder, lints the file, and
formats the result with `DiagnosticReporter.Format` in the text, JSON, and detailed JSON formats, with
the same `--allow-empty` advice as the tool. It then calls `Program.Run` with the same file and the
matching `--format` value, and captures the standard output. In every format the complete normalized
standard output equals the library report: in the text format the tool writes the banner (two lines and a
blank line) before the report, which the comparison removes, and the two JSON formats have no banner. This
scenario, one case for each format, is tested by `Program_Run_ReportFormats_EqualCoreDiagnosticReporterOutput`.
The published tool is compared in the same way in the Ste100Mark system verification.

**Program_Run_ExitCode_EqualsLibraryOutcome**: A project folder holds a clean file and a failing
file. For a glob that selects the clean file, a glob that selects the failing file, and a glob
that selects no file, the test reads `LintResult.Outcome` of the library and then runs
`Program.Run` with the same glob. The outcomes are `Success`, `Failed`, and `NoFilesMatched`, and in each
case `Context.ExitCode` equals the numeric value of the outcome (0, 1, and 2). This scenario, one
case for each outcome, is tested by `Program_Run_ExitCode_EqualsLibraryOutcome`.

**Banner Suppression in JSON Lint Mode**: `Program.Run` suppresses the banner only when the main
lint path runs with a JSON format (`context.Format.IsJson()`, which is true for `json` and
`json-detailed`) and neither help nor validation is
selected, so stdout stays a single parseable JSON document. The JSON cases of
`Program_Run_ReportFormats_EqualCoreDiagnosticReporterOutput` cover the lint path directly; no test
covers the precedence rule with help or validation.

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

**Program_Main_LegacyFileAccessValue_PrintsErrorAndReturnsOne**: `Program.Main` is invoked with `--file-access roots`;
the exit code is 1, standard error holds exactly `Error: ` and the message of the shared helper that says to write
`within` instead of `roots`, and nothing is linted. This scenario is tested by
`Program_Main_LegacyFileAccessValue_PrintsErrorAndReturnsOne`.

**Program_Run_Help_ListsFileAccessHelpLines**: `Program.Run` prints the usage; each of the two help lines of the shared
helper is in it, with its usage and its description word for word on one line. This scenario is tested by
`Program_Run_Help_ListsFileAccessHelpLines`.

**Program_Main_AllowRootMissing_ReportsErrorAndReturnsOne** and
**Program_Main_AllowRootWithFollow_ReportsConflictAndReturnsOne**: `Program.Main` is invoked with a root that does not
exist, and with `--allow-root` and `--file-access follow`; the exit code is 1, and standard error holds one `Error: `
line with the message of the helper. No file is linted. These scenarios are tested by
`Program_Main_AllowRootMissing_ReportsErrorAndReturnsOne` and
`Program_Main_AllowRootWithFollow_ReportsConflictAndReturnsOne`.

**Program_Main_ContainedModeConfigNamesFileOutside_ReportsRefusalNamingPath**: A working folder has a configuration that
names a dictionary, a glossary, a deprecated-terms file, or an include pattern in a sibling folder. With `--file-access
within` or `block` the run exits with 1 and the output names the outside path; without the option the same run succeeds,
so the default is unchanged. This scenario is tested by
`Program_Main_ContainedModeConfigNamesFileOutside_ReportsRefusalNamingPath`.

**Program_Main_ContainedModeConfigNamesAbsolutePathOutside_ReportsRefusalNamingPath**: A working folder has a
configuration that names a dictionary, a glossary, or a deprecated-terms file by a full path in a sibling folder. With
`--file-access within` or `block` the run exits with 1 and the output names the full path; without the option the same
run succeeds. This scenario is tested by
`Program_Main_ContainedModeConfigNamesAbsolutePathOutside_ReportsRefusalNamingPath`.

**Program_Main_ConfigArgumentInOtherFolder_IncludePatternsRelativeToConfigFolder** and
**Program_Main_ConfigArgumentInOtherFolder_IncludeOutsideRootsStillRefused**: A `--config` file in a sibling folder has
`include: ['docs/*.md']` and an `exclude`; the working folder has a `docs` folder of its own. In the default mode and
with `--file-access within` and `block`, the run checks the one document of the `docs` folder beside the configuration
file, not the one of the working folder, because the patterns are relative to the folder of the configuration. A
configuration in that folder whose include pattern names a third folder is refused with `within` (exit code 1, the
folder named) and read by default, so the decision to refuse stays with the scope. These scenarios are tested by
`Program_Main_ConfigArgumentInOtherFolder_IncludePatternsRelativeToConfigFolder` and
`Program_Main_ConfigArgumentInOtherFolder_IncludeOutsideRootsStillRefused`.

**Program_Main_WithinAllowRootCoversDictionary_Succeeds**: `--allow-root` for the working folder and the sibling folder
lets the dictionary in the sibling folder be read; with the working folder alone it is refused. This scenario is tested
by `Program_Main_WithinAllowRootCoversDictionary_Succeeds`.

**Program_Main_WithinHostGlobOutsideRoots_StillLints**: A document outside the roots, named by an absolute glob on the
command line, is linted in the `within` mode, because the command line is trusted. This scenario is tested by
`Program_Main_WithinHostGlobOutsideRoots_StillLints`.

**Program_Main_AllowRootOnlyDocs_DefaultConfigInWorkingFolderStillLoads** and
**Program_Main_WithinConfigArgumentOutsideWorkingFolder_LoadsAndDefaultRootIsConfigFolder**: The default
`.ste100mark.yaml` of the working folder is loaded although the only allowed root is its `docs` folder, and the files
that it names inside that folder are selected. A `--config` file in another folder is loaded, and the files that it
names in its own folder are inside the default roots. These scenarios are tested by
`Program_Main_AllowRootOnlyDocs_DefaultConfigInWorkingFolderStillLoads` and
`Program_Main_WithinConfigArgumentOutsideWorkingFolder_LoadsAndDefaultRootIsConfigFolder`.

**Program_Main_BlockDictionaryThroughLink_Refused**: A dictionary outside the working folder is reached through a folder
link, and as a hard link; with `--file-access block` each run exits with 1 and names the path, and by default it
succeeds. The scenario is skipped, with a reason, when the machine cannot create the link. It is tested by
`Program_Main_BlockDictionaryThroughLink_Refused`.

**Program_Main_WithinEnvironmentVariableInGlossaryPath_Refused**: A glossary path uses a `${VAR}` reference; with
`--file-access within` the run exits with 1 and names the variable, and by default the reference is expanded. This
scenario is tested by `Program_Main_WithinEnvironmentVariableInGlossaryPath_Refused`.

**Program_Main_RefusedGlob_DoesNotShrinkSelectionSilently**: The configuration has one include pattern inside and one
outside the roots. The run exits with 1, not with the no-files code 2, names the outside path, and does not report the
one file inside as the whole selection. This scenario is tested by
`Program_Main_RefusedGlob_DoesNotShrinkSelectionSilently`.
