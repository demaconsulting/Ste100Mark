# Ste100Mark

## Verification Approach

System-level verification uses end-to-end integration tests that invoke the tool as a real
process via the `Runner.Run` helper in `IntegrationTests.cs`. Each test exercises the full
stack — argument parsing, dispatch, execution, and output — and validates both exit code and
combined console output. The tests treat the tool as a black box and assert only on observable
outputs; no internal implementation details are assumed.

`Runner.Run` merges stdout and stderr into a single combined output string. Per-stream assertions
(e.g., "standard error is empty") are not possible at this level; all assertions are made
against the combined output.

The lint engine is the Ste100MarkCore system. The lint scenarios below prove that the tool
passes the command line to the library and returns its results through the real process; the
detailed lint behavior is verified in the Ste100MarkCore verification design. The report parity
scenario proves that the real process writes the report that the public API of the library
formats for the same run, which is the guarantee that a library consumer gets the report and the
pass or fail decision of the tool.

The help examples are verified with the example runner of HelpCards. It saves the source
examples of each help card, of the library and of the tool, to a fresh scratch folder and calls a delegate for each
command example; the delegate copies the Markdown files of `TestData/HelpExamples` into that folder, runs
the built tool there with `Runner.RunInDirectory`, and the runner compares the exit code and the
output with the `exit` and `expect` values of the example. The runner sees the source examples that
the library cards write from the command examples of the tool overlays, because HelpCards merges an overlay
into the library card that it extends.

## Test Environment

Integration tests run on .NET 10.0 and .NET 11.0 across Windows, Linux, and macOS (both net10.0
and net11.0 are exercised in the CI matrix).
All scenarios are expected to produce identical results on all supported runtime and platform
combinations. Temporary files and directories are created and cleaned up within each test.

## Acceptance Criteria

- All integration tests pass with zero failures across all supported runtimes and platforms.
- Help and version invocations return exit code 0 and include the documented observable markers
  asserted by the tests: `Ste100Mark_VersionFlag_Provided_OutputsVersion` checks for a version
  string without banner text, and `Ste100Mark_HelpFlag_Provided_OutputsUsageInformation` checks
  for `Usage:` and `Options:` content.
- Exit code 0 is returned for all valid invocations.
- Exit code non-zero is returned for all invalid argument combinations and explicit failure paths,
  including `Ste100Mark_UnknownArgument_Provided_ReturnsError`,
  `Ste100Mark_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero`, and
  `Ste100Mark_LintWithMissingConfigFile_ReturnsNonZeroWithErrorMessage`.
- Results files are created at the specified paths when `--results` is used with `--validate`,
  and the legacy singular alias `--result` behaves equivalently as covered by
  `Ste100Mark_ResultAlias_LegacyFlag_WritesResultsFile`.
- Result-file content assertions are limited to the markers exercised by the tests: TRX output is
  checked for `<TestRun` and `</TestRun>` by
  `Ste100Mark_ValidateWithTrxResults_Requested_GeneratesTrxFile`, and JUnit-style XML output is
  checked for a `<testsuites` marker by
  `Ste100Mark_ValidateWithXmlResults_Requested_GeneratesJUnitFile`; schema validation is out of
  scope for these tests. Unsupported result-file extensions are verified separately by
  `Ste100Mark_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero`.
- Missing folders of `--log` and `--results` files are created.
- Silent mode (`--silent`) produces empty combined output.
- The `help` command lists every topic of the library and of the tool with exit code 0, and exits
  with code 2 for an unknown topic.
- Every command example in the help cards gives the exit code and output that its card states.
- The text, JSON, and detailed JSON reports of the tool equal the reports that the library formats for the same
  run, and the exit code equals the numeric value of the library outcome.
- Dictionary-term lint results depend on resolved part of speech: a legal noun usage of a
  verb-only term is not reported, a disallowed usage is reported with its alternative, and an
  unresolvable usage is reported as ambiguous, as asserted by
  `Ste100Mark_LintDictionaryTermWithPartOfSpeechResolution_ReportsOnlyDisallowedOrAmbiguousUsage`.

## Test Scenarios

**Ste100Mark_VersionFlag_Provided_OutputsVersion**: The `--version` flag is passed as
the sole argument; the tool outputs a version string matching the integration test pattern and
exits with code 0, without the banner text that appears on other execution paths. This scenario
is tested by `Ste100Mark_VersionFlag_Provided_OutputsVersion`.

**Ste100Mark_HelpFlag_Provided_OutputsUsageInformation**: The `--help` flag is passed
as the sole argument; the combined output contains the `Usage:` and `Options:` headings together
with key option names such as `--version` and `--help`, and the tool exits with code 0. This
scenario is tested by `Ste100Mark_HelpFlag_Provided_OutputsUsageInformation`.

**Ste100Mark_ValidateFlag_Provided_RunsValidation**: The `--validate` flag is passed as
the sole argument; the combined output contains "Total Tests:" and the tool exits with code 0,
confirming the self-validation suite runs and completes successfully. This scenario is tested by
`Ste100Mark_ValidateFlag_Provided_RunsValidation`.

**Ste100Mark_ValidateWithTrxResults_Requested_GeneratesTrxFile**: The `--validate` flag
is combined with `--results <path>.trx`; a results file is created at the specified path, and the
assertion is limited to presence of the TRX root markers `<TestRun` and `</TestRun>` rather than
full TRX schema validation. This scenario is tested by
`Ste100Mark_ValidateWithTrxResults_Requested_GeneratesTrxFile`.

**Ste100Mark_ValidateWithXmlResults_Requested_GeneratesJUnitFile**: The `--validate` flag
is combined with `--results <path>.xml`; a results file is created at the specified path, and the
assertion is limited to presence of a `<testsuites` marker rather than full JUnit schema
validation. This scenario is tested by
`Ste100Mark_ValidateWithXmlResults_Requested_GeneratesJUnitFile`.

**Ste100Mark_SilentFlag_Provided_SuppressesOutput**: The `--version` and `--silent`
flags are passed together; the combined output is empty or whitespace-only while the tool exits
with code 0, confirming silent mode suppresses all console output. This scenario is tested by
`Ste100Mark_SilentFlag_Provided_SuppressesOutput`.

**Ste100Mark_LogFlag_Provided_WritesOutputToFile**: The `--log <path>` flag is passed
pointing to a temporary file; the tool exits with code 0 and the log file is created containing
output that also appears in the combined console output. This scenario is tested by
`Ste100Mark_LogFlag_Provided_WritesOutputToFile`.

**Ste100Mark_UnknownArgument_Provided_ReturnsError**: An unrecognized argument
(`--unknown`) is passed; the tool exits with a non-zero code and the combined output contains
an error message identifying the unknown argument. This scenario is tested by
`Ste100Mark_UnknownArgument_Provided_ReturnsError`.

**Ste100Mark_OutputFiles_MissingFolder_CreatesFolders**: The `--validate` flag is
combined with `--log` and `--results` paths below folders that do not exist; the tool exits
with code 0, and the log file and the TRX file are written into the newly created folders. This
scenario is tested by `Ste100Mark_OutputFiles_MissingFolder_CreatesFolders`.

**Ste100Mark_LogFlag_FolderCannotBeCreated_ReportsError**: The `--log` path names a
folder that is an existing file; the tool exits with code 1 and the combined output is a single
`Error: Failed to open log file ...` line with no `Unexpected error`. This scenario is tested by
`Ste100Mark_LogFlag_FolderCannotBeCreated_ReportsError`.

**Ste100Mark_ResultsFlag_FolderCannotBeCreated_ReportsError**: The `--validate` flag is
combined with a `--results` path whose folder is an existing file; the self-tests run, the
combined output contains `Error: Failed to write results file:` and no `Unexpected error`, and
the tool exits with code 1. This scenario is tested by
`Ste100Mark_ResultsFlag_FolderCannotBeCreated_ReportsError`.

**Ste100Mark_LogFlag_FollowedByOption_ReportsMissingValue**: The arguments
`--log --silent` are passed in an empty working folder; the tool exits with code 1, the
combined output is exactly `Error: --log requires a filename argument` (no parameter-name
suffix), and no file is created. This scenario is tested by
`Ste100Mark_LogFlag_FollowedByOption_ReportsMissingValue`.

**Ste100Mark_ValidateWithDepth_DepthThree_OutputsCorrectHeadingLevel**: The `--validate`
flag is combined with `--depth 3`; the combined output contains `###` (heading at depth 3) and
the tool exits with code 0. This scenario is tested by
`Ste100Mark_ValidateWithDepth_DepthThree_OutputsCorrectHeadingLevel`.

**Ste100Mark_NoArguments_Invoked_DisplaysBanner**: The tool is invoked with no
arguments; the combined output contains the tool name and copyright notice and the exit code is
0. This scenario is tested by `Ste100Mark_NoArguments_Invoked_DisplaysBanner`.

**Ste100Mark_ResultAlias_LegacyFlag_WritesResultsFile**: The `--validate` flag is
combined with `--result <path>.trx`, confirming that the legacy singular alias is still accepted
as an exact behavioral alias for `--results`; a results file is created at the specified path and
the tool exits with code 0. This scenario is tested by
`Ste100Mark_ResultAlias_LegacyFlag_WritesResultsFile`.

**Ste100Mark_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero**: The `--validate`
flag is combined with `--results <path>.bad` to exercise unsupported-extension handling
specifically; the tool exits with a non-zero code and no file is created at the specified path.
This scenario is tested by `Ste100Mark_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero`.

**Ste100Mark_LintWithMissingConfigFile_ReturnsNonZeroWithErrorMessage**: Lint mode is invoked
with `--config missing.yaml` in a directory where that file does not exist; the tool exits with a
non-zero code and the combined output includes the missing file name, demonstrating the explicit
missing-configuration failure path. This scenario is tested by
`Ste100Mark_LintWithMissingConfigFile_ReturnsNonZeroWithErrorMessage`.

**Ste100Mark_LintDictionaryTermWithPartOfSpeechResolution_ReportsOnlyDisallowedOrAmbiguousUsage**:
Lint mode runs against dictionary terms whose senses are restricted to one part of speech; a legal
noun usage is not reported, a disallowed verb usage is reported with its alternative, and a
usage the tagger cannot resolve with confidence is reported as ambiguous. This scenario is tested by
`Ste100Mark_LintDictionaryTermWithPartOfSpeechResolution_ReportsOnlyDisallowedOrAmbiguousUsage`.

**Ste100Mark_LintWithGlossaryFile_TermNotFlaggedAndExitZero**: Lint mode runs with a configured
glossary file; an approved term that the dictionary would otherwise report is not reported and the
exit code is zero. The related CLI scenarios cover a deprecated-terms file (the finding suggests the
replacement) and conflicting or empty glossary sources (non-zero exit, with the term and paths
named). This scenario is tested by
`Ste100Mark_LintWithGlossaryFile_TermNotFlaggedAndExitZero`,
`Ste100Mark_LintWithDeprecatedFile_ReportsUseSuggestion`,
`Ste100Mark_LintWithConflictingGlossaryFiles_ReturnsNonZeroNamingTermAndPaths`, and
`Ste100Mark_LintWithEmptyGlossaryGlob_ReturnsNonZero`, and
`Ste100Mark_LintWithGlossaryAbsolutePath_Works` (an absolute glossary path outside the working
folder works).

**Ste100Mark_LintInflectedDictionaryTerm_FlaggedUnlessWordFormsDisabled**: Lint mode runs
against an inflected spelling of a disallowed term; the spelling is reported by default and is not
reported when `match-word-forms` is false. The related scenario
`Ste100Mark_LintWordFormCoverage_FlagsSplitHyphenAndCompoundForms` runs split phrasal verbs,
hyphenated prefix forms, and compound irregular forms, which are reported, and a participle in a
heading fragment, which is not reported. This scenario is tested by
`Ste100Mark_LintInflectedDictionaryTerm_FlaggedUnlessWordFormsDisabled` and
`Ste100Mark_LintWordFormCoverage_FlagsSplitHyphenAndCompoundForms`.

**Ste100Mark_LintDefaultOutputs_Unchanged**: The default text output, the default JSON output,
and the rule listing of a fixed scenario are compared with reference outputs and stay
byte-identical; with the detailed format available, the default text and JSON outputs of the same
input carry no schema or detail member. This scenario is tested by
`Ste100Mark_LintDefaultOutputs_Unchanged` and
`Ste100Mark_LintWithJsonDetailed_DefaultTextAndJsonUnchanged`.

**Ste100Mark_LintWithNoMatchingFilesJsonFormat_ReportsNoFilesMatchedTrue**: Lint mode with the
JSON format runs against a file selection that matches no file; the JSON document reports
`noFilesMatched: true` and the exit code is 2, so a JSON consumer can tell the empty selection
from `filesChecked: 0` of a clean run. This scenario is tested by
`Ste100Mark_LintWithNoMatchingFilesJsonFormat_ReportsNoFilesMatchedTrue`.

**Ste100Mark_LintReports_EqualTheLibraryReports**: A working folder holds a Markdown file with a
finding. The test creates a `Linter` of the library for the folder, lints the file, and formats the
result with `DiagnosticReporter.Format` in the JSON and detailed JSON formats, and in text. It then
runs the published tool as a process on the same file in each format. The JSON and detailed JSON
output of the tool equals the library report exactly (after the trailing newline is trimmed). The
complete text output of the tool equals the library text report after normalization: the line endings
are made equal, the banner (version, copyright, and a blank line) before the report and the status line that
the tool writes to the error stream after it are removed, and the one character between the rule code and
the message of a finding line is made equal, because the console encoding of the child process may change
the dash. In every format the exit code of the process equals the numeric value of `LintResult.Outcome`.
This scenario is tested by `Ste100Mark_LintReports_EqualTheLibraryReports`.

**Ste100Mark_LintWithStrictFlag_PromotesWarningsToFailure**: A working folder holds a Markdown file with only
an advisory passive-voice finding. The tool runs on it with the JSON format, without and with `--strict`. The
exit code is 0 without `--strict` and 1 with it. The two JSON reports are identical: each has one warning,
no error, and one `STE100-ADV-PASSIVE` finding with the severity `warn`, so strict mode changes the outcome and
not the reported severity. This scenario is tested by `Ste100Mark_LintWithStrictFlag_PromotesWarningsToFailure`.

**Ste100Mark_HelpTopics_HelpVerb_ListsTopics**: The `help` command is passed as the
sole argument; the combined output starts the index with the `Help topics (ste100mark help <topic>):`
header, lists every root topic of the library and of the tool, including `library`, as an id followed by its
description, contains no banner, and
the tool exits with code 0. The order of the topics (the library roots and then the tool roots) and the
text of the composed topics are verified in the `HelpCommand` unit verification. This scenario is tested by
`Ste100Mark_HelpTopics_HelpVerb_ListsTopics`.

**Ste100Mark_HelpTopics_FileNamedHelp_CheckedAsDotSlashHelp**: A working folder holds a file
named `help` with a semicolon. The argument `./help` checks that file, so the tool reports
`STE100-8.1` and exits with code 1; the bare argument `help` prints the topic index instead and
exits with code 0. This scenario is tested by
`Ste100Mark_HelpTopics_FileNamedHelp_CheckedAsDotSlashHelp`.

**Ste100Mark_HelpTopics_UnknownTopic_ReturnsUsageError**: The arguments
`help no-such-topic` name a topic that does not exist; the tool exits with code 2 and the
combined output names the topic. This scenario is tested by
`Ste100Mark_HelpTopics_UnknownTopic_ReturnsUsageError`.

**Ste100Mark_HelpExamples_AllCommandExamples_GiveStatedResults**: The catalog that the
tool ships, with the library cards, the tool cards, and the overlays composed, is built, and every command example of
every card is run against the built tool in a
scratch folder that holds the example Markdown files; each run gives the exit code and output
fragment that its card states, and at least one command example exists. This scenario is tested by
`Ste100Mark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**Ste100Mark_LintWithFileAccessWithin_RefusesDictionaryOutsideRoots**: The published tool is run in a working folder
whose configuration names a dictionary in a sibling folder, with `clean.md --file-access within`; the exit code is 1,
and the combined output names the dictionary and says that it is outside the allowed roots. This scenario is tested by
`Ste100Mark_LintWithFileAccessWithin_RefusesDictionaryOutsideRoots`.

**Ste100Mark_LintWithFileAccessFollow_KeepsEarlierBehavior**: The same project is run without an option, with
`--file-access follow`, and with `--allow-root .` and `--allow-root ../outside`; each run reads the dictionary outside
the working folder and exits with 0. This scenario is tested by
`Ste100Mark_LintWithFileAccessFollow_KeepsEarlierBehavior`.

**Ste100Mark_LintWithLegacyFileAccessValue_ReturnsErrorNamingReplacement**: The published tool is run with
`--file-access no-symlinks`; the exit code is 1 and the output is exactly the error line of the shared helper that says
to write `block`. This scenario is tested by `Ste100Mark_LintWithLegacyFileAccessValue_ReturnsErrorNamingReplacement`.

**Ste100Mark_Help_ListsFileAccessOptions**: The published tool is run with `--help`; the usage lists
`--file-access <mode>` and `--allow-root <folder or file>` with the words of the shared help lines. This scenario is
tested by `Ste100Mark_Help_ListsFileAccessOptions`.
