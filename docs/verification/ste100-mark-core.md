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
run against the NuGet package that `dotnet pack` writes in the CI build job: `ApiMark_NuGetPackageContainsDocs`,
`ApiMark_GeneratesTypeAndMemberPages`, `ApiMark_EnforcesDocsAndPackageBuilt`, and
`Ste100MarkCore_PackageContents`. The `ApiMarkEnforceDocs` setting of the library project adds a
build-time check: a public item without a documentation comment fails the build of the library.

The Linting and Help subsystem verification covers the units and the details of each rule and of each
card. The system tests here prove that the observable capabilities of the library work together.

## Test Environment

The tests run on .NET 10.0 and .NET 11.0 across Windows, Linux, and macOS in the CI matrix. They
need no network access. The system tests need no files outside the temporary working directory. The tests belong to
the "Sequential" collection because they change the current directory and redirect the console,
which are process-wide. The FileAssert package tests are a separate environment: they run only in the CI build
job, after the packing step, because they read the NuGet package of the library and the project file of the
library from the build output; they are not run by the unit test project.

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
- The detailed JSON report adds the schema identifier and the detail of dictionary findings (sentence, context,
  match, tagger, confidence, suggestions, and suppression hints), and the default reports carry neither.
- An error finding fails the run, a warn finding fails it only in strict mode, and the reported
  severity does not change.
- The rule catalog is one JSON array that lists every rule code of the library, once and in order, with the
  title, classification, suggestion kind, and modes of each rule.
- A configuration that is built in code gives the findings of its YAML text and YAML file equivalents, and a
  configuration that is loaded from a YAML file selects only the files that the file names.
- A canceled token stops a file run, a caller-supplied contained scope refuses a path outside its folder, and a
  malformed file pattern is an error.
- A Markdown string is linted with a display path, and its findings carry that path and the line.
- A report that is written from the result of the library is the report of the tool, and the outcome of the
  result gives the pass or fail decision.
- Every problem in a configuration raises `LintConfigurationException`, which names the file of a missing
  file, an invalid value, and a glossary term without a definition.
- One linter that is shared by several threads gives every thread the report of a sequential run.
- The library help catalog has the six library topics as its roots and renders a library card, and a host
  source that imports the library source layers its own topic and an overlay on the library topics.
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

**Ste100MarkCore-System-Configuration**, **-ExplicitFile**, **-Profiles**, **-InvalidProfile**, and
**-MissingFile**: Five requirements, and the scenarios that verify them. An explicit
configuration file path selects a configuration that disallows "perform": the run with the explicit path
fails with a dictionary finding, and the run without any configuration is clean. This is tested by
`Ste100MarkCore_Configuration_ExplicitConfigFile_AppliesSettings`, which verifies both the loading of the
file and the use of the explicit path. A 22-word sentence in two
files, with a procedure-mode profile for one folder, is reported only for the file in that folder.
This is tested by `Ste100MarkCore_Configuration_ProfileGlob_AppliesModeToMatchingFilesOnly`. A profile glob
that is not valid raises `LintConfigurationException` when the configuration is loaded; this is tested by
`Ste100MarkCore_FileSelection_MalformedPattern_ThrowsLintConfigurationException`. An
explicit configuration path that does not exist fails the run with exit code 1 and names the
file. This is tested by `Ste100MarkCore_Configuration_MissingConfigFile_ReportsErrorAndFails`, and the file
that is named in the exception is verified by
`Ste100MarkCore_Configuration_MainErrorPaths_ReportTheFileAndTheProblem`.

**Ste100MarkCore-System-FileSelection**: Six scenarios cover the file selection. A positional
glob for one folder replaces a configured `include` list: only the two files of the folder are
checked, and the other file is not. This is tested by
`Ste100MarkCore_FileSelection_PositionalGlob_ChecksMatchingFilesOnly`. A positional glob for all
Markdown files followed by a `!` glob for one folder checks the files outside that folder only.
This is tested by `Ste100MarkCore_FileSelection_NegatedPositionalGlob_ExcludesMatchingFiles`. A
glob that matches nothing
gives the distinct exit code 2 and `noFilesMatched: true` in the JSON report. This is tested by
`Ste100MarkCore_FileSelection_NoMatchingFiles_ReturnsNoFilesMatchedExitCode`. The same glob with
the permission to accept an empty selection gives exit code 0. This is tested by
`Ste100MarkCore_FileSelection_NoMatchingFilesWithAllowEmpty_Succeeds`. A malformed pattern, `docs/**x/*.md`,
is given as a positional pattern, as an `include` entry of the configuration, and as a profile glob. Each
raises `LintConfigurationException` that names the pattern, and none gives an empty selection. This is tested
by `Ste100MarkCore_FileSelection_MalformedPattern_ThrowsLintConfigurationException`.

**Ste100MarkCore-System-Reporting**: Two scenarios cover the report formats. A file with one
semicolon violation gives the text line `doc.md:3: [ERROR] STE100-8.1` and the summary line
`Checked 1 file(s): 1 error(s), 0 warning(s).` This is tested by
`Ste100MarkCore_Reporting_TextFormat_WritesFindingLinesAndSummary`. Two files, one with a
violation, give one JSON document with two checked files, one error, and one diagnostic. This is
tested by `Ste100MarkCore_Reporting_JsonFormat_WritesSingleDocumentListingCheckedFiles`.

**Ste100MarkCore-System-DetailedReporting**: Two scenarios cover the detailed report. A dictionary
finding for the verb "perform" linted with the detailed JSON format and one context line gives the schema
identifier `ste100mark-detailed/1`, the sentence of the finding, and three context lines. The match evidence
names the flagged text `perform`, the term, the form `base`, the sense `verb`, and the alternative
"carry out". The tagger evidence has the tag, the confidence, the threshold, whether the threshold was met,
and the outcome. The confidence has one of the classes `certain`, `probable`, or `doubtful` with its reason.
The suggestion is "carry out", and the suppression hints have the warning and an `allow` option whose snippet
names `perform`. This is tested by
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

**Ste100MarkCore-System-RuleCatalog**: The catalog is read as `RuleCatalog.Entries` and serialized with
`RuleCatalog.ToJson`. The entries are the eight rule codes `STE100-4.1`, `STE100-8.1`, `STE100-4.2`,
`STE100-DICT`, `STE100-ADV-PARA`, `STE100-ADV-PASSIVE`, `STE100-ADV-COMPLEXVERB`, and `STE100-ADV-INGFORM`,
once each and in this order, and no other code. Each entry has the expected title, the classification
(`official`, `mechanical`, or `advisory`), the suggestion kind (`advice` or `citationForm`), and both modes.
The JSON is one array of eight objects that have exactly the members `code`, `title`, `classification`,
`suggestionKind`, and `modes`, with the same values. This scenario is tested by
`Ste100MarkCore_RuleCatalog_ListsEveryRuleWithItsCompleteMetadata`.

**Ste100MarkCore-System-LibraryConfiguration**: Three scenarios cover the routes of the
configuration of a host application. A `LintConfig` that is built in code disallows "perform" with
the alternative "carry out" and does not use the embedded dictionary. A `Linter` that is created from
it lints a string, and the one finding has the dictionary rule code and the suggestion "carry out". This is
tested by `Ste100MarkCore_Library_StringLintedWithCodeConfiguration_ReportsFindingsAndOutcome`. A project
has a `.ste100mark.yaml` that includes only the `docs` folder and disallows "perform". A linter that
`Linter.FromDirectory` creates from the folder lints the configured files, and only the file in `docs` is
checked and reported. This is tested by
`Ste100MarkCore_Library_FilesLintedWithYamlConfiguration_ReportsSelectedFilesAsJson`. The same settings
(procedure mode, a word limit of 8, semicolons allowed, passive voice as an error, and the dictionary
entry) are written in code, as YAML text, and as a YAML file; one document is linted by the three linters,
and the three JSON reports are identical and show the settings at work. This is tested by
`Ste100MarkCore_Configuration_CodeYamlTextAndYamlFile_GiveTheSameDiagnostics`. The equivalence of every
other setting of the schema is verified in the Linting subsystem verification.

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
`Ste100MarkCore_FileSelection_PositionalGlob_ChecksMatchingFilesOnly`. A token that is already canceled
stops each of the four file methods (the two overloads of `LintFiles` and of `LintConfiguredFiles`) with
`OperationCanceledException`, and the same call finishes with a token that is not canceled. This is tested by
`Ste100MarkCore_Library_CanceledToken_StopsFileRunsWithOperationCanceledException`. A contained scope for one
folder lints the file inside the folder through both scope overloads and reports its finding, and a path
outside the folder raises `LintConfigurationException`. This is tested by
`Ste100MarkCore_Library_CallerSuppliedScope_LintsInsideAndRefusesOutside`. The base directory and the other
argument errors are verified in the Linting subsystem verification.

**Ste100MarkCore-System-ConfinedFileAccess**: A host passes one contained scope in the options. A project folder
that is the only root holds a configuration file, its dictionary, and a document, and the linter that
`Linter.FromDirectory` creates from the folder reads all three through the scope and reports the dictionary
finding. A second configuration folder below the root names a dictionary outside the root with `../../`, and the
linter that is created from it with the same scope raises `LintConfigurationException` that says the file is
refused and names the path as written, while the same folder without a scope reads the dictionary and reports the
finding. This is tested by `Ste100MarkCore_ConfinedLinter_OptionsScope_ReadsInsideAndRefusesDictionaryOutside`. A
trusted scope in the options gives the same report as no scope, as shown by
`Linter_LintFiles_TrustedOptionsScope_GivesSameReportAsNoScope`. The refusals for each kind of file and of path are
verified in the Linting subsystem verification.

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
is tested by `Ste100MarkCore_Library_InvalidConfiguration_ThrowsLintConfigurationException`. A second
scenario checks the metadata of the exception for the main error paths: a missing file carries its path and
names it in the message; a file with the invalid value `default-mode: nonsense` carries the path of the
file and names the value; an inline glossary term with an empty definition carries the path of the
configuration file and names the term; and a term with an empty definition in a glossary file carries the
path of that file. This is tested by `Ste100MarkCore_Configuration_MainErrorPaths_ReportTheFileAndTheProblem`.
The position of a YAML parse error is verified in the Linting subsystem verification.

**Ste100MarkCore-System-ThreadSafeReuse**: One linter lints the same document, which has a dictionary
finding, a contraction, and a semicolon, from 16 calls on 8 parallel workers, and the report of every call
equals the report of the sequential run. This scenario is tested by
`Ste100MarkCore_Library_SharedLinter_ConcurrentCallsGiveTheSameReport`. The immutability of the linter and
the parallel use of the file methods are verified in the Linting subsystem verification.

**Ste100MarkCore-System-Help**: Two scenarios cover the help. The help catalog that the library ships has
exactly the six library topics `rules`, `configuration`, `dictionaries`, `suppressions`, `output`, and
`library` as its roots, in this order, the `rules` topic has the four subtopics `rules/dictionary`,
`rules/length`, `rules/punctuation`, and `rules/verbs`, and the card on library use renders as text and names
`Linter`, without any card of a host. This scenario is tested by
`Ste100MarkCore_Help_LibraryCatalog_ListsTheLibraryTopicsAndRendersALibraryCard`. A host source that imports
`Ste100MarkHelp.Source` adds an overlay for the `rules` topic and a topic of its own, and one catalog is built
with `Ste100MarkHelp.Configure`. The `rules` topic renders with the library text first and the text of the
host after it, the topic of the host is a new root after the six library roots, and the library catalog has
neither the overlay nor the topic of the host. This is tested by
`Ste100MarkCore_Help_HostSourceImportingLibrarySource_RendersALayeredTopic`. The cards, the tokens, and the
composition errors are verified in the Help subsystem verification, and the composition of the cards of the
tool with the cards of the library is verified in the tests of the `HelpCommand` unit.

**Ste100MarkCore-System-ApiReference**: Four checks cover the API reference. The exported types of the
library assembly are listed and compared with the documented set of public types of the `Linting` and
`Help` namespaces, so no type leaves the internal engine by accident. This is tested by
`Ste100MarkCore_Library_PublicSurface_ExportsExactlyTheDocumentedTypes`. The FileAssert test
`ApiMark_NuGetPackageContainsDocs` opens the NuGet package of the library and requires the landing page
`api/api.md` that names the `Linting` namespace and the pages of the `Linting` and `Help` namespaces. The
FileAssert test `ApiMark_EnforcesDocsAndPackageBuilt` requires that the project file of the library sets
`ApiMarkEnforceDocs` to `Public` with the severity `Error`, and that the build produced the package; the
build-time rule fails the build of the library for a public item without a documentation comment, so a
package without complete documentation cannot be produced. The FileAssert test
`Ste100MarkCore_PackageContents` requires the README, the icon, both license files, and the library for both
target frameworks.
