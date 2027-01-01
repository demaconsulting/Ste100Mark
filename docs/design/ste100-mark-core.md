# Ste100MarkCore

![Ste100MarkCore Structure](Ste100MarkCoreView.svg)

## Architecture

Ste100MarkCore is the lint engine of Ste100Mark, built as the .NET class library
`DemaConsulting.Ste100Mark.Core` and published as its own NuGet package, so that any .NET
application can lint Markdown prose in process. The `ste100mark` tool is one host of the library.
The system has two subsystems. The `Linting` subsystem turns Markdown text, Markdown files, and an
optional `.ste100mark.yaml` configuration into diagnostics, text or JSON reports, a pass or fail
outcome, and the rule catalog. The `Help` subsystem carries the help cards for the linting concepts
and gives a host a catalog of them, or a source that the host adds to its own help.

```mermaid
flowchart TD
    Host["Host application<br/>(the Ste100Mark tool or any .NET program)"]
    subgraph Ste100MarkCore
        subgraph Linting
            Linter
            LintConfig
            DiagnosticReporter
            LintConfigurationException
            RuleCatalog
            Engine["Dictionary, prose extraction,<br/>and rule units"]
        end
        subgraph Help
            Ste100MarkHelp
        end
    end
    Host -->|"create, lint"| Linter
    Host -->|"build or load"| LintConfig
    Host -->|"format"| DiagnosticReporter
    Host -->|"list rules"| RuleCatalog
    Host -->|"show help"| Ste100MarkHelp
    Linter --> LintConfig
    Linter --> Engine
    Linter -.->|"throws"| LintConfigurationException
    Linter --> DiagnosticReporter
    Ste100MarkHelp --> LintConfig
    Ste100MarkHelp --> DiagnosticReporter
```

The `Linting` design lists every unit of that subsystem and the relationships between them, and the
`Help` design describes the help source. A host works through a small public API. `Linter` is the
entry point: a host creates one from a `LintConfig` that it builds in code or loads from YAML, and
calls its methods to lint a string, explicit files, or the configured file selection. Each call
returns a `LintResult` that holds the diagnostics, the counts, and the outcome. `DiagnosticReporter`
formats a `LintResult` as text or JSON, `LintConfigurationException` is the one exception type for
a problem that the user can correct, and `RuleCatalog` describes the rules. `Ste100MarkHelp` is the
entry point of the `Help` subsystem. The library does not depend on its host, does not read a
command line, and writes nothing on its own: it returns results and strings, and it writes a
report only to the writer that the host gives to `DiagnosticReporter`.

The library is published as the package `DemaConsulting.Ste100Mark.Core`. The package carries the
library for each target framework, the license files, and the API reference documentation that the
ApiMark build tool generates from the documentation comments of the public items (see *ApiMark*).
The tool references the library, uses only its public API, and still carries the library assembly in
its own package. Everything that is not part of the public API stays `internal`.

## External Interfaces

**Public API**: The in-process contract between the library and the application that uses it.

- *Type*: In-process .NET API. The `DemaConsulting.Ste100Mark.Core.Linting` namespace holds `Linter`,
  `LinterOptions`, `LintResult`, `LintOutcome`, `Diagnostic`, `LintConfig` with its section types,
  `DiagnosticReporter` with `ReportOptions` and `OutputFormat`, `LintConfigurationException`,
  `RuleCatalog`, and `RuleCodes`, and the data records of the detailed findings. The
  `DemaConsulting.Ste100Mark.Core.Help` namespace holds `Ste100MarkHelp` and `HelpTags`.
- *Role*: Provider of the lint run, the configuration model, the reports, the rule catalog, and the
  help source.
- *Contract*: A host creates a `Linter` once, with a `LintConfig` and optional `LinterOptions`, and
  reuses it. The `Lint` method checks one Markdown string, `LintFiles` checks the files that glob
  patterns select, and `LintConfiguredFiles` checks the files that the configuration selects. The
  file methods accept a base directory, a `CancellationToken`, and an optional FileScope `Scope`, and
  `LinterOptions.Scope` lets a host confine every file that the linter reads, the configuration file
  included, to the roots of one contained scope. A
  `LintResult` gives the diagnostics, the display paths of the checked files, the error and warning
  counts, and a `LintOutcome` of success, failure, or no files matched, whose values equal the exit
  codes of the tool. `DiagnosticReporter.Format` and `DiagnosticReporter.Write` produce the same text
  and JSON reports as the tool. `RuleCatalog.ToJson` returns the rule catalog as one JSON array.
  `Ste100MarkHelp.Catalog` and `Ste100MarkHelp.Source` give the help cards of the library.
- *Constraints*: A `Linter` is immutable after it is created and every lint method is safe to call
  from several threads. A null required argument is rejected with `ArgumentNullException` and an
  invalid argument with `ArgumentException`. A problem in the configuration, a dictionary, a
  glossary, or a file pattern raises `LintConfigurationException`; a canceled run raises
  `OperationCanceledException`; an unreadable linted file raises the file system exception.

**Markdown Strings**: The in-memory input that the library lints.

- *Type*: .NET strings.
- *Role*: Consumer.
- *Contract*: `Linter.Lint` checks the text and names it in the findings with an optional display
  path, which also selects the profile of the configuration. No file is read.
- *Constraints*: A null string is rejected. An empty string is a valid, clean document.

**Markdown Files**: The input that the library lints from the file system.

- *Type*: Files.
- *Role*: Consumer.
- *Contract*: The library reads the files that the glob patterns of the caller, or the configured `include` and
  `exclude` patterns, select. Relative patterns are anchored at the base directory of the call, which is the current
  directory when the caller gives none, except that the configured patterns are relative to the configuration folder
  when a scope of the caller has another base folder and the caller gives no base directory, and the files are read as
  text (UTF-8 unless a byte-order mark says otherwise) through a FileScope scope: a contained scope in the options of
  the linter confines the reads to its roots, and a trusted scope, the default, reads any path.
- *Constraints*: A selection that matches no file is reported as a distinct outcome unless the
  options accept an empty selection. A part of the tree that exists but cannot be read is an error.

**Lint Configuration**: The settings that control the lint scope and the rule tuning.

- *Type*: A `LintConfig` object that the caller builds in code, a YAML file, or YAML text.
- *Role*: Consumer.
- *Contract*: A configuration in code can express every setting of the YAML schema, and the YAML
  loaders bind the same schema into the same model, so both routes give the same lint results.
  `Linter.FromConfigFile` loads an explicit file, `Linter.FromDirectory` loads `.ste100mark.yaml`
  from one folder when it exists and otherwise uses the built-in defaults, and `Linter.FromYaml`
  loads YAML text with a base directory for its relative paths.
- *Constraints*: An explicit file must exist and parse as valid YAML. A load failure raises
  `LintConfigurationException` when the linter is created, with the file and the position of a
  parse error where they are known. The linter copies the configuration, so later changes to the
  object of the caller have no effect.

**Project Dictionary, Glossary, and Deprecated-Term Files**: Optional YAML vocabulary files that the
configuration references.

- *Type*: Files.
- *Role*: Consumer.
- *Contract*: The files are merged over the embedded default dictionary, and the project glossary
  and the deprecated terms are loaded and validated when the linter is created, before any text is
  checked.
- *Constraints*: Referenced files must exist and parse as valid YAML. Relative paths resolve from
  the directory of the configuration file, or from the configuration directory of the options. A
  conflict between the glossary and the dictionary is an error.

**Embedded Default Dictionary**: The illustrative dictionary in the assembly resource
`DemaConsulting.Ste100Mark.Core.Linting.DefaultDictionary.yaml`.

- *Type*: Embedded resource.
- *Role*: Consumer.
- *Contract*: The library loads the resource as the baseline of the effective dictionary unless the
  configuration turns it off.
- *Constraints*: It is a small, originally authored, representative example and not the official
  ASD-STE100 Part 2 Dictionary. A missing resource is an error.

**Embedded Help Cards**: The help cards in the assembly resources below `DemaConsulting.Ste100Mark.Core.Help`.

- *Type*: Embedded resources (Markdown files with YAML front matter).
- *Role*: Consumer.
- *Contract*: `Ste100MarkHelp` reads the cards through HelpCards and fills the tokens of the cards
  with the live defaults of the code. A host adds the cards to its own catalog, and its own cards
  can extend them with an overlay.
- *Constraints*: The cards describe the library and use no command-line text. A defective card
  fails the tests of the library and not a user.

**Package API Reference**: The API documentation in the `api` folder of the package.

- *Type*: Markdown files generated by ApiMark at build time.
- *Role*: Provider.
- *Contract*: One page for the library, one page for each namespace, and one page for each public
  type, with its members, taken from the XML documentation comments.
- *Constraints*: The build fails when a public item has no documentation comment.

## Dependencies

- **SharpYaml**: parses the lint configuration, dictionary, and glossary files, through the `YamlLoader` unit. See
  *SharpYaml*.
- **DemaConsulting.PartOfSpeech**: provides the part-of-speech tagger that resolves the role of a
  dictionary term in its sentence. See *PartOfSpeech*.
- **FileScope**: selects the files of a pattern list, matches profile globs, resolves paths against
  the base directory, reads every file through a trusted or contained scope, and supplies the `Scope`
  type that appears in the public API. The package
  reference is a plain (minimum) version. See *FileScope*.
- **HelpCards**: reads, validates, links, filters, and renders the help cards. Its `HelpSource` and
  `HelpCatalog` types appear in the public API of `Ste100MarkHelp`, so it is a normal dependency of
  the package. See *HelpCards*.
- **ApiMark**: a build-time tool that generates the API reference documentation of the package and
  fails the build for an undocumented public item. It is not a dependency of the package. See
  *ApiMark*.

The library does not depend on the Ste100Mark system. The tool depends on the library.

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

1. The host builds a `LintConfig` in code, or loads one from a file or from YAML text, and creates
   a `Linter` with optional `LinterOptions`. The linter copies the configuration, loads the project
   glossary, builds the effective `LintDictionary`, and validates them. A problem raises
   `LintConfigurationException` here.
2. The host calls `Lint` with a Markdown string, or `LintFiles` or `LintConfiguredFiles` to lint
   files. For files, `Linter` resolves the file set from the glob patterns of the host, or from the
   configured `include` and `exclude` patterns, relative to the base directory.
3. For each document, `MarkdownProseExtractor` extracts the prose segments, `StructuralRules` and
   `DictionaryChecker` evaluate them with the mode, rules, and allowances that the profiles of the
   configuration select for the display path, and, when detailed findings are requested,
   `FindingDetail` collects the evidence of each dictionary finding.
4. `Linter` returns a `LintResult` with the diagnostics, the checked files, the counts, and the
   outcome. The outcome is a failure when a finding has error severity or, in strict mode, warn
   severity, and no files matched when the selection was empty and the options do not accept it.
5. The host formats the result with `DiagnosticReporter` as text, JSON, or detailed JSON, and maps
   the outcome to its own status, such as the exit code of the tool.
6. A host that shows help adds `Ste100MarkHelp.Source` to its help catalog, or renders
   `Ste100MarkHelp.Catalog`.

## Design Constraints

- Platform: multi-targets net10.0 and net11.0 on Windows, Linux, and macOS.
- Public API: the public API is small and deliberate. It is the documented set of types of the
  `Linting` and `Help` namespaces, and a test compares the exported types of the assembly with that
  set. Everything else, such as the engine units, the YAML binding shapes, and the evidence records,
  is `internal`.
- Visibility: `InternalsVisibleTo` gives access to the test assembly of the library only. The tool
  and its tests use the public API.
- Documentation: every public item has a documentation comment, and the build fails when one is
  missing. The package carries the generated API reference.
- Host independence: the library has no reference to the tool or to its command-line parsing.
- Output: the library writes only to the writer that the host passes to `DiagnosticReporter`, so
  the host controls the console, the log file, and the exit code.
- Thread safety: a `Linter` is immutable after it is created, and the result, option, diagnostic,
  and help types are read-only, so one instance can serve several threads. A `LintConfig` is plain
  mutable data and is not thread-safe while it is being edited.
- Configuration format: the configuration, dictionary, and glossary files use YAML that the `YamlLoader` unit reads with
  SharpYaml as strict YAML 1.2 with the Core schema (no second document, repeated key, merge key, tag that converts
  a value, YAML 1.1 flag, or non-decimal number) and binds with the kebab-case keys and the Core scalar rules.
- File selection semantics: include, exclude, and override pattern matching uses the glob syntax
  of FileScope (`*`, `**`, `?`, and `[...]` classes, names compared ignoring case, and `!` entries
  that exclude), relative to the base directory of the call or the configuration directory. A
  malformed pattern is an error, and a trailing `/` does not select the files below a folder.
