# Ste100MarkCore

## Verification Approach

System-level verification uses tests that lint real Markdown files through the library entry
point, `Linter.Run`, the way a host application does. The tests are in `Ste100MarkCoreTests.cs` in
the `DemaConsulting.Ste100Mark.Core.Tests` project. Each test runs in a temporary working
directory, because the library resolves file globs and the default configuration file relative
to the current directory, writes the Markdown and configuration files that the scenario needs, and
asserts on the report, the exit status, or both.

The library does not read a command line. The tests use `FakeLintRunContext`, a test host that
implements the internal `ILintRunContext` interface, reads the same options as the command-line
tool, writes to the console, and tracks the exit status the way the real host does. The tests
capture the console output of the library, parse the JSON reports with `System.Text.Json`, and
treat the library as a black box: they assert only on reported findings, report content, and exit
status. The behavior of the real host, `Context` of the Ste100Mark tool, is verified in the
Ste100Mark system verification.

The Linting subsystem verification covers the units and the details of each rule. The system tests
here prove that the observable capabilities of the library work together.

## Test Environment

The tests run on .NET 10.0 and .NET 11.0 across Windows, Linux, and macOS in the CI matrix. They
need no network access and no files outside the temporary working directory. The tests belong to
the "Sequential" collection because they change the current directory and redirect the console,
which are process-wide.

## Acceptance Criteria

- All system tests pass with zero failures on all supported runtimes and platforms.
- A file with a semicolon and a contraction is reported with the rule codes `STE100-8.1` and
  `STE100-4.2`, error severity, and the source line of each violation.
- A disallowed dictionary term is reported with its approved alternative, and a sentence without
  the term is not reported.
- An explicit configuration file is applied, a glob-scoped profile changes the writing mode of its
  files only, and a missing configuration file fails the run.
- A positional glob replaces the configured file selection. A selection that matches no file ends
  with the exit code 2 and reports `noFilesMatched`, unless the host accepts an empty selection.
- The text report lists each finding with its location and ends with a summary line. The JSON
  report is one valid document with the counts and the list of checked files.
- The detailed JSON report adds the schema identifier and the detail of dictionary findings, and the
  default reports carry neither.
- An error finding fails the run, a warn finding fails it only in strict mode, and the reported
  severity does not change.
- The rule catalog is one JSON array that contains the rule codes of the library.

## Test Scenarios

**Ste100MarkCore-System-StructuralRules**: A file with a semicolon on line 3 and a contraction on
line 5 is linted with the JSON report. The report has one `STE100-8.1` finding on line 3 and one
`STE100-4.2` finding on line 5, both with error severity. This scenario is tested by
`Ste100MarkCore_StructuralRules_FileWithViolations_ReportsRuleCodesAndLines`.

**Ste100MarkCore-System-Vocabulary**: A configuration disallows the verb "perform" with the
alternative "carry out". A file with one sentence that uses "perform" and one sentence that uses
"do" is linted. The report has exactly one `STE100-DICT` finding, on the first sentence, and its
suggestion names "carry out". This scenario is tested by
`Ste100MarkCore_Vocabulary_DisallowedTerm_ReportsFindingWithAlternative`.

**Ste100MarkCore-System-Configuration**: Three scenarios cover the configuration. An explicit
`--config` path selects a configuration that disallows "perform": the run with the explicit path
fails with a dictionary finding, and the run without any configuration is clean. This is tested by
`Ste100MarkCore_Configuration_ExplicitConfigFile_AppliesSettings`. A 22-word sentence in two
files, with a procedure-mode profile for one folder, is reported only for the file in that folder.
This is tested by `Ste100MarkCore_Configuration_ProfileGlob_AppliesModeToMatchingFilesOnly`. An
explicit configuration path that does not exist fails the run with exit code 1 and names the
file. This is tested by `Ste100MarkCore_Configuration_MissingConfigFile_ReportsErrorAndFails`.

**Ste100MarkCore-System-FileSelection**: Four scenarios cover the file selection. A positional
glob for one folder replaces a configured `include` list: only the two files of the folder are
checked, and the other file is not. This is tested by
`Ste100MarkCore_FileSelection_PositionalGlob_ChecksMatchingFilesOnly`. A positional glob for all
Markdown files followed by a `!` glob for one folder checks the files outside that folder only.
This is tested by `Ste100MarkCore_FileSelection_NegatedPositionalGlob_ExcludesMatchingFiles`. A
glob that matches nothing
gives the distinct exit code 2 and `noFilesMatched: true` in the JSON report. This is tested by
`Ste100MarkCore_FileSelection_NoMatchingFiles_ReturnsNoFilesMatchedExitCode`. The same glob with
the permission to accept an empty selection gives exit code 0. This is tested by
`Ste100MarkCore_FileSelection_NoMatchingFilesWithAllowEmpty_Succeeds`.

**Ste100MarkCore-System-Reporting**: Two scenarios cover the report formats. A file with one
semicolon violation gives the text line `doc.md:3: [ERROR] STE100-8.1` and the summary line
`Checked 1 file(s): 1 error(s), 0 warning(s).` This is tested by
`Ste100MarkCore_Reporting_TextFormat_WritesFindingLinesAndSummary`. Two files, one with a
violation, give one JSON document with two checked files, one error, and one diagnostic. This is
tested by `Ste100MarkCore_Reporting_JsonFormat_WritesSingleDocumentListingCheckedFiles`.

**Ste100MarkCore-System-DetailedReporting**: Two scenarios cover the detailed report. A dictionary
finding linted with the detailed JSON format and one context line gives the schema identifier
`ste100mark-detailed/1`, the sentence of the finding, and three context lines. This is tested by
`Ste100MarkCore_DetailedReporting_JsonDetailedFormat_AddsDetailToDictionaryFindings`. The same
finding in the default text and JSON reports has no detail member and no schema member. This is
tested by `Ste100MarkCore_DetailedReporting_DefaultFormats_OmitDetail`.

**Ste100MarkCore-System-ExitStatus**: Three scenarios cover the exit status. A file with an error
finding fails the run with exit code 1, which is tested by
`Ste100MarkCore_ExitStatus_ErrorFinding_ReturnsFailure`. A file with only a passive-voice warning
reports it and succeeds when strict mode is off, which is tested by
`Ste100MarkCore_ExitStatus_WarnFindingWithoutStrict_Succeeds`. The same file fails the run in strict
mode and still reports the warn severity, which is tested by
`Ste100MarkCore_ExitStatus_WarnFindingWithStrict_ReturnsFailure`.

**Ste100MarkCore-System-RuleCatalog**: The catalog is serialized with `RuleCatalog.ToJson`. The
result is one JSON array that contains the codes `STE100-4.1`, `STE100-8.1`, and `STE100-DICT`.
This scenario is tested by `Ste100MarkCore_RuleCatalog_ToJson_ListsRuleCodesAsJsonArray`.
