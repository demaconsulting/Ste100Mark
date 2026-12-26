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

## API Reference

The package ships the API reference, with examples and remarks for every public item, in its `api/` folder: start with
`api/api.md`. A problem in a configuration, dictionary, or glossary raises a `LintConfigurationException`.

## License

Ste100Mark is licensed under the MIT License. The package also carries data of third-party works that are licensed under
other terms: see the `PACKAGE-LICENSE.md` and `THIRD-PARTY-NOTICES.md` files in the package.

[repo]: https://github.com/demaconsulting/Ste100Mark
[tool]: https://www.nuget.org/packages/DemaConsulting.Ste100Mark
