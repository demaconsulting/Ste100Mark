### DiagnosticReporter

![Linting Structure](LintingView.svg)

#### Purpose

`DiagnosticReporter` formats a `LintResult` as a report and, on request, writes it to a writer of the
host. Its single responsibility is presentation: line-oriented text for human readers or one stable
JSON document for machine consumers, without performing any rule evaluation or exit-code decisions
itself. It is the only place that writes the reports, so the `ste100mark` tool and every library host
get exactly the same output. `DiagnosticReporter` is a public static class and is part of the public
API of the library, together with `ReportOptions`, `OutputFormat`, and the `IsJson` extension method
that this unit declares in `ReportOptions.cs` and `OutputFormat.cs`.

#### Data Model

**ReportOptions**: `public sealed class` with init-only properties, so an instance is immutable.

- `Format`: `OutputFormat` - default `Text`.
- `EmptySelectionAdvice`: `string` - the closing sentence of the text line for an empty file
  selection, which names how the host accepts an empty selection. The default,
  `DefaultEmptySelectionAdvice`, names `LinterOptions.AllowEmptySelection`; the tool sets the
  sentence that names `--allow-empty`. An empty or white-space value leaves the sentence out. Only the
  text report uses it.

**OutputFormat**: `public enum` - `Text`, `Json`, and `JsonDetailed`. The `IsJson` extension method
(`OutputFormatExtensions`) is `true` for the two JSON formats, so a host can keep its output channel
free of other text. An undefined value is written as `Text`.

**DetailedSchema**: `public const string` - `ste100mark-detailed/1`, the schema identifier of the
detailed document.

The following records are private and exist only to shape the JSON documents.

**JsonReport**: private record representing the JSON root object.

- `FilesChecked`: `int` - number of linted files.
- `NoFilesMatched`: `bool` - `true` only when the file selection matched zero files and the run
  was treated as a failure (that is, `AllowEmptySelection` was not set); disambiguates
  `FilesChecked == 0` for JSON consumers.
- `ErrorCount`: `int` - count of `Severity.Error` findings.
- `WarningCount`: `int` - count of `Severity.Warn` findings.
- `Files`: `IReadOnlyList<JsonFileEntry>` - every file the effective file selection resolved to,
  in evaluated order, so a caller can learn exactly which files were in scope without
  independently reimplementing the tool's glob/include/exclude resolution.
- `Diagnostics`: `IReadOnlyList<JsonDiagnostic>` - serialized diagnostic payload in produced
  order.

**JsonFileEntry**: private record representing one entry in `JsonReport.Files`.

- `Path`: `string` - relative path of the file, using forward slashes.
- `Status`: `string` - `"checked"` for every entry in the current schema. This field exists
  (rather than `Files` being a bare list of path strings) so a future release can add
  `"excluded"` entries - together with the exclusion reason - without a breaking schema change.

**JsonDiagnostic**: private record representing one serialized diagnostic.

- `File`: `string` - path from `Diagnostic.File`.
- `Line`: `int` - 1-based source line from `Diagnostic.Line`.
- `Column`: `int?` - optional 1-based source column from `Diagnostic.Column`.
- `RuleCode`: `string` - stable rule identifier from `Diagnostic.RuleCode`.
- `Severity`: `string` - lowercase text form of `Diagnostic.Severity`.
- `Message`: `string` - diagnostic message text.
- `Suggestion`: `string?` - optional suggested correction.
- `Citations`: `IReadOnlyList<JsonCitation>?` - optional structured dictionary citations from
  `Diagnostic.Citations`, `null` when the diagnostic has none. Present only for `STE100-DICT`
  findings with at least one real alternative term; gives callers the same information as
  `Suggestion` without needing to parse a formatted string.

**JsonCitation**: private record representing one entry in `JsonDiagnostic.Citations`.

- `Term`: `string` - the approved alternative term.
- `Pos`: `string` - the grammatical role (part of speech) the term is approved in, matching the
  wording used in `Suggestion`/`Message` (for example `"noun"`, `"verb"`, `"general"`).

**JsonReportContext**: source-generated `JsonSerializerContext` for reflection-free JSON
serialization.

**JsonDetailedReport**: private record for the root of the `json-detailed` document, separate
from `JsonReport` so the default schema is untouched.

- `Schema`: `string` - the constant `ste100mark-detailed/1`, written first.
- `ContextLines`: `int` - the number of context lines in effect, taken from `LintResult.ContextLines`.
- The remaining members repeat the `JsonReport` members (`filesChecked`, `noFilesMatched`,
  `errorCount`, `warningCount`, `files`, `diagnostics`) in the same order.

**JsonDetailedDiagnostic**: private record that repeats every `JsonDiagnostic` member, with
`column`, `suggestion` and `citations` always written (as `null` when empty) like the default
report, plus an optional `Detail` (`FindingDetail`) that is omitted when a diagnostic has none.

**JsonDetailedReportContext**: source-generated serializer context that omits null members
(`WhenWritingNull`); the three members above opt out of that with `JsonIgnore(Never)`.

#### Key Methods

**Format**: Formats a lint result as one string in the format that the options select.

- *Parameters*: `LintResult result` - the result to report; `ReportOptions? options` - the format
  and the wording of the empty-selection advice, or `null` for the text format with the default
  wording.
- *Returns*: `string` - the report. In the text format the lines are joined with
  `Environment.NewLine` and there is no trailing line break; in the JSON formats it is one JSON
  document.
- *Preconditions*: `result` is not null.
- *Postconditions*: Exactly one output path (`FormatText`, `FormatJson`, or `FormatJsonDetailed`) is
  executed. The method is pure: it performs no I/O and keeps no shared state.

**Write**: Writes the report to a writer.

- *Parameters*: `TextWriter writer`; `LintResult result`; `ReportOptions? options`.
- *Returns*: `void`.
- *Preconditions*: `writer` and `result` are not null.
- *Postconditions*: The same as `writer.WriteLine(Format(result, options))`. The whole report is built
  first and written in one call, so a JSON document is never interleaved with other output on the same
  stream. The writer is neither flushed nor disposed.

**FormatJsonDetailed**: Serializes the result to one pretty-printed document with the
`ste100mark-detailed/1` schema, the context-lines setting, every default diagnostic field and,
for each diagnostic that has one, its `detail` object. The detail is the `Diagnostic.Detail` that
`Linter` attached when `DetailedFindings` was set; a diagnostic without it, and every diagnostic of a
result that was linted without it, has no `detail` member.

**FormatText**: Emits one human-readable line per diagnostic followed by a summary line.

- *Parameters*: `LintResult result`; `ReportOptions options`.
- *Returns*: `string` - the lines joined with `Environment.NewLine`.
- *Postconditions*: Each diagnostic line contains location, uppercase severity, rule code,
  message, and optional suggestion. When `LintResult.NoFilesMatched` is `true`, the final line is a
  distinct failure statement instead of the ordinary summary, so it cannot be misread as a
  clean pass, and it ends with `EmptySelectionAdvice` unless that is empty; otherwise the
  "Checked N file(s): ... " summary line closes the report. Text
  mode does not enumerate individual checked files; only the JSON `files` array does, to
  avoid an unbounded per-file line count in console output for large repositories.

**FormatJson**: Serializes the result to one pretty-printed JSON document.

- *Parameters*: `LintResult result`.
- *Returns*: `string` - the JSON text.
- *Postconditions*: The text is one parseable JSON document with camelCase
  property names, summary counts (including `noFilesMatched`), the full `files` array (each
  entry `"checked"`), and every produced diagnostic.

#### Error Handling

`Format` and `Write` raise `ArgumentNullException` for a null result, and `Write` for a null writer.
`FormatJson` and `FormatJsonDetailed` do not catch `JsonSerializer` failures. `DiagnosticReporter` sets
no exit status itself; the host maps `LintResult.Outcome` to its own status after reporting. Because
the JSON report is built as one string and written in one call, the output stays a single JSON value.

#### Dependencies

- **LintResult**, **ReportOptions**, and **OutputFormat** - supply the data, the options, and the
  format. `LintResult` is declared with the `Linter` unit.
- **Diagnostic** and **Severity** - provide the source payload and summary counts.
- **FindingDetail** - the detail object serialized by the detailed format.
- **System.Text.Json** - serializes the stable JSON schema.

#### Callers

- **Program** (Ste100Mark) - writes the report of each run with `Format` and the option `Format` of
  the command line, with the advice that names `--allow-empty`.
- **Library hosts** - format or write the result of a `Linter` call.
