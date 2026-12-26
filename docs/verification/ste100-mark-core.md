# Ste100MarkCore

## Verification Approach

System-level verification uses tests that drive the public API of the library, the way a host
application does. The tests are in `Ste100MarkCoreTests.cs` in the `DemaConsulting.Ste100Mark.Core.Tests`
project. They use real Markdown files, real configuration files, and the real library; they have no
mocks. Each test runs in a temporary working directory, because the library resolves file globs and
the default configuration file relative to the current directory when the caller gives no base
directory. A test writes the Markdown and configuration files that the scenario needs, and asserts on
the findings, the report, the outcome, or the exception.

The tests work in two styles. The scenarios that came with the first release of the library lint files
through `LintRunHost`, a test host in the `Linting` folder of the test project. The library does not read
a command line, so the host emulates the command-line loop of the tool over the public API only: it reads
the same options as the tool, creates a `Linter` with `Linter.FromConfigFile` or `Linter.FromDirectory`,
calls `LintFiles` or `LintConfiguredFiles`, writes the output of `DiagnosticReporter.Format` to the
console, and maps `LintResult.Outcome` to an exit status. The tests capture the console output and parse
the JSON reports with `System.Text.Json`, and they assert only on reported findings, report content, and
exit status. The behavior of the real host, `Program` and `Context` of the Ste100Mark tool, which uses the
same public API, is verified in the Ste100Mark system verification. The scenarios for the library
requirements call the public API directly, without a host: they build a `LintConfig` or load a YAML file,
create a `Linter`, lint a string or files, format the result with `DiagnosticReporter`, and read the
`LintResult`. They also check the public surface of the assembly, the exceptions, the concurrent use of
one linter, and the help catalog of the library.

The package requirement is verified partly by the tests of the library and partly by FileAssert tests that
run against the NuGet package that `dotnet pack` writes in the CI build job: `ApiMark_NuGetPackageContainsDocs`
and `Ste100MarkCore_PackageContents`. The `ApiMarkEnforceDocs` setting of the library project adds a
build-time check: a public item without a documentation comment fails the build of the library.

The Linting and Help subsystem verification covers the units and the details of each rule and of each
card. The system tests here prove that the observable capabilities of the library work together.

## Test Environment

The tests run on .NET 10.0 and .NET 11.0 across Windows, Linux, and macOS in the CI matrix. They
need no network access and no files outside the temporary working directory. The tests belong to
the "Sequential" collection because they change the current directory and redirect the console,
which are process-wide. The FileAssert package tests run only in the CI build job, after the packing
step, because they read the NuGet package of the library from the build output of the library project;
they are not run by the unit test project.

## Acceptance Criteria

- All system tests pass with zero failures on all supported runtimes and platforms.
- A file with a semicolon and a contraction is reported with the rule codes `STE100-8.1` and
  `STE100-4.2`, error severity, and the source line of each violation.
- A disallowed dictionary term is reported with its approved alternative, and a sentence without
  the term is not reported.
- An explicit configuration file is applied, a glob-scoped profile changes the writing mode of its
  files only, and a missing configuration file fails the run.
- A positional glob replaces the configured file selection. A selection that matches no file gives
  the outcome for no files matched, which the tool reports as exit code 2 with `noFilesMatched`, unless
  the caller accepts an empty selection.
- The text report lists each finding with its location and ends with a summary line. The JSON
  report is one valid document with the counts and the list of checked files.
- The detailed JSON report adds the schema identifier and the detail of dictionary findings, and the
  default reports carry neither.
- An error finding fails the run, a warn finding fails it only in strict mode, and the reported
  severity does not change.
- The rule catalog is one JSON array that contains the rule codes of the library.
- A configuration that is built in code gives the findings of its YAML equivalent, and a configuration
  that is loaded from a YAML file selects only the files that the file names.
- A Markdown string is linted with a display path, and its findings carry that path and the line.
- A report that is written from the result of the library is the report of the tool, and the outcome of the
  result gives the pass or fail decision.
- Every problem in a configuration raises `LintConfigurationException`.
- One linter that is shared by several threads gives every thread the report of a sequential run.
- The library help catalog has the library topics as its roots and renders a library card.
- The assembly exports exactly the documented public types, and the package contains the library, the
  license files, and the API reference.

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
configuration file path selects a configuration that disallows "perform": the run with the explicit path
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

**Ste100MarkCore-System-ExitStatus**: Three scenarios cover the exit status that the test host derives
from the outcome. A file with an error finding fails the run with exit code 1, which is tested by
`Ste100MarkCore_ExitStatus_ErrorFinding_ReturnsFailure`. A file with only a passive-voice warning
reports it and succeeds when strict mode is off, which is tested by
`Ste100MarkCore_ExitStatus_WarnFindingWithoutStrict_Succeeds`. The same file fails the run in strict
mode and still reports the warn severity, which is tested by
`Ste100MarkCore_ExitStatus_WarnFindingWithStrict_ReturnsFailure`.

**Ste100MarkCore-System-RuleCatalog**: The catalog is serialized with `RuleCatalog.ToJson`. The
result is one JSON array that contains the codes `STE100-4.1`, `STE100-8.1`, and `STE100-DICT`.
This scenario is tested by `Ste100MarkCore_RuleCatalog_ToJson_ListsRuleCodesAsJsonArray`.

**Ste100MarkCore-System-LibraryConfiguration**: Two scenarios cover the two routes of the
configuration of a host application. A `LintConfig` that is built in code disallows "perform" with
the alternative "carry out" and does not use the embedded dictionary. A `Linter` that is created from
it lints a string, and the one finding has the dictionary rule code and the suggestion "carry out". This is
tested by `Ste100MarkCore_Library_StringLintedWithCodeConfiguration_ReportsFindingsAndOutcome`. A project
has a `.ste100mark.yaml` that includes only the `docs` folder and disallows "perform". A linter that
`Linter.FromDirectory` creates from the folder lints the configured files, and only the file in `docs` is
checked and reported. This is tested by
`Ste100MarkCore_Library_FilesLintedWithYamlConfiguration_ReportsSelectedFilesAsJson`. The equivalence
of the two routes for every setting of the schema is verified in the Linting subsystem verification.

**Ste100MarkCore-System-LintStrings**: A configuration built in code is used to lint a Markdown string
that is held in memory, with the display path `docs/memory.md`. The result has exactly one finding, and the
finding names `docs/memory.md`, is on line 3, and has the dictionary rule code. This scenario is tested by
`Ste100MarkCore_Library_StringLintedWithCodeConfiguration_ReportsFindingsAndOutcome`. The default display
path, the choice of a profile by the display path, and the argument errors are verified in the Linting
subsystem verification.

**Ste100MarkCore-System-LintFiles**: A linter that is created from a folder with a configuration file
lints the configured files relative to a base directory that the caller gives, and the result lists only the
selected file with its relative path. This is tested by
`Ste100MarkCore_Library_FilesLintedWithYamlConfiguration_ReportsSelectedFilesAsJson`. Explicit glob
patterns replace the configured selection, as shown by
`Ste100MarkCore_FileSelection_PositionalGlob_ChecksMatchingFilesOnly`. The base directory, the
cancellation token, and the scope overloads are verified in the Linting subsystem verification.

**Ste100MarkCore-System-ReportParity**: The text and JSON reports of a result are formed by
`DiagnosticReporter` alone. The text report of a file with one violation gives the finding line and the
summary line, and the JSON report lists the checked files, the counts, and the diagnostic. These are tested
by `Ste100MarkCore_Reporting_TextFormat_WritesFindingLinesAndSummary` and
`Ste100MarkCore_Reporting_JsonFormat_WritesSingleDocumentListingCheckedFiles`, whose test host writes
exactly the string that `DiagnosticReporter.Format` returns. A library caller that writes the JSON
report to a writer with `DiagnosticReporter.Write` gets one parseable document with the checked file
and the error count. This is tested by
`Ste100MarkCore_Library_FilesLintedWithYamlConfiguration_ReportsSelectedFilesAsJson`. That the tool writes
the same report is verified in the Ste100Mark system verification, where the tool output is compared with
the output of the library.

**Ste100MarkCore-System-Outcome**: The outcome of a result gives the pass or fail decision. A file with
an error finding gives the failed outcome and exit code 1, which is tested by
`Ste100MarkCore_ExitStatus_ErrorFinding_ReturnsFailure`. A file with only a warning succeeds when strict
mode is off, which is tested by `Ste100MarkCore_ExitStatus_WarnFindingWithoutStrict_Succeeds`, and it fails
in strict mode with the warn severity unchanged, which is tested by
`Ste100MarkCore_ExitStatus_WarnFindingWithStrict_ReturnsFailure`. A selection that matches no file gives the
outcome for no files matched, which has the value 2, which is tested by
`Ste100MarkCore_FileSelection_NoMatchingFiles_ReturnsNoFilesMatchedExitCode`. A code-built configuration
with strict mode in the options gives the failed outcome for a string with a dictionary finding, which is
tested by `Ste100MarkCore_Library_StringLintedWithCodeConfiguration_ReportsFindingsAndOutcome`.

**Ste100MarkCore-System-ConfigurationErrors**: Three problems are created: a configuration file that does
not exist, a configuration file that is not valid YAML, and an inline glossary entry without a definition.
Creating a linter from each of them raises `LintConfigurationException`, and no other type. This scenario
is tested by `Ste100MarkCore_Library_InvalidConfiguration_ThrowsLintConfigurationException`. The file and the
position that the exception carries are verified in the Linting subsystem verification.

**Ste100MarkCore-System-ThreadSafeReuse**: One linter lints the same document, which has a dictionary
finding, a contraction, and a semicolon, from 16 calls on 8 parallel workers, and the report of every call
equals the report of the sequential run. This scenario is tested by
`Ste100MarkCore_Library_SharedLinter_ConcurrentCallsGiveTheSameReport`. The immutability of the linter and
the parallel use of the file methods are verified in the Linting subsystem verification.

**Ste100MarkCore-System-Help**: The help catalog that the library ships has the six library topics as its
roots, in the order of `Ste100MarkHelp.RootIds`, and the card on library use renders as text and names
`Linter`, without any card of a host. This scenario is tested by
`Ste100MarkCore_Help_LibraryCatalog_ListsTheLibraryTopicsAndRendersALibraryCard`. The cards, the tokens, and
the composition with a host are verified in the Help subsystem verification, and the composition of the
cards of the tool with the cards of the library is verified in the tests of the `HelpCommand` unit.

**Ste100MarkCore-System-ApiReference**: Three checks cover the API reference. The exported types of the
library assembly are listed and compared with the documented set of public types of the `Linting` and
`Help` namespaces, so no type leaves the internal engine by accident. This is tested by
`Ste100MarkCore_Library_PublicSurface_ExportsExactlyTheDocumentedTypes`. The FileAssert test
`ApiMark_NuGetPackageContainsDocs` opens the NuGet package of the library and requires the landing page
`api/api.md` that names the `Linting` namespace, the pages of the `Linting` and `Help` namespaces, the page
of the `Linter` type, and a minimum number of pages below `api`. The FileAssert test
`Ste100MarkCore_PackageContents` requires the README, the icon, both license files, and the library for both
target frameworks. The build-time rule `ApiMarkEnforceDocs` fails the build of the library for a public item
without a documentation comment, so a package without complete documentation cannot be produced.
