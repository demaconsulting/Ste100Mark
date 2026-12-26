### Diagnostic

![Linting Structure](LintingView.svg)

#### Purpose

`Diagnostic` is the immutable data-transfer record for one lint finding. Its single
responsibility is to carry rule output unchanged from the producing rule engine to the
`LintResult` and the reporter, so the subsystem can aggregate, compare, count, and serialize findings
without any later mutation. `Diagnostic`, with `DictionaryCitation`, is part of the public API of the
library: a host reads the findings of a `LintResult` as `Diagnostic` values.

#### Data Model

**Record type**: `public sealed record Diagnostic(
string File,
int Line,
int? Column,
string RuleCode,
Severity Severity,
string Message,
string? Suggestion,
IReadOnlyList<DictionaryCitation>? Citations = null)`, with the init-only members
`FindingDetail? Detail` (public) and `DictionaryEvidence? Evidence` (internal).

- `File`: `string` - the display path reported to the user: the path relative to the base directory
  of the call for a file, or the display path that the caller gave for a string.
- `Line`: `int` - 1-based source line number where the finding begins.
- `Column`: `int?` - 1-based source column number, or `null` when the producing rule has no
  column-level location.
- `RuleCode`: `string` - stable identifier such as `STE100-4.1` or `STE100-DICT`.
- `Severity`: `Severity` - effective enforcement level of the finding.
- `Message`: `string` - human-readable explanation of the problem.
- `Suggestion`: `string?` - optional suggested correction.
- `Citations`: `IReadOnlyList<DictionaryCitation>?` - optional trailing field, defaulting to
  `null`, carrying structured approved-term citations backing `Suggestion`. Populated only by
  `DictionaryChecker` for `STE100-DICT` findings that have at least one real alternative term;
  `null` for every other rule, for a purely self-referential dictionary sense, and for a
  dictionary sense/candidate with no alternatives at all. Additive alongside `Suggestion`
  (which is unchanged) rather than a replacement, so a consumer can use structured term/
  part-of-speech data instead of parsing it back out of prose, without breaking existing
  text-mode/JSON consumers of `Suggestion`. The record copies the supplied list into a read-only
  snapshot when it is created (the same applies to a list set with `with`), so a change to the
  caller's list never changes the diagnostic.
- `Evidence`: `DictionaryEvidence?` - internal init-only member, defaulting to `null`, carrying the
  raw evidence for a dictionary finding. `DictionaryChecker` sets it only when detail collection
  is requested (`LinterOptions.DetailedFindings`); `FindingDetail.Build` turns it into the public
  `Detail`, and `Linter` then clears it so that a result does not keep the prose segments alive. It is
  never written by the text or default JSON output and is not visible to a library host.
- `Detail`: `FindingDetail?` - public init-only member, `null` unless detailed findings were
  requested and the finding is a dictionary finding. The `json-detailed` report serializes it.

**DictionaryCitation**: `public sealed record DictionaryCitation(string Term, string Pos)` -
one structured approved-term citation backing a `Diagnostic.Citations` list.

- `Term`: `string` - the approved replacement term (for example `"GIVE"`).
- `Pos`: `string` - the grammatical role the term is approved in, rendered the same way as
  `Diagnostic.Message`'s part-of-speech wording (for example `"noun"`, `"verb"`, or `"general"`
  for a role-independent term).

The record relies on compiler-generated immutability and value-based equality, which the
subsystem uses for predictable aggregation and simple test assertions.

#### Key Methods

N/A - `Diagnostic` is a record type with compiler-generated constructor, deconstruction,
equality, and formatting behavior only. It defines no custom methods.

#### Error Handling

`Diagnostic` performs no validation of constructor arguments and no I/O. Producers are
responsible for supplying already-resolved display paths, line numbers, rule codes, severities,
messages, and suggestions. The record is immutable and can be shared across threads.

#### Dependencies

- **Severity** - stores the finding severity.
- **DictionaryCitation** - structured payload type for the optional `Citations` field.
- **.NET record support** - provides immutability and value-based equality semantics.

#### Callers

- **StructuralRules** - creates diagnostics for sentence, punctuation, contraction, and
  advisory findings.
- **DictionaryChecker** - creates diagnostics for disallowed dictionary terms.
- **Linter** - aggregates diagnostics into the `LintResult`, which counts the severities and derives
  the outcome.
- **DiagnosticReporter** - formats diagnostics for text and JSON output.
- **Library hosts** - read the diagnostics of a `LintResult`.
