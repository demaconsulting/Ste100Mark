# Library

The lint engine of the `ste100mark` tool is also a library, `DemaConsulting.Ste100Mark.Core`, so a .NET program can
lint Markdown in process, without a subprocess. The library gives the same findings, the same text and JSON reports,
and the same pass or fail decision as the tool, because the tool uses this library. This chapter explains how to use
it. The API reference, with remarks and an example for every public item, is in the package itself.

## Installation

Add the package to a project that targets `net10.0` or `net11.0`:

```bash
dotnet add package DemaConsulting.Ste100Mark.Core
```

The package page is <https://www.nuget.org/packages/DemaConsulting.Ste100Mark.Core>. The package contains the API
reference in its `api/` folder: start with `api/api.md`, which links to one page for each namespace
(`DemaConsulting.Ste100Mark.Core.Linting` and `DemaConsulting.Ste100Mark.Core.Help`). The package also carries the
`PACKAGE-LICENSE.md` and `THIRD-PARTY-NOTICES.md` files for the part-of-speech data that the linter uses.

## Overview

Use the library in five steps:

1. Build a `LintConfig` in code, or load a `.ste100mark.yaml`.
2. Create one `Linter` from the configuration, and reuse it.
3. Lint a Markdown string, explicit files, or the files that the configuration selects. Each call returns a
   `LintResult`.
4. Write the report with `DiagnosticReporter`, or read the `Diagnostic` objects.
5. Use `LintResult.Outcome` as the pass or fail decision.

All the types are in the `DemaConsulting.Ste100Mark.Core.Linting` namespace, except the help class
`Ste100MarkHelp`, which is in `DemaConsulting.Ste100Mark.Core.Help`.

## Configuration in Code

Create a `LintConfig` and set its properties. Each key of the `.ste100mark.yaml` file is a property, so a configuration
in code can express everything that the YAML file can express: `Include`, `Exclude`, `DefaultMode`, `Profiles`,
`Rules`, and `Dictionary` (with the dictionary file, allow and ignore lists, the inline glossary, and the glossary and
deprecated-terms files). The options that are not part of the YAML file, such as strict mode, are in `LinterOptions`.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

var config = new LintConfig { DefaultMode = LintMode.Descriptive };
config.Include.Add("docs/**/*.md");
config.Exclude.Add("docs/**/generated/**");
config.Rules.MaxWordsDescriptive = 25;
config.Rules.PassiveVoice = Severity.Off;
config.Profiles.Add(new Profile
{
    Glob = "docs/procedures/**/*.md",
    Mode = LintMode.Procedure,
    Rules = new RulesOverride { MaxWordsProcedure = 18 }
});
config.Dictionary.Allow.Add("utilize");
config.Dictionary.Glossary["Zorbix"] = new GlossaryEntry("The control unit of Product A.")
{
    PartsOfSpeech = { GlossaryPartOfSpeech.ProperNoun }
};

var linter = new Linter(config, new LinterOptions { Strict = true });
```

The `Linter` constructor copies the configuration and the options, so later changes to your `LintConfig` do not change
an existing linter. When `dictionary.enabled` is `true` (the default), the constructor also reads and validates every
dictionary, glossary, and deprecated-terms file that the configuration names, so a bad configuration fails at that
point, and not later during a lint run. When `dictionary.enabled` is `false` (`config.Dictionary.Enabled`), the
constructor loads none of these files and does not validate them.

`LinterOptions` has these init-only properties:

- `Strict`: warnings fail the run (see *Outcome and Exit Codes* below).
- `AllowEmptySelection`: a file selection that matches no file is not an error.
- `DetailedFindings` and `ContextLines`: add the evidence for the `json-detailed` report to the dictionary findings.
- `ConfigDirectory`: the folder against which relative dictionary and glossary paths resolve. The default is the
  current directory.
- `Scope`: a FileScope `Scope` through which the linter reads every file. The default is `null`, a trusted scope that
  reads any path (see *Restricting the Folders That Are Read* below).

## Configuration From YAML

Load a `.ste100mark.yaml` with one of the factory methods of `Linter`. They set the `ConfigDirectory` for you, so
relative paths in the file resolve against the folder of the file.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

// From a file.
Linter fromFile = Linter.FromConfigFile("C:/work/project/.ste100mark.yaml");

// From a folder: the .ste100mark.yaml of that folder, or the defaults when it has none.
Linter fromDirectory = Linter.FromDirectory("C:/work/project");

// From YAML text, with the folder that anchors the relative paths in the text.
Linter fromText = Linter.FromYaml(
    """
    include: [docs/**/*.md]
    default-mode: procedure
    rules:
      max-words-procedure: 18
    """,
    "C:/work/project");
```

`Linter.FromDirectory` searches only the folder that you name, and never its parents, like the tool. To read the
configuration and change it before you create the linter, use `LintConfig.FromFile` or `LintConfig.FromYaml`:

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

LintConfig config = LintConfig.FromYaml("default-mode: procedure");
config.Include.Add("README.md");
var linter = new Linter(config, new LinterOptions { ConfigDirectory = "C:/work/project" });
```

A configuration in code and the equivalent YAML text give the same lint results. The Configuration File section of this
guide describes every key of the YAML file. The linter loads the files that the configuration names, and expands
`${VAR}` references in the glossary and deprecated-terms paths from the environment, like the tool.

## Glossary and Deprecated Terms

A glossary pins the product names and domain terms of a project, so that the dictionary check never reports them and the
part-of-speech tagger uses the part of speech that you give. A deprecated-terms file reports a retired term with the
term to use instead. Both are YAML files that the `glossary-file` and `deprecated-file` keys of the `dictionary`
section name (in code, `DictionaryConfig.GlossaryFiles` and `DictionaryConfig.DeprecatedFiles`); the inline `glossary`
section (in code, `DictionaryConfig.Glossary`) takes the same entries.

A glossary file is a map. Each key is an approved term. Each value is the definition as a plain string, or a map with
`definition` (required), `pos` (`noun`, `verb`, `adjective`, `adverb`, or `proper-noun`, or a list of them; the default
is `noun`), `variants` (a list of other spellings of the whole term), and `visible` (`true` or `false`; the default is
`true`). Any other key is an error. A deprecated-terms file is a map too. Each key is an old term, and each value is a
map with `use` (required) and `where` (optional). A term cannot be both approved and deprecated, and an approved term
cannot be a dictionary entry: such a conflict raises a `LintConfigurationException`.

```yaml
# glossary.yaml
# A plain string is the definition of a noun.
Zorbix: The brand name of the pump.
# An object can add pos, variants, and visible.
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
sub-assembly:
  use: assembly
```

```yaml
# .ste100mark.yaml
dictionary:
  glossary-file: glossary.yaml
  deprecated-file: deprecated.yaml
  glossary-mode: hard   # hard (default) or soft
```

The next program is complete and runnable. It writes the two files to a folder, names them in a configuration in
code, and lints a string. The two findings are `STE100-DICT` errors ("Avoid 'sub-assembly'; use 'assembly' instead."
and "Avoid 'Product A'; use 'Product B' instead."); the approved terms are not reported.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

string folder = Path.Combine(Path.GetTempPath(), "ste100mark-glossary-example");
Directory.CreateDirectory(folder);

File.WriteAllText(Path.Combine(folder, "glossary.yaml"), """
    Zorbix: The brand name of the pump.
    hydraulic accumulator:
      definition: A vessel that stores fluid under pressure.
      pos: noun
      variants: [hydraulic accumulators]
    bleed:
      definition: To release trapped air from a hydraulic line.
      pos: [verb, noun]
    """);

File.WriteAllText(Path.Combine(folder, "deprecated.yaml"), """
    Product A:
      use: Product B
      where: Documents before the 2.0 release.
    sub-assembly:
      use: assembly
    """);

var config = new LintConfig();
config.Dictionary.GlossaryFiles.Add("glossary.yaml");
config.Dictionary.DeprecatedFiles.Add("deprecated.yaml");

// Relative paths start at the ConfigDirectory.
var linter = new Linter(config, new LinterOptions { ConfigDirectory = folder });
LintResult result = linter.Lint("Bleed the hydraulic accumulator. Remove the sub-assembly of Product A.", "docs/guide.md");
Console.WriteLine(DiagnosticReporter.Format(result));
```

## Linting Strings

`Linter.Lint` checks one Markdown string. The optional display path names the document in the findings and in the
profile globs. It is written relative to the project root, and no file is read.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

var linter = new Linter();
LintResult one = linter.Lint("Do not utilize the tool.");              // reported as document.md
LintResult named = linter.Lint("Do not utilize the tool.", "docs/guide.md");
```

An empty string is a valid, clean document. A `null` text raises an `ArgumentNullException`.

## Which Mode Applies

A document is checked in one writing mode, `Procedure` (sentence limit of 20 words) or `Descriptive` (25 words). The
profiles of the configuration are matched against the display path of the document: the display path that you give to
`Linter.Lint` (`document.md` when you give none, with backslashes changed to forward slashes), or, for files, the path
relative to the base directory of the run, written with forward slashes. The effective mode is decided in this order:

1. The `Mode` of the first profile, in declaration order, whose `Glob` matches the display path and that has a mode.
2. Otherwise `DefaultMode`.

A matching profile without a `Mode` is skipped for the mode (it still adds its rule and dictionary changes), and a later
matching profile with a different mode is ignored. The `Rules` and `Dictionary` changes of every matching profile apply
in declaration order, and the later profile wins for a rule that both set. The mode only selects the sentence limit
(`MaxWordsProcedure` or `MaxWordsDescriptive`). A `LintResult` does not report the mode that applied, but the message of
a `STE100-4.1` finding names it, for example "exceeding the 20-word limit for procedure mode".

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

var config = new LintConfig { DefaultMode = LintMode.Descriptive };
config.Profiles.Add(new Profile
{
    Glob = "docs/procedures/**",
    Rules = new RulesOverride { PassiveVoice = Severity.Off }     // no mode: skipped for the mode
});
config.Profiles.Add(new Profile { Glob = "docs/procedures/**", Mode = LintMode.Procedure });
var linter = new Linter(config);

// A sentence of 24 words: too long for procedure mode (20), not for descriptive mode (25).
string text = "Open the valve and then close the valve and then open the pump and then close the pump "
    + "and then stop the motor now.";
LintResult procedure = linter.Lint(text, "docs/procedures/start.md"); // procedure mode: one STE100-4.1 finding
LintResult overview = linter.Lint(text, "docs/overview.md");           // default mode: no finding
Console.WriteLine($"{procedure.Diagnostics.Count} finding(s) and {overview.Diagnostics.Count} finding(s)");
```

## Linting Files

There are two ways to select files. Both take an optional base directory (the current directory by default). The base
directory anchors the relative patterns, and it is the root of the display paths and of the profile globs.

- `Linter.LintFiles` lints the explicit files or glob patterns that you give. A plain path is a pattern without
  wildcards. These patterns replace the `include` and `exclude` lists of the configuration. The glob syntax is the same
  as for the tool: `*`, `**`, `?`, `[...]`, and a leading `!` to exclude.
- `Linter.LintConfiguredFiles` lints the files that the `include` and `exclude` lists of the configuration select (the
  files of `**/*.md` when the include list is empty).

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

Linter linter = Linter.FromDirectory("C:/work/project");

// Explicit files and globs, anchored at a base directory.
LintResult explicitFiles = linter.LintFiles(
    ["README.md", "docs/**/*.md", "!docs/generated/**"], "C:/work/project");

// The files that the include and exclude lists of the configuration select.
LintResult configured = linter.LintConfiguredFiles("C:/work/project");
```

The files are read as UTF-8 text. The files in the result are in a deterministic order. A file that cannot be read
raises an `IOException` or an `UnauthorizedAccessException`. A malformed pattern raises a `LintConfigurationException`.
A selection that matches no file gives the `NoFilesMatched` outcome, unless you set `AllowEmptySelection`, so a
mistyped pattern cannot pass a build.

### Cancellation

Each file method accepts a `CancellationToken` that is checked between files. A canceled run raises an
`OperationCanceledException`, and no partial result is returned.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

Linter linter = Linter.FromDirectory("C:/work/project");

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
try
{
    LintResult result = linter.LintConfiguredFiles("C:/work/project", cts.Token);
    Console.WriteLine(result.Outcome);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("The lint run was canceled.");
}
```

### Restricting the Folders That Are Read

By default the linter reads any file that a path or a configuration names, as the tool does. To sandbox a run, create a
contained `Scope` of the `DemaConsulting.FileScope` library, and pass it once in `LinterOptions.Scope`. The linter then
reads every file through that scope:

- the configuration file that `Linter.FromConfigFile` and `Linter.FromDirectory` load, and the folder that
  `Linter.FromDirectory` searches;
- the dictionary file, the glossary files, and the deprecated-terms files that the configuration names;
- the files that the `include` and `exclude` patterns select; and
- the documents that `LintFiles` and `LintConfiguredFiles` read.

A path outside the roots of the scope (an absolute path, a path with `..`, or a path through a link) and a hard-linked
file raise a `LintConfigurationException` that names the path. Files inside the roots are read in the normal way. A
`${VAR}` reference in a glossary or deprecated-terms path is refused when the scope is contained, because the
environment is not part of the configuration that a reviewer read; write the path without it. Without a scope in the
options, the linter reads any path and expands `${VAR}`, exactly as in earlier versions. A name that is not valid, or
longer than 255 characters, is refused in both cases.

The caller owns the scope: the linter never disposes it, keeps the same instance in `Linter.Options`, and raises
`ObjectDisposedException` when it is used after you dispose the scope. Relative paths in the configuration still resolve
against the folder of the configuration file, and relative patterns against `Scope.BaseDirectory`. When the options have
a scope whose base folder is not the folder of the configuration file, the `include` and `exclude` patterns of
`LintConfiguredFiles` are relative to the configuration folder (`LinterOptions.ConfigDirectory`), like the paths of the
dictionary and the glossary, and the scope still decides whether a path is allowed. When the options have a scope, the
`baseDirectory` argument of `LintFiles` and `LintConfiguredFiles` must be omitted or name the base folder of the scope.
You never need a scope for the normal case, and you do not need to reference FileScope for it.

```csharp
using DemaConsulting.FileScope;
using DemaConsulting.Ste100Mark.Core.Linting;

using var scope = Scope.Contained("C:/work/project", ["C:/work/project"]);
var options = new LinterOptions { Scope = scope };

Linter linter = Linter.FromDirectory("C:/work/project", options);
LintResult result = linter.LintConfiguredFiles();
LintResult selected = linter.LintFiles(["docs/**/*.md"]);
```

`LintConfig.FromFile(scope, path)` loads a configuration file through a scope in the same way, for a host that builds
the linter itself. The overloads `LintFiles(scope, patterns)` and `LintConfiguredFiles(scope)` use the scope that you
pass for that call instead of the scope in the options. A host can use this to read documents that it names itself
through a trusted scope (`Scope.Trusted(folder)`), while the files that the configuration names stay confined.

The package references FileScope 0.4.0 as the minimum version, so a program that uses a scope can use a newer
release of the library.

## Results and Findings

A `LintResult` is read-only. It holds the `Diagnostics`, the display paths of the checked `Files`, the `ErrorCount`,
the `WarningCount`, and the pass or fail decision. Each `Diagnostic` has the `File`, the 1-based `Line`, the `Column`
(`null` when the rule does not track a column), the `RuleCode`, the `Severity` (`Warn` or `Error`), the `Message`, and
an optional `Suggestion`. A dictionary finding can also carry the approved `Citations` and, with `DetailedFindings`,
the `Detail` evidence. The `RuleCatalog` class lists every rule code as data, like `ste100mark --list-rules`.

## Outcome and Exit Codes

`LintResult.Outcome` reproduces the exit code of the tool. Its values are the exit codes, so you can cast it:

| Outcome | Value | Meaning |
| ---------------- | ----- | -------------------------------------------------------------------------------- |
| `Success` | 0 | No error findings and, with `Strict`, no warnings |
| `Failed` | 1 | At least one error finding, or, with `Strict`, at least one warning |
| `NoFilesMatched` | 2 | The selection matched no file and `AllowEmptySelection` was not set |

Strict mode changes only the outcome. The severity of each finding and the reports are the same with and without it.
`LintResult.IsSuccess` is `true` for `Success`.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

LintResult result = new Linter().Lint("Do not utilize the tool.", "docs/guide.md");

foreach (Diagnostic finding in result.Diagnostics)
{
    string where = finding.Column is int column ? $"{finding.Line}:{column}" : $"{finding.Line}";
    Console.WriteLine($"{finding.File}:{where} [{finding.Severity}] {finding.RuleCode} {finding.Message}");
}

return (int)result.Outcome; // 0 = success, 1 = failed, 2 = no files matched
```

The tool also exits with 1 for an invalid argument and for a `LintConfigurationException`, which the library throws and
does not return as an outcome.

### Combining Several Results

The tool makes one lint run, so it never combines results. A program that lints in several calls (several `Lint` calls,
or a `LintConfiguredFiles` run and a `LintFiles` run) gets one `LintResult` for each call. There is no method that
merges results, and a `LintResult` cannot be created outside the `Linter`. To get the decision that one run over all the
documents would give, use the same options for all the calls and apply this rule to the results:

1. `Failed` when any result is `Failed`. The error counts add up, and so do the warning counts in strict mode, so this
   is the same as testing the sums.
2. Otherwise `NoFilesMatched` when every result is `NoFilesMatched`, which means that nothing at all was checked.
3. Otherwise `Success`.

"The worst outcome wins" is therefore not the exact rule: a `NoFilesMatched` result next to a result that checked a file
does not fail the combined run, just as one run over both selections would not. If an empty selection must still fail
in your program, test `NoFilesMatched` on each result yourself. Write one report for each result:
`DiagnosticReporter.Format` formats one result, each report is complete, and each text report ends with its own summary
line.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

string root = "C:/work/project";
Linter linter = Linter.FromDirectory(root, new LinterOptions { Strict = true });

// Several calls, one result each: the configured files, some explicit files, and one string.
var results = new List<LintResult>
{
    linter.LintConfiguredFiles(root),
    linter.LintFiles(["generated/**/*.md"], root),
    linter.Lint("Close the valve.", "release-notes.md")
};

// Failed if any result failed; NoFilesMatched only when nothing at all was checked; otherwise Success.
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

To get one report and one outcome for the configured files plus explicit files, lint them in one `LintFiles` call. The
pattern list is the include patterns of the configuration (or `**/*.md`), then every exclude pattern with a `!`, then
the explicit patterns. The last matching pattern wins, so an explicit file stays selected even when an exclude pattern
names it. Several strings cannot be put into one result: use one report for each string, and the rule above for the
decision.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

string root = "C:/work/project";
LintConfig config = LintConfig.FromFile(Path.Combine(root, LintConfig.DefaultFileName));
var linter = new Linter(config, new LinterOptions { ConfigDirectory = root, Strict = true });

var patterns = new List<string>(config.Include.Count > 0 ? config.Include : ["**/*.md"]);
patterns.AddRange(config.Exclude.Select(pattern => "!" + pattern));
patterns.Add("generated/**/*.md");

LintResult result = linter.LintFiles(patterns, root);
Console.WriteLine(DiagnosticReporter.Format(result, new ReportOptions { Format = OutputFormat.Json }));
return (int)result.Outcome;
```

## Rule Codes and Severities

Each finding has a rule code and a severity, `Error` or `Warn`; a finding never has the severity `Off`, which only
switches a rule off. `RuleCatalog.Entries` lists the codes as data. `RuleCatalogEntry.Title` is the one-line description
of a rule. A `RuleCatalogEntry` has no default severity and no long explanation: the table below has the default
severity of every code and the setting that changes it, and the longer explanation is in the `rules` help topic, with
the children `rules/length`, `rules/punctuation`, `rules/dictionary`, and `rules/verbs` (`Ste100MarkHelp.Catalog`). The
JSON of `--list-rules` and `RuleCatalog.ToJson` does not hold the severity either.

| Code | Kind | Severity | Setting that changes it | Meaning |
| --- | --- | --- | --- | --- |
| `STE100-4.1` | official | Error | `MaxWordsProcedure`, `MaxWordsDescriptive` | Sentence has too many words |
| `STE100-8.1` | official | Error | `AllowSemicolons` | Semicolon |
| `STE100-4.2` | official | Error | `AllowContractions` | Contraction |
| `STE100-DICT` | mechanical | Error | `Dictionary.Enabled`, `Allow`, `Ignore` | Dictionary or deprecated term |
| `STE100-ADV-PARA` | advisory | Warn | `MaxSentencesParagraph` | Paragraph has too many sentences |
| `STE100-ADV-PASSIVE` | advisory | Warn | `PassiveVoice` | Possible passive voice |
| `STE100-ADV-COMPLEXVERB` | advisory | Warn | `ComplexVerb` | Perfect or modal-perfect tense |
| `STE100-ADV-INGFORM` | advisory | Warn | `IngForm` | `-ing` word used as a verb |

`PassiveVoice`, `ComplexVerb`, and `IngForm` take `Severity.Off`, `Severity.Warn`, or `Severity.Error`. The other rules
have no severity setting: the three official rules and `STE100-DICT` are always errors, and `STE100-ADV-PARA` is always
a warning. `AllowSemicolons` and `AllowContractions` set to `true` switch their rules off, `Dictionary.Enabled` set to
`false` switches off the whole dictionary check, and `MaxSentencesParagraph` set to 0 switches off the paragraph check
(its default is 6 sentences); `STE100-4.1` has no off switch. The word limits are 20 words (procedure mode) and 25
words (descriptive mode) by default.
Strict mode does not promote a warning to an error in the findings: the finding keeps its `Warn` severity in the results
and the reports, and strict mode only makes `LintResult.Outcome` `Failed` when a warning exists.

## Reports

`DiagnosticReporter` writes the same text and JSON reports as the tool, because the tool uses the same methods.
`DiagnosticReporter.Format` returns the report as a string, and `DiagnosticReporter.Write` writes it, followed by a line
break, to a `TextWriter`. Select the format with `ReportOptions.Format`: `Text` (the default), `Json`, or
`JsonDetailed`. The `JsonDetailed` report needs a linter that was created with `DetailedFindings`.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

Linter linter = Linter.FromDirectory("C:/work/project");
LintResult result = linter.LintFiles(["docs/**/*.md"], "C:/work/project");

string json = DiagnosticReporter.Format(result, new ReportOptions { Format = OutputFormat.Json });
DiagnosticReporter.Write(Console.Out, result);

using var file = new StreamWriter("report.json");
DiagnosticReporter.Write(file, result, new ReportOptions { Format = OutputFormat.Json });

var detailed = new Linter(new LintConfig(), new LinterOptions { DetailedFindings = true, ContextLines = 3 });
string detailedJson = DiagnosticReporter.Format(
    detailed.Lint("Utilize the tool."),
    new ReportOptions { Format = OutputFormat.JsonDetailed });
```

The text report has one line for each finding and a summary line. The report methods write only to the writer that you
give. The text report names the `AllowEmptySelection` option when the selection is empty: set
`ReportOptions.EmptySelectionAdvice` to your own wording, for example the name of a flag of your program.

## Help Topics

The library has its own help cards: the rules, the configuration, the dictionaries, the suppression of findings, the
reports, and the use of the library. `Ste100MarkHelp.Catalog` is a ready catalog of these cards, built on first use. The
cards are read, linked, searched, and rendered by the DemaConsulting.HelpCards package, whose types appear in the
signatures of `Ste100MarkHelp`.

```csharp
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Presentation;
using DemaConsulting.Ste100Mark.Core.Help;

HelpCatalog catalog = Ste100MarkHelp.Catalog;

// Roots has only the top-level topics.
foreach (HelpCard root in catalog.Roots)
{
    Console.WriteLine($"{root.Id}: {root.Summary}");
}

// Cards has every topic, the children too (rules, rules/dictionary, rules/length, and so on).
foreach (HelpCard topic in catalog.Cards)
{
    Console.WriteLine($"{topic.Id}: {topic.Summary}");
}

HelpCard? card = catalog.Find("library");
if (card != null)
{
    Console.WriteLine(catalog.Render(card, new HelpRenderOptions { Format = HelpFormat.Text }));
}
```

A host program that has its own help cards imports the library source into its own source. Its cards can then extend
the library cards with `extends:` and link to them. The `ste100mark` tool is built in this way: its overlay cards add
the command-line options and the command examples to the library cards. Add the library cards to the catalog builder
first, then your own source, and list `Ste100MarkHelp.RootIds` before your own roots when you set the expected roots,
because the roots of each source are listed in the order in which the sources were added.

The minimum for the cards of the host is a `_source.md` file with a `name:` line, and one Markdown file for each topic
with the front matter keys `title`, `summary`, and `tags`. `Ste100MarkHelp.Configure` sets the tag vocabulary of the
library, so each card needs at least one tag of `HelpTags`: `tutorial`, `reference`, or `troubleshooting`. The path of
a file is the id of the card, and a card `a/b` needs a card `a`. The complete card format is on the
`DemaConsulting.HelpCards.Loading` page of the API reference in the DemaConsulting.HelpCards package. This recipe keeps
the cards in memory, so that it needs no files. A shipped application keeps them in a `Help` folder, adds a
`PackageReference` to DemaConsulting.HelpCards (its build files embed the folder), and uses
`HelpSource.FromAssembly(typeof(Program).Assembly)` instead of `FromFiles`:

```csharp
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Loading;
using DemaConsulting.HelpCards.Presentation;
using DemaConsulting.Ste100Mark.Core.Help;

// 1. The cards of the host, by path below the help root, and the import of the library cards.
HelpSource hostSource = HelpSource.FromFiles(
        new Dictionary<string, string>
        {
            // The source needs a name.
            ["_source.md"] = "---\nname: my-tool\n---\n",

            // A card needs a title, a summary, and a tag of HelpTags. [[rules]] links to a library card.
            ["getting-started.md"] = """
                ---
                title: Getting started
                summary: Run the tool for the first time.
                tags:
                  - tutorial
                ---
                Run `my-tool check docs`. See [[rules]] for the rule codes.
                """
        })
    .Imports(Ste100MarkHelp.Source);

// 2. One catalog: the library cards first, then the host cards.
HelpCatalog combined = HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(hostSource));

// 3. Render a topic of the host. The library topics are in the same catalog, for example "rules/length".
HelpCard? topic = combined.Find("getting-started");
if (topic != null)
{
    Console.WriteLine(combined.Render(topic, new HelpRenderOptions { Format = HelpFormat.Text }));
}
```

`Ste100MarkHelp.Configure` also sets the closed tag vocabulary of the library cards (`HelpTags`), so the host does not
repeat it. A defective card raises an exception when the catalog is built; the unit tests of the library build the
catalog, so a defect fails the build and not a user.

## Errors

A problem that the user can correct raises one exception type, `LintConfigurationException`. It covers a missing or
malformed configuration file, an unknown or ill-typed key, a dictionary or glossary file that cannot be read or that
conflicts with another entry, an invalid profile glob, a malformed file pattern, and an undefined `${VAR}` reference.
Its message is a complete sentence that a host can show to the user unchanged. It names the file or the source where the
failure is tied to one, and it names the key where the loader checks the key itself (for example
`dictionary.glossary-file`, an unknown key of a glossary entry, or a missing profile `glob`). For a value of the wrong
type in a configuration file, such as an unknown `glossary-mode` or `default-mode` name, the YAML reader reports the
value and not the key: the message then has the cause, which names the value, the line and column, and the trimmed text
of that line of the YAML in quotes, which names the key (for example `glossary-mode: strict`). For a value that is an
item of a list, that line holds only the item. Only `FilePath`, `Line`, and `Column` are structured: do not parse the
message. They are set when the location is known (a YAML error has them), and are `null` otherwise.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

try
{
    var linter = Linter.FromConfigFile("docs/.ste100mark.yaml");
}
catch (LintConfigurationException ex)
{
    Console.Error.WriteLine($"{ex.FilePath}({ex.Line}:{ex.Column}): {ex.Message}");
}
```

Other failures keep their own types: an unreadable linted file raises an `IOException` or an
`UnauthorizedAccessException`, a `null` argument raises an `ArgumentNullException`, an empty or white-space path raises
an `ArgumentException`, and a canceled run raises an `OperationCanceledException`. A tool that wraps the library, as
the `ste100mark` tool does, turns a `LintConfigurationException` into its own error exit code.

## Thread Safety and Reuse

A `Linter` is immutable after its construction, and every method can be called at the same time from many threads on
the same instance. The `LintResult`, `Diagnostic`, `LinterOptions`, `ReportOptions`, `LintConfigurationException`,
`DiagnosticReporter`, `RuleCatalog`, and `Ste100MarkHelp` are safe to share too. A `LintConfig` is plain mutable data:
do not edit it from several threads. A `Scope` that you pass is thread-safe only as far as the scope is.

Create one linter for each configuration and share it. The construction reads the configuration, dictionary, and
glossary files. The first dictionary check in the process loads the part-of-speech data, which takes a noticeable
fraction of a second and a few tens of megabytes; later checks, on any linter in the process, reuse that data. A new
linter for each file repeats the configuration and glossary work for nothing.

```csharp
using DemaConsulting.Ste100Mark.Core.Linting;

var linter = new Linter();
var markdownTexts = new List<string> { "Close the valve.", "Open the valve." };

var results = new LintResult[markdownTexts.Count];
Parallel.For(0, markdownTexts.Count, i => results[i] = linter.Lint(markdownTexts[i], $"doc-{i}.md"));
```

## Further Reading

The package holds the API reference in `api/api.md`: one page for each namespace, with the remarks, the exceptions, and
an example for every public type and member. The `library` help topic (`ste100mark help library`) is a short
introduction for a reader at the command line, and the `ste100mark help` topics `rules`, `configuration`,
`dictionaries`, `suppressions`, and `output` describe the library concepts in more detail.
