`DemaConsulting.Ste100Mark.Core` lints Markdown prose against ASD-STE100 (Issue 9) Simplified Technical English rules,
in process, from your own .NET program. It is the lint engine of the `ste100mark` tool, so the findings and the reports
are identical.

Use it in five steps: build a `LintConfig` in code or load a `.ste100mark.yaml`, create one `Linter`, lint a Markdown
string or files, write the report with `DiagnosticReporter`, and use `LintResult.Outcome` as the pass or fail decision.
A `Linter` is immutable and safe to share across threads, so create it once and reuse it. A problem in a configuration,
dictionary, or glossary raises a `LintConfigurationException`.

Read next:

- [`DemaConsulting.Ste100Mark.Core.Linting`](DemaConsulting.Ste100Mark.Core.Linting.md): the linter, the configuration,
  the findings, the rule catalog, and the reports. It has the full example.
- [`DemaConsulting.Ste100Mark.Core.Help`](DemaConsulting.Ste100Mark.Core.Help.md): the Ste100Mark help topics, to show
  in your own help system.
