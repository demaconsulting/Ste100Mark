# DemaConsulting.Ste100Mark.Core

`DemaConsulting.Ste100Mark.Core` is the lint engine of [Ste100Mark][repo], a prose linter that checks Markdown against
ASD-STE100 (Issue 9) Simplified Technical English rules. Use the library to lint Markdown from your own .NET program,
in process, without a subprocess. The [`ste100mark` command-line tool][tool] uses this same library, so the findings
and the JSON report are identical.

## Features

- Build the configuration in code, or load a `.ste100mark.yaml` from a file or from text.
- Lint Markdown strings, explicit files, or the files that the configuration selects.
- Get findings with a rule code, severity, file, line, and column, and the same pass or fail decision as the tool.
- Write the text or JSON report that the tool writes.
- Show the Ste100Mark help topics from your own help system.
- Reuse one immutable linter safely from many threads.
- Confine every file that the linter reads, the configuration files too, to the folders of one FileScope `Scope`.

## Installation

```bash
dotnet add package DemaConsulting.Ste100Mark.Core
```

The package targets `net10.0` and `net11.0`.

## Quick Start

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

// The configuration, built in code (or use Linter.FromConfigFile to load a .ste100mark.yaml).
var config = new LintConfig { DefaultMode = LintMode.Procedure };
config.Include.Add("docs/**/*.md");

// Create one linter and reuse it: the first dictionary check loads the part-of-speech data.
var linter = new Linter(config, new LinterOptions { Strict = true });

// Lint a string, or the files that the configuration selects.
LintResult one = linter.Lint("Do not utilize the tool.", "docs/guide.md");
LintResult all = linter.LintConfiguredFiles("C:/work/project");

// Write the same report as the tool, and use the outcome as the exit code.
Console.WriteLine(DiagnosticReporter.Format(all, new ReportOptions { Format = OutputFormat.Json }));
return (int)all.Outcome;
```

## Confining the Files That Are Read

By default the linter reads any file that a path or a configuration names. Pass a contained
[`Scope`](https://www.nuget.org/packages/DemaConsulting.FileScope) of the `DemaConsulting.FileScope` package once, in
`LinterOptions.Scope`, and every read goes through it: the configuration file, the dictionary, glossary, and
deprecated-terms files, the files that `include` and `exclude` select, and the documents. A path outside the roots
(absolute, with `..`, or through a link), a hard-linked file, and a `${VAR}` reference in a glossary path raise a
`LintConfigurationException` that names the path. You own the scope; the linter never disposes it.

```csharp
using DemaConsulting.FileScope;
using DemaConsulting.Ste100Mark.Core.Linting;

using var scope = Scope.Contained("C:/work/project", ["C:/work/project"]);
var linter = Linter.FromDirectory("C:/work/project", new LinterOptions { Scope = scope });
LintResult result = linter.LintConfiguredFiles();
```

## Outcome, Exit Codes, and Several Results

`LintResult.Outcome` is the exit code of the tool: `Success` is 0 (no error findings, and in strict mode no warnings),
`Failed` is 1, and `NoFilesMatched` is 2 (the selection matched no file and `AllowEmptySelection` was not set). Strict
mode only changes the outcome: a warning keeps its `Warn` severity in the findings and the reports.

The tool makes one run, so it never combines results. A program that lints in several calls gets one `LintResult` for
each call, and there is no method that merges them. The decision that one run over all the documents would give is:
`Failed` when any result is `Failed`; otherwise `NoFilesMatched` when every result is `NoFilesMatched` (nothing at all
was checked); otherwise `Success`. Write one report for each result, or lint the configured files and the explicit
files in one `LintFiles` call to get one report:

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

string root = "C:/work/project";
Linter linter = Linter.FromDirectory(root, new LinterOptions { Strict = true });

// Several calls, one result each.
var results = new List<LintResult>
{
    linter.LintConfiguredFiles(root),
    linter.LintFiles(["generated/**/*.md"], root),
    linter.Lint("Close the valve.", "release-notes.md")
};

// One decision for all of them, and one report for each.
LintOutcome outcome =
    results.Any(r => r.Outcome == LintOutcome.Failed) ? LintOutcome.Failed
    : results.All(r => r.Outcome == LintOutcome.NoFilesMatched) ? LintOutcome.NoFilesMatched
    : LintOutcome.Success;

foreach (LintResult result in results)
{
    Console.WriteLine(DiagnosticReporter.Format(result));
}

return (int)outcome;
```

## Rules and Severities

Each finding has a rule code and a severity, `Error` or `Warn`. `RuleCatalogEntry.Title` is the one-line description of
a rule. The longer explanation is in the `rules` help topic (`Ste100MarkHelp.Catalog.Find("rules")`, with the children
`rules/length`, `rules/punctuation`, `rules/dictionary`, and `rules/verbs`). `RuleCatalog.Entries` lists the codes, and
this table has the default severity of each code and the setting that changes it:

| Code | Kind | Severity | Setting that changes it | Meaning |
| --- | --- | --- | --- | --- |
| `STE100-4.1` | official | Error | `MaxWordsProcedure`, `MaxWordsDescriptive` | Sentence has too many words |
| `STE100-8.1` | official | Error | `AllowSemicolons` | Semicolon |
| `STE100-4.2` | official | Error | `AllowContractions` | Contraction |
| `STE100-DICT` | mechanical | Error | `Dictionary.Enabled`, `Allow`, `Ignore` | Dictionary or deprecated term |
| `STE100-ADV-PARA` | advisory | Warn, fixed | `MaxSentencesParagraph` (0 is off) | Paragraph has too many sentences |
| `STE100-ADV-PASSIVE` | advisory | Warn | `PassiveVoice` | Possible passive voice |
| `STE100-ADV-COMPLEXVERB` | advisory | Warn | `ComplexVerb` | Perfect or modal-perfect tense |
| `STE100-ADV-INGFORM` | advisory | Warn | `IngForm` | `-ing` word used as a verb |

`PassiveVoice`, `ComplexVerb`, and `IngForm` take `Severity.Off`, `Severity.Warn`, or `Severity.Error`. The default
limits are 20 words (procedure mode), 25 words (descriptive mode), and 6 sentences for a paragraph.

## Profiles and Modes

A profile matches the display path of a document: the display path that you give to `Lint`, or the path of a file
relative to the base directory of the run, with forward slashes. The mode of a document is the `Mode` of the first
profile, in declaration order, that matches and has a mode; otherwise `DefaultMode`. A matching profile without a mode
only adds its rule and dictionary changes. The mode only selects the sentence limit, and the message of a `STE100-4.1`
finding names it ("for procedure mode"). A `LintResult` has no property for the mode.

## Glossary and Deprecated Terms

A glossary file is a YAML map of approved terms. A value is a plain definition, or a map with `definition`, `pos`,
`variants`, and `visible`. A deprecated-terms file is a map of old terms, each with `use` and an optional `where`:

```yaml
# glossary.yaml
Zorbix: The brand name of the pump.
hydraulic accumulator:
  definition: A vessel that stores fluid under pressure.
  pos: noun
  variants: [hydraulic accumulators]
bleed:
  definition: To release trapped air from a hydraulic line.
  pos: [verb, noun]
```

```yaml
# deprecated.yaml
Product A:
  use: Product B
  where: Documents before the 2.0 release.
```

Name them in the configuration with `dictionary: { glossary-file: glossary.yaml, deprecated-file: deprecated.yaml }`,
or in code with `config.Dictionary.GlossaryFiles.Add("glossary.yaml")` and
`config.Dictionary.DeprecatedFiles.Add("deprecated.yaml")`. The API reference page of `DictionaryConfig` has a complete
example that writes both files and lints a string.

## Help Topics

`Ste100MarkHelp.Catalog` holds the help topics of the library. `Roots` has only the top-level topics; `Cards` has every
topic, children included. A host that has its own help cards imports `Ste100MarkHelp.Source` into its own source; the
`DemaConsulting.Ste100Mark.Core.Help` page of the API reference has the complete recipe.

```csharp
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.Ste100Mark.Core.Help;

foreach (HelpCard topic in Ste100MarkHelp.Catalog.Cards)
{
    Console.WriteLine($"{topic.Id}: {topic.Summary}");
}
```

## API Reference

The package ships the API reference, with examples and remarks for every public item, in its `api/` folder: start with
`api/api.md`. A problem in a configuration, dictionary, or glossary raises a `LintConfigurationException`. For a value
of the wrong type in a configuration file, its message names the value, the line and column, and the text of that line
of the YAML.

## License

Ste100Mark is licensed under the MIT License. The package also carries data of third-party works that are licensed under
other terms: see the `PACKAGE-LICENSE.md` and `THIRD-PARTY-NOTICES.md` files in the package.

[repo]: https://github.com/demaconsulting/Ste100Mark
[tool]: https://www.nuget.org/packages/DemaConsulting.Ste100Mark
