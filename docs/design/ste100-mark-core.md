# Ste100MarkCore

![Ste100MarkCore Structure](Ste100MarkCoreView.svg)

## Architecture

Ste100MarkCore is the lint engine of the Ste100Mark tool, built as the .NET class library
`DemaConsulting.Ste100Mark.Core`. It is one system with one subsystem, `Linting`, which holds
all of its units. The units turn Markdown files and an optional `.ste100mark.yaml`
configuration into diagnostics, text or JSON reports, an exit status, and the rule catalog.

```mermaid
flowchart TD
    Host["Host (Ste100Mark Context)"]
    subgraph Ste100MarkCore
        subgraph Linting
            Linter
            DiagnosticReporter
            RuleCatalog
            Engine["Configuration, dictionary, prose extraction,<br/>and rule units"]
        end
    end
    Host -->|ILintRunContext| Linter
    Host --> RuleCatalog
    Linter --> Engine
    Linter --> DiagnosticReporter
    DiagnosticReporter -->|ILintRunContext| Host
```

The `Linting` design lists every unit and the relationships between them. `Linter.Run` and
`RuleCatalog.ToJson` are the two entry points that a host calls. The library does not depend on
its host: the host passes the run inputs and the output channels through the internal
`ILintRunContext` interface, which is declared with the `Linter` unit and implemented by the
`Context` class of the Ste100Mark tool.

The library is an internal part of the tool package in this release. Every type is `internal`,
and `InternalsVisibleTo` gives access to the tool assembly and to the test assemblies only. The
library is not packed as its own package, so the tool package carries the library assembly and
the runtime OTS items that it uses.

## External Interfaces

**Host Interface**: The in-process contract between the library and the application that runs
it.

- *Type*: In-process .NET interface (`ILintRunContext`) and static methods (`Linter.Run`,
  `RuleCatalog.ToJson`).
- *Role*: Consumer of the run inputs and output channels that the host supplies, and provider of
  the lint run.
- *Contract*: The host supplies the file glob patterns, the explicit configuration file path, the
  output format, the number of context lines, strict mode, and the permission to accept an empty
  file selection. The library writes normal output with `WriteLine`, and signals failure with
  `WriteError`, `WriteNoFilesMatchedError`, `MarkFailure`, or `MarkNoFilesMatched`, so the host
  decides the process exit code. `RuleCatalog.ToJson` returns the rule catalog as one JSON array.
- *Constraints*: The interface is internal and is not a public API. A null host is rejected with
  `ArgumentNullException`.

**Markdown Files**: The input that the library lints.

- *Type*: Files.
- *Role*: Consumer.
- *Contract*: The library reads the files that the glob patterns or the configured `include` and
  `exclude` patterns select, relative to the current working directory.
- *Constraints*: A selection that matches no file is reported as a distinct failure unless the
  host accepts an empty selection.

**Lint Configuration File**: Optional YAML file that controls the lint scope and the rule tuning.

- *Type*: File.
- *Role*: Consumer.
- *Contract*: An explicit configuration path from the host is parsed as the `LintConfig` schema.
  Without one, `.ste100mark.yaml` in the current working directory is loaded when it exists;
  otherwise the built-in defaults apply.
- *Constraints*: An explicit file must exist and parse as valid YAML. A load failure is reported
  through the host as an error and does not throw out of `Linter.Run`.

**Project Dictionary, Glossary, and Deprecated-Term Files**: Optional YAML vocabulary files that
the configuration references.

- *Type*: Files.
- *Role*: Consumer.
- *Contract*: The files are merged over the embedded default dictionary, and the project
  glossary and deprecated terms are loaded and validated before the files are checked.
- *Constraints*: Referenced files must exist and parse as valid YAML. Relative paths resolve
  from the directory of the configuration file. A conflict between the glossary and the
  dictionary is an error.

**Embedded Default Dictionary**: The illustrative dictionary in the assembly resource
`DemaConsulting.Ste100Mark.Core.Linting.DefaultDictionary.yaml`.

- *Type*: Embedded resource.
- *Role*: Consumer.
- *Contract*: The library loads the resource as the baseline of the effective dictionary unless
  the configuration turns it off.
- *Constraints*: It is a small, originally authored, representative example and not the official
  ASD-STE100 Part 2 Dictionary. A missing resource is an error.

## Dependencies

- **YamlDotNet**: deserializes the lint configuration, dictionary, and glossary files. See
  *YamlDotNet*.
- **DemaConsulting.PartOfSpeech**: provides the part-of-speech tagger that resolves the role of a
  dictionary term in its sentence. See *PartOfSpeech*.
- **FileScope**: selects the files of a pattern list, matches profile globs, and resolves paths
  against the configuration directory. See *FileScope*.

The library does not depend on the Ste100Mark system. The tool depends on the library.

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

1. The host calls `Linter.Run` with an `ILintRunContext`.
2. `Linter` resolves the configuration path, loads `LintConfig`, loads the project glossary, and
   builds the effective `LintDictionary`.
3. `Linter` resolves the Markdown files from the glob patterns of the host, or from the
   configured `include` and `exclude` patterns.
4. For each file, `MarkdownProseExtractor` extracts the prose segments, `StructuralRules` and
   `DictionaryChecker` evaluate them, and in the detailed format `FindingDetail` collects the
   evidence of each dictionary finding.
5. `DiagnosticReporter` writes the aggregated findings as text, JSON, or detailed JSON through
   the output channel of the host.
6. `Linter` signals failure to the host when a finding has error severity, when a finding has warn
   severity in strict mode, or when the file selection matched no file.

## Design Constraints

- Platform: multi-targets net10.0 and net11.0 on Windows, Linux, and macOS.
- Visibility: all types are `internal` in this release. The library exposes no public API.
- Host independence: the library has no reference to the tool or to its command-line parsing.
- Output: the library writes only through the `ILintRunContext` of the host, so the host controls
  the console, the log file, and the exit code.
- Configuration format: the configuration, dictionary, and glossary files use YAML parsed through
  the hyphenated naming convention of YamlDotNet.
- File selection semantics: include, exclude, and override pattern matching uses the glob syntax
  of FileScope (`*`, `**`, `?`, and `[...]` classes, names compared ignoring case, and `!` entries
  that exclude), relative to the current working directory or the configuration directory. A
  malformed pattern is an error, and a trailing `/` does not select the files below a folder.
