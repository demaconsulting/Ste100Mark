### Severity

![Linting Structure](LintingView.svg)

#### Purpose

`Severity` defines the three allowed enforcement levels shared by lint configuration and
diagnostics. Its single responsibility is to let the subsystem distinguish disabled checks,
advisory findings, and build-breaking failures in a closed, exhaustively switchable set that
`LintConfig`, `StructuralRules`, `LintResult`, and `DiagnosticReporter` can all interpret
consistently. The enum is part of the public API of the library, because the configuration model and
the diagnostics use it.

#### Data Model

**Enum type**: `public enum Severity`.

- `Off` - disables a check entirely so no diagnostics are produced for it.
- `Warn` - reports findings without failing the run unless `LinterOptions.Strict` is set.
- `Error` - reports findings that always fail the run.

The enum is intentionally closed to these three values because the subsystem only needs one
disabled state plus two reporting severities, and exhaustive switching over these members
keeps the exit-code and formatting logic straightforward.

#### Key Methods

N/A - `Severity` is an enum and exposes no behavior beyond its named values.

#### Error Handling

N/A - `Severity` performs no validation, I/O, or exception handling.

#### Dependencies

- **.NET BCL** - enum support only.

#### Callers

- **LintConfig** - uses `Severity` for advisory rule configuration.
- **Diagnostic** - stores the effective severity for each finding.
- **StructuralRules** - emits configured severities for advisory findings.
- **LintResult** - counts the findings of each severity and uses `Warn` and `Error` to derive the
  outcome.
- **DiagnosticReporter** - renders severity text into text and JSON output.
