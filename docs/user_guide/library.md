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
an existing linter. The constructor also reads and validates every dictionary, glossary, and deprecated-terms file
that the configuration names, so a bad configuration fails at that point, and not later during a lint run.

`LinterOptions` has these init-only properties:

- `Strict`: warnings fail the run (see *Outcome and Exit Codes* below).
- `AllowEmptySelection`: a file selection that matches no file is not an error.
- `DetailedFindings` and `ContextLines`: add the evidence for the `json-detailed` report to the dictionary findings.
- `ConfigDirectory`: the folder against which relative dictionary and glossary paths resolve. The default is the
  current directory.

## Configuration From YAML

Load a `.ste100mark.yaml` with one of the factory methods of `Linter`. They set the `ConfigDirectory` for you, so
relative paths in the file resolve against the folder of the file.

```csharp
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
LintConfig config = LintConfig.FromYaml("default-mode: procedure");
config.Include.Add("README.md");
var linter = new Linter(config, new LinterOptions { ConfigDirectory = "C:/work/project" });
```

A configuration in code and the equivalent YAML text give the same lint results. The Configuration File section of this
guide describes every key of the YAML file. The linter loads the files that the configuration names, and expands
`${VAR}` references in the glossary and deprecated-terms paths from the environment, like the tool.

## Linting Strings

`Linter.Lint` checks one Markdown string. The optional display path names the document in the findings and in the
profile globs. It is written relative to the project root, and no file is read.

```csharp
LintResult one = linter.Lint("Do not utilize the tool.");              // reported as document.md
LintResult named = linter.Lint("Do not utilize the tool.", "docs/guide.md");
```

An empty string is a valid, clean document. A `null` text raises an `ArgumentNullException`.

## Linting Files

There are two ways to select files. Both take an optional base directory (the current directory by default). The base
directory anchors the relative patterns, and it is the root of the display paths and of the profile globs.

- `Linter.LintFiles` lints the explicit files or glob patterns that you give. A plain path is a pattern without
  wildcards. These patterns replace the `include` and `exclude` lists of the configuration. The glob syntax is the same
  as for the tool: `*`, `**`, `?`, `[...]`, and a leading `!` to exclude.
- `Linter.LintConfiguredFiles` lints the files that the `include` and `exclude` lists of the configuration select (the
  files of `**/*.md` when the include list is empty).

```csharp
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

By default the linter reads any file that a pattern selects, as the tool does. To sandbox a run, create a
`Scope` of the `DemaConsulting.FileScope` library, and pass it to the `Scope` overload of `LintFiles` or
`LintConfiguredFiles`. A contained scope refuses every path outside its folders, and the run raises a
`LintConfigurationException`. The caller owns the scope: the linter does not dispose it. You never need the overload
for the normal case, and you do not need to reference FileScope for it.

```csharp
using DemaConsulting.FileScope;

using var scope = Scope.Contained("C:/work/project", ["C:/work/project"]);
LintResult result = linter.LintConfiguredFiles(scope);
LintResult selected = linter.LintFiles(scope, ["docs/**/*.md"]);
```

The package references FileScope with a version range that is compatible with patch releases, so a program that uses
the overload can use a newer patch release of the library.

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
foreach (Diagnostic finding in result.Diagnostics)
{
    string where = finding.Column is int column ? $"{finding.Line}:{column}" : $"{finding.Line}";
    Console.WriteLine($"{finding.File}:{where} [{finding.Severity}] {finding.RuleCode} {finding.Message}");
}

return (int)result.Outcome; // 0 = success, 1 = failed, 2 = no files matched
```

## Reports

`DiagnosticReporter` writes the same text and JSON reports as the tool, because the tool uses the same methods.
`DiagnosticReporter.Format` returns the report as a string, and `DiagnosticReporter.Write` writes it, followed by a line
break, to a `TextWriter`. Select the format with `ReportOptions.Format`: `Text` (the default), `Json`, or
`JsonDetailed`. The `JsonDetailed` report needs a linter that was created with `DetailedFindings`.

```csharp
LintResult result = linter.LintFiles(["docs/**/*.md"]);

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
foreach (var root in catalog.Roots)
{
    Console.WriteLine($"{root.Id}: {root.Summary}");
}

var card = catalog.Find("library");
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

```csharp
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Loading;
using DemaConsulting.Ste100Mark.Core.Help;

HelpSource hostSource = HelpSource.FromAssembly(typeof(Program).Assembly).Imports(Ste100MarkHelp.Source);

HelpCatalog combined = HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder)
    .AddSource(hostSource)
    .ExpectedRoots([.. Ste100MarkHelp.RootIds, "my-tool"]));
```

`Ste100MarkHelp.Configure` also sets the closed tag vocabulary of the library cards (`HelpTags`), so the host does not
repeat it. A defective card raises an exception when the catalog is built; the unit tests of the library build the
catalog, so a defect fails the build and not a user.

## Errors

A problem that the user can correct raises one exception type, `LintConfigurationException`. It covers a missing or
malformed configuration file, an unknown or ill-typed key, a dictionary or glossary file that cannot be read or that
conflicts with another entry, an invalid profile glob, a malformed file pattern, and an undefined `${VAR}` reference.
Its message is a complete sentence that names the offending file or key, so a host can show it to the user unchanged.
`FilePath`, `Line`, and `Column` are set when the location is known (a YAML parse error has them), and are `null`
otherwise.

```csharp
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
var results = new LintResult[markdownTexts.Count];
Parallel.For(0, markdownTexts.Count, i => results[i] = linter.Lint(markdownTexts[i], $"doc-{i}.md"));
```

## Further Reading

The package holds the API reference in `api/api.md`: one page for each namespace, with the remarks, the exceptions, and
an example for every public type and member. The `library` help topic (`ste100mark help library`) is a short
introduction for a reader at the command line, and the `ste100mark help` topics `rules`, `configuration`,
`dictionaries`, `suppressions`, and `output` describe the library concepts in more detail.
