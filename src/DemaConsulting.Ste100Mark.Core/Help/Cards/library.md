---
title: Using Ste100Mark as a library
summary: Lint Markdown from a .NET program, with a configuration from code or a file.
aliases:
  - api
  - dotnet
  - nuget
  - in-process
  - core
tags:
  - tutorial
  - reference
order: 8
see-also:
  - rules
  - configuration
  - output
examples:
  - name: install
    kind: snippet
    language: shell
    save-as: install-library.sh
    description: Add the library to a project.
    content: |
      dotnet add package DemaConsulting.Ste100Mark.Core
  - name: lint-string
    kind: snippet
    language: csharp
    save-as: LintString.cs
    description: Build a configuration in code and lint a Markdown string.
    content: |
      using DemaConsulting.Ste100Mark.Core.Linting;

      var config = new LintConfig { DefaultMode = LintMode.Procedure };
      config.Rules.PassiveVoice = Severity.Off;
      config.Dictionary.Allow.Add("ste100mark");

      var linter = new Linter(config, new LinterOptions { Strict = true });
      LintResult result = linter.Lint("Do not utilize the old valve.", "docs/guide.md");

      foreach (Diagnostic finding in result.Diagnostics)
      {
          Console.WriteLine($"{finding.File}:{finding.Line} {finding.RuleCode} {finding.Message}");
      }
  - name: lint-files
    kind: snippet
    language: csharp
    save-as: LintFiles.cs
    description: Load a configuration file, lint the files it selects, and report.
    content: |
      using DemaConsulting.Ste100Mark.Core.Linting;

      var linter = Linter.FromDirectory("C:/work/project");
      LintResult result = linter.LintConfiguredFiles("C:/work/project");

      var report = new ReportOptions { Format = OutputFormat.Json };
      Console.WriteLine(DiagnosticReporter.Format(result, report));
      return (int)result.Outcome;
  - name: handle-errors
    kind: snippet
    language: csharp
    save-as: HandleErrors.cs
    description: Catch the one exception type of configuration problems.
    content: |
      using DemaConsulting.Ste100Mark.Core.Linting;

      try
      {
          var linter = Linter.FromConfigFile("docs/.ste100mark.yaml");
      }
      catch (LintConfigurationException ex)
      {
          Console.Error.WriteLine($"{ex.FilePath}:{ex.Line}: {ex.Message}");
      }
  - name: confine
    kind: snippet
    language: csharp
    save-as: Confine.cs
    description: Read no file outside one folder, the configuration files too.
    content: |
      using DemaConsulting.FileScope;
      using DemaConsulting.Ste100Mark.Core.Linting;

      using var scope = Scope.Contained("C:/work/project", ["C:/work/project"]);
      var options = new LinterOptions { Scope = scope };

      var linter = Linter.FromDirectory("C:/work/project", options);
      LintResult result = linter.LintConfiguredFiles();
---
The `DemaConsulting.Ste100Mark.Core` package is the lint engine of the
`ste100mark` tool. A program in the same process uses it with no subprocess
and no console output. Install it with the first snippet (snippet:
[[#install]]). Everything is in the namespace
`DemaConsulting.Ste100Mark.Core.Linting`.

## Configure

Build a `LintConfig` in code, or load one from a YAML file, or from YAML
text and a base directory. Both ways give the same settings, because the
keys of `{{configFile}}` are the properties of `LintConfig`, `RulesConfig`,
`Profile`, and `DictionaryConfig` (more in [[configuration]]). A `Linter`
copies the configuration, so a later change to the object has no effect.

- `new Linter(config, options)`: Use a configuration built in code.
- `Linter.FromConfigFile(path, options)`: Load a configuration file.
- `Linter.FromDirectory(directory, options)`: Load `{{configFile}}` from a
  folder, or use the defaults when the folder has none.
- `Linter.FromYaml(yaml, baseDirectory, options)`: Use YAML text. Relative
  dictionary paths start at the base directory.

`LinterOptions` holds what the command line sets: `Strict`,
`AllowEmptySelection`, `DetailedFindings`, and `ContextLines`.

## Lint

- `Lint(markdown, displayPath)`: Check one string. The display path is only
  the name that the findings print.
- `LintFiles(patterns, baseDirectory)`: Check the files that the globs
  select.
- `LintConfiguredFiles(baseDirectory)`: Check the files that `include` and
  `exclude` select (snippet: [[#lint-files]]). With a scope in the options,
  the patterns are relative to `LinterOptions.ConfigDirectory` when the scope
  has another base folder and you give no `baseDirectory`.

Each call returns a `LintResult` with the `Diagnostics`, the counts, and the
`Files`. The two file methods take a `CancellationToken`. A string snippet is
in [[#lint-string]].

## Report and outcome

`DiagnosticReporter.Format` and `DiagnosticReporter.Write` give the text and
the JSON reports of the `ste100mark` tool, byte for byte. A `ReportOptions`
object chooses the format (more in [[output]]). `RuleCatalog.Entries` lists
the rules as data (more in [[rules]]).

`LintResult.Outcome` is the exit code of the tool: `Success` (0), `Failed`
(1), or `NoFilesMatched` (2). With `Strict`, a warning also gives `Failed`.
A host decides pass or fail with `IsSuccess`.

## Confine the reads

By default the linter reads any file that the configuration names. To keep
every read inside some folders, make a contained `Scope` of the
`DemaConsulting.FileScope` package and pass it once in
`LinterOptions.Scope` (snippet: [[#confine]]). The linter then reads
everything through it: the configuration file, the dictionary, glossary, and
deprecated-terms files, the files that `include` and `exclude` select, and
the documents. A path outside the folders (absolute, with `..`, or through a
link) and a hard-linked file raise `LintConfigurationException`, and the
message names the path. A `${VAR}` reference in a glossary path is refused,
because the environment is not part of the configuration.

You own the scope: the linter never disposes it. A scope that you pass to
`LintFiles` or `LintConfiguredFiles` wins for that call.

## Errors and threads

A configuration, dictionary, glossary, or file-pattern problem throws one
exception type, `LintConfigurationException`, with the `FilePath` and the
`Line` when they are known (snippet: [[#handle-errors]]). A `Linter` is
immutable, so share one instance between threads. The first dictionary check
loads the part-of-speech data, so reuse the instance and do not create one
for each file.

## Help for a host

`Ste100MarkHelp.Catalog` holds the help cards of this library. A host that
has its own cards imports `Ste100MarkHelp.Source` and adds its own cards.
The package also holds an API reference in `api/api.md`.
