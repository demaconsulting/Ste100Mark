### DiagnosticReporter

![Linting Structure](LintingView.svg)

#### Purpose

`DiagnosticReporter` formats the aggregated findings from a lint run and writes them through
the host's `ILintRunContext` output channel. Its single responsibility is presentation: line-oriented console output
for human readers or one stable JSON document for machine consumers, without performing any
rule evaluation or exit-code decisions itself. The `OutputFormat` enum (`Text`, `Json`, and
`JsonDetailed`) and its `IsJson` extension method, which the host uses to select the format, are
declared in `OutputFormat.cs` and belong to this unit.

#### Data Model

**JsonReport**: private record representing the JSON root object.

- `FilesChecked`: `int` - number of linted files.
- `NoFilesMatched`: `bool` - `true` only when the file selection matched zero files and the run
  was treated as a failure (that is, `--allow-empty` was not specified); disambiguates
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
- `ContextLines`: `int` - the `--context-lines` value in effect.
- The remaining members repeat the `JsonReport` members (`filesChecked`, `noFilesMatched`,
  `errorCount`, `warningCount`, `files`, `diagnostics`) in the same order.

**JsonDetailedDiagnostic**: private record that repeats every `JsonDiagnostic` member, with
`column`, `suggestion` and `citations` always written (as `null` when empty) like the default
report, plus an optional `Detail` (`FindingDetail`) that is omitted when a diagnostic has none.

**JsonDetailedReportContext**: source-generated serializer context that omits null members
(`WhenWritingNull`); the three members above opt out of that with `JsonIgnore(Never)`.

#### Key Methods

**Report**: Chooses text, JSON or detailed JSON output based on `context.Format`.

- *Parameters*: `ILintRunContext context` - output target and format selector;
  `IReadOnlyList<Diagnostic> diagnostics` - aggregated findings; `IReadOnlyList<string> files` -
  relative paths of every file that was linted, in evaluated order; `bool noFilesMatched` -
  `true` when the file selection matched zero files and the run is being treated as a failure;
  `IReadOnlyList<FindingDetail?>? details` - optional, one entry per diagnostic, used only by
  the detailed format (ignored otherwise).
- *Returns*: `void`.
- *Preconditions*: `context`, `diagnostics`, and `files` are non-null.
- *Postconditions*: Exactly one output path (`WriteText`, `WriteJson` or `WriteJsonDetailed`) is
  executed.

**WriteJsonDetailed**: Serializes the findings to one pretty-printed document with the
`ste100mark-detailed/1` schema, the context-lines setting, every default diagnostic field and,
for each diagnostic that has one, its `detail` object. It is written in a single
`ILintRunContext.WriteLine` call like `WriteJson`.

**WriteText**: Emits one human-readable line per diagnostic followed by a summary line.

- *Parameters*: `ILintRunContext context`; `IReadOnlyList<Diagnostic> diagnostics`; `int filesChecked`;
  `bool noFilesMatched`.
- *Returns*: `void`.
- *Postconditions*: Each diagnostic line contains location, uppercase severity, rule code,
  message, and optional suggestion. When `noFilesMatched` is `true`, the final line is a
  distinct failure statement instead of the ordinary summary, so it cannot be misread as a
  clean pass; otherwise the existing "Checked N file(s): ... " summary line is unchanged. Text
  mode does not enumerate individual checked files; only `WriteJson`'s `files` array does, to
  avoid an unbounded per-file line count in console output for large repositories.

**WriteJson**: Serializes the findings to one pretty-printed JSON document and writes it in a
single `ILintRunContext.WriteLine` call.

- *Parameters*: `ILintRunContext context`; `IReadOnlyList<Diagnostic> diagnostics`;
  `IReadOnlyList<string> files`; `bool noFilesMatched`.
- *Returns*: `void`.
- *Postconditions*: Standard output contains one parseable JSON document with camelCase
  property names, summary counts (including `noFilesMatched`), the full `files` array (each
  entry `"checked"`), and every produced diagnostic.

#### Error Handling

`Report` and its helpers propagate `ArgumentNullException` for null required arguments.
`WriteJson` does not catch `JsonSerializer` failures. `DiagnosticReporter` does not set the
exit code itself; `Linter` remains responsible for calling `ILintRunContext.MarkFailure` or
`ILintRunContext.WriteError` after reporting. In JSON mode, the implementation buffers the full
document and writes it in one call so stdout remains a single JSON value.

#### Dependencies

- **ILintRunContext** and **OutputFormat** - determine where and how to write the report. The
  interface is declared with the `Linter` unit; the host implements it.
- **Diagnostic** and **Severity** - provide the source payload and summary counts.
- **FindingDetail** - the detail object serialized by the detailed format.
- **System.Text.Json** - serializes the stable JSON schema.

#### Callers

- **Linter** - reports the aggregated results of a lint run after all files are evaluated.
