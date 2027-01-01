`DemaConsulting.Ste100Mark.Core` lints Markdown prose against ASD-STE100 (Issue 9) Simplified Technical English rules,
in process, from your own .NET program. It is the lint engine of the `ste100mark` tool, so the findings and the reports
are identical.

Use it in five steps: build a `LintConfig` in code or load a `.ste100mark.yaml`, create one `Linter`, lint a Markdown
string or files, write the report with `DiagnosticReporter`, and use `LintResult.Outcome` as the pass or fail decision.
A `Linter` is immutable and safe to share across threads, so create it once and reuse it. A problem in a configuration,
dictionary, or glossary raises a `LintConfigurationException`. A host that must not read outside some folders passes a
contained FileScope `Scope` in `LinterOptions.Scope`, and the linter reads every file through it.

Where to find the answers to common questions: the remarks of `LintResult` say how to combine several results into one
pass or fail decision and one report; `LintConfig.DefaultMode` and `Profile` say which writing mode applies to a
document; `RuleCatalog` has the table of every rule code with its default severity and the setting that changes it;
`DictionaryConfig` has a complete example of a glossary file and a deprecated-terms file; and the remarks of
`Ste100MarkHelp` and the `Help` namespace show how to list every help topic and how to add the cards of a host.

Every rule code with its default severity and the setting that changes it (a finding has the severity `Error` or
`Warn`; `RuleCatalogEntry.Title` is the one-line description, and the `rules` help topic has the longer explanation).
Strict mode does not change a severity: it only makes `LintResult.Outcome` `Failed` when a warning exists.

| Code | Kind | Severity | Setting that changes it |
| --- | --- | --- | --- |
| `STE100-4.1` | official | Error | `MaxWordsProcedure`, `MaxWordsDescriptive` |
| `STE100-8.1` | official | Error | `AllowSemicolons` |
| `STE100-4.2` | official | Error | `AllowContractions` |
| `STE100-DICT` | mechanical | Error | `Dictionary.Enabled`, `Allow`, `Ignore` |
| `STE100-ADV-PARA` | advisory | Warn, fixed | `MaxSentencesParagraph` (0 is off) |
| `STE100-ADV-PASSIVE` | advisory | Warn | `PassiveVoice` |
| `STE100-ADV-COMPLEXVERB` | advisory | Warn | `ComplexVerb` |
| `STE100-ADV-INGFORM` | advisory | Warn | `IngForm` |

Read next:

- [`DemaConsulting.Ste100Mark.Core.Linting`](DemaConsulting.Ste100Mark.Core.Linting.md): the linter, the configuration,
  the findings, the rule catalog, and the reports. It has the full example.
- [`DemaConsulting.Ste100Mark.Core.Help`](DemaConsulting.Ste100Mark.Core.Help.md): the Ste100Mark help topics, to show
  in your own help system.
