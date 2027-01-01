# Ste100Mark

![Ste100Mark Structure](Ste100MarkView.svg)

## Architecture

The Ste100Mark is a command-line application built on .NET. It is structured as one
system containing one top-level unit (`Program`) and three subsystems (`Cli`, `SelfTest`,
and `Utilities`). The lint engine is not part of this system: it is the `Linting` subsystem of
the separate Ste100MarkCore system (see *Ste100MarkCore*), which the tool references as a project
reference and calls in process through the public API of the library, the same API that a library
consumer uses. The tool package carries the Ste100MarkCore assembly and its dependencies, so
installing the tool installs the lint engine. The library is also published as its own package.

```mermaid
flowchart TD
    Program
    subgraph Cli
        Context
        HelpCommand
    end
    subgraph SelfTest
        Validation
    end
    subgraph Utilities
        PathHelpers
    end
    subgraph Ste100MarkCore
        subgraph Linting
            Linter
            DiagnosticReporter
            OutputFormat
            RuleCatalog
        end
        subgraph Help
            Ste100MarkHelp
        end
    end
    Program --> HelpCommand
    Program --> Context
    Program --> Linter
    Program --> DiagnosticReporter
    Program --> Validation
    Program --> RuleCatalog
    Validation --> Program
    Validation --> PathHelpers
    Context --> PathHelpers
    Context -.-> OutputFormat
    HelpCommand --> Ste100MarkHelp
```

The diagram shows the principal units and their main relationships; the *Ste100MarkCore*,
*Linting*, and *Help* designs list every unit of the library. `Context` has no contract with the
library other than the dotted edge: it uses the `OutputFormat` enum of the public API for the
`--format` option. `Program` uses the public `Linter` and `DiagnosticReporter` units as any
library consumer does, and `HelpCommand` composes the help source of the library, `Ste100MarkHelp`,
with the cards of the tool.

`Program` is the entry point. It first offers the arguments to `HelpCommand`, which answers the
`help` command from the library help cards and the built-in help cards of the tool; otherwise it
creates a `Context` from the `Cli` subsystem, dispatches to `RuleCatalog.ToJson` when
`--list-rules` is passed, dispatches to `Validation.Run` when `--validate` is passed, runs the lint
orchestration (`RunToolLogic`: the options of `Context` into a `Linter`, the report from
`DiagnosticReporter`, and the outcome of the `LintResult` into the exit code) otherwise, and
returns the exit code from `Context`. `Validation` is therefore a distinct
Program dispatch mode, not a recursive call path back into `Program`; within its own workflow
it may create additional `Context` instances and invoke `Program.Run` to exercise specific
behaviors during self-testing. `Validation` also uses `PathHelpers` to construct safe
temporary file paths, and `Context` and `Validation` both use `PathHelpers` to create the folder of
an output file before writing it. Output ownership is shared through the supplied `Context`: `Program`
writes banner, help, and version text through `context.WriteLine`; `Validation` writes
validation progress, summaries, and failures through the same context; and `Program` writes the
report that `DiagnosticReporter` formats, as the only report text, through the same context. The
library itself never writes to the console or to the log file.

## External Interfaces

**Command-Line Interface**: The primary input interface for tool invocation.

- *Type*: CLI.
- *Role*: Consumer (the host environment invokes the system with command-line arguments).
- *Contract*: Accepts the `help` command as the first argument (see Help Command below), or
  positional Markdown glob arguments `[globs...]` plus
  `-v`/`--version`, `-?`/`-h`/`--help`, `--silent`, `--validate`, `--results <file>`,
  `--result <file>` (legacy alias for `--results`), `--depth <n>`, `--log <file>`,
  `--config <file>`, `--file-access <follow|within|block>`, `--allow-root <folder or file>`,
  `--format <text|json|json-detailed>`, `--context-lines <n>`, `--strict`,
  `--allow-empty`, and `--list-rules`. `--file-access` and `--allow-root` are the file-access options
  of the shared FileScope command-line contract: they decide how the files that the configuration names are
  opened (see *File Access* below). `--format json-detailed` writes the JSON report with the
  evidence of each dictionary finding added. `--context-lines` sets the number of source lines
  shown before and after a finding in that evidence, from 0 to 10 (default 2), and is accepted
  only together with `--format json-detailed`; any other use is an argument error. Returns exit
  code 0 when no failure condition is detected, exit code 1 for invalid arguments,
  configuration or dictionary load failures, any error-severity lint finding, or
  warn-severity findings when `--strict` is active, and exit code 2 when the resolved file
  selection matched zero files and `--allow-empty` was not specified (unless a genuine error
  was also reported, which always takes precedence over the empty-selection code).
- *Constraints*: Unknown flags are rejected, and an option that takes a value does not accept
  another option of the tool as that value. Positional globs replace the configured
  `include`/`exclude` file-selection patterns for that invocation.
  *Error reporting and `--silent`/`--log`*: argument errors, and a log file that cannot be
  opened, are found while the `Context` is being created, before `--silent` and `--log` take
  effect, so they are always printed to stderr and never logged. Every error found after that
  is reported through `Context.WriteError`: `--silent` hides it from the console, `--log`
  records it, and the exit code is 1 either way. An expected failure that escapes to
  `Program.Main` is printed to stderr like an argument error.

**Help Command**: Built-in help, answered from the help cards of the library and the help cards
embedded in the tool assembly.

- *Type*: CLI.
- *Role*: Provider.
- *Contract*: `ste100mark help` prints the topic index (a `Help topics (ste100mark help <topic>):`
  header, then an id and description row for each topic: first the topics of the library, then the
  topics of the tool) and `ste100mark help <topic>` prints a topic card with its examples; HelpCards
  adds `--example`, `--search`, and `--json`. Returns exit
  code 0 for success, 2 for a wrong help argument or an unknown topic, and 70 for a defective card
  catalog. Exit code 2 therefore has two meanings: in a lint run it means that the file selection
  matched zero files. The two cannot occur in the same invocation.
- *Constraints*: `help` must be the first argument. It is answered before the options are parsed,
  so `--silent` and `--log` do not apply and no banner is printed. A file named `help` is linted
  by writing it as `./help` or by not giving it first.

**Standard Output**: Normal program output written to `Console.Out`.

- *Type*: Standard I/O.
- *Role*: Provider.
- *Contract*: Writes version, banner, help text, validation summary, text diagnostics, or a
  single JSON diagnostic document depending on the selected execution path. Text-mode lint
  output emits one line per diagnostic followed by a summary line.
- *Constraints*: When `--format json` is used for linting, banner output is suppressed so
  stdout contains exactly one parseable JSON document.

**Standard Error**: Error message output written to `Console.Error`.

- *Type*: Standard I/O.
- *Role*: Provider.
- *Contract*: Writes expected errors such as invalid arguments, configuration-file failures,
  dictionary-file failures, validation-output failures, and the final text-mode lint failure
  summary.
- *Constraints*: Errors reported through the context are suppressed when `--silent` is active,
  but the exit code is still set to 1; argument errors are always written (see *Error reporting*
  under Command-Line Interface). In JSON lint mode, additional error
  lines are intentionally avoided so machine consumers can parse the single JSON document.

**Log File**: Optional persistent output file.

- *Type*: File.
- *Role*: Provider.
- *Contract*: When `--log <file>` is supplied, all `Context.WriteLine` and `Context.WriteError`
  output is written to the file regardless of `--silent`. The file is truncated at open, and its
  folder is created when it does not exist.
- *Constraints*: The path must be writable; failure to create the folder or open the file raises
  an `InvalidOperationException` and causes exit code 1.

**Library Report**: The text and JSON reports are produced by the library and are not formatted by
the tool.

- *Type*: Data.
- *Role*: Consumer.
- *Contract*: The tool writes the string that `DiagnosticReporter.Format` returns for the
  `LintResult` of the run, with the `OutputFormat` of `--format`, as the only report text. A
  library consumer that formats the same result with the same options gets the same text.
- *Constraints*: The tool adds only the banner, which it suppresses for the JSON formats, and the
  closing error line of a failed text-mode run; it does not change the report.

**Results File**: Optional self-validation results file.

- *Type*: File.
- *Role*: Provider.
- *Contract*: When `--results <file>` is supplied alongside `--validate`, self-validation
  results are serialized to the file. Extension `.trx` selects MSTest TRX format; `.xml`
  selects JUnit XML format. The folder of the file is created when it does not exist.
- *Constraints*: Any other extension causes an error message and exit code 1; no file is
  written. A folder that cannot be created, or a file that cannot be written, is reported
  through `Context.WriteError` and causes exit code 1.

**Lint Configuration File**: Optional YAML file controlling lint scope and rule tuning.

- *Type*: File.
- *Role*: Consumer.
- *Contract*: When `--config <file>` is supplied, the file is parsed as the `LintConfig`
  schema. When `--config` is omitted, `.ste100mark.yaml` in the current working directory is
  loaded only if present; otherwise built-in defaults are used.
- *Constraints*: The file must exist and parse as valid YAML when explicitly selected.
  Relative dictionary-file paths inside the configuration are resolved from the configuration
  file's directory.

**File Access**: The options `--file-access` and `--allow-root` and the scope that they select.

- *Type*: CLI options, parsed by the `FileAccessCommandLine` helper of FileScope.
- *Role*: Consumer.
- *Contract*: The mode is `follow` (the default, which reads any path and follows every link, as earlier
  versions did), `within` (a file must be inside the allowed roots), or `block` (the same, and no link
  is followed). `--allow-root` adds an allowed root, can be repeated, and implies `within`. Without a root, the
  roots of a contained mode are the working directory and the folder of the `--config` file. The contained scope
  confines the files that the configuration names: the dictionary, the glossary and deprecated-terms files, and the
  `include` and `exclude` patterns. The paths that the user types stay trusted: the positional globs and the files
  that they select, `--config` and the default `.ste100mark.yaml` of the working directory, `--log`, and
  `--results`. A `${VAR}` reference in a glossary path is refused in a contained mode.
- *Constraints*: A path outside the roots, a path through a link in the `block` mode, and a hard-linked file are
  configuration errors that name the path, with exit code 1; the run never checks fewer files without saying so.
  The legacy values `any`, `roots`, and `no-symlinks` are refused with an error that names the replacement, and
  `--allow-root` cannot go with `--file-access follow`. A root on a network share and hard links are refused in the
  contained modes; use `follow` for them. The messages are those of the shared helper.

**Project Dictionary File**: Optional YAML vocabulary file referenced by
`dictionary.file`.

- *Type*: File.
- *Role*: Consumer.
- *Contract*: When configured, the file is loaded into the effective lint dictionary and
  merged over the embedded baseline dictionary before inline allow/disallow/ignore lists are
  applied.
- *Constraints*: The file must exist and parse as valid YAML. The effective dictionary is
  case-insensitive and term based.

> **Dictionary notice:** The embedded default dictionary is a small, originally-authored,
> representative example. It is **not** the official ASD-STE100 Part 2 Dictionary.
> Projects that require true ASD-STE100 Issue 9 compliance must supply your
> organization's licensed ASD-STE100 dictionary through dictionary.file.

## Dependencies

- **Ste100MarkCore** (system): the lint engine library. `Program` calls its `Linter`,
  `DiagnosticReporter`, and `RuleCatalog` units, `Context` uses its `OutputFormat` enum, and
  `HelpCommand` composes its `Ste100MarkHelp` help source. The tool uses only the public API of the
  library. The library brings the runtime OTS items SharpYaml, PartOfSpeech, FileScope, and
  HelpCards; the tool references only the `YamlException` type of
  SharpYaml, in `Program.IsExpectedError`, through the package reference that the library
  provides. See *Ste100MarkCore*.
- **DemaConsulting.FileScope**: the tool uses it directly, with an explicit package reference, for the
  trusted scope of the command line, the content scope that the file-access options select, and the shared
  help lines and messages of those options (`FileAccessCommandLine`). See *FileScope*.
- **DemaConsulting.TestResults**: provides `TestResults`, `TestResult`, and `TestOutcome` for
  accumulating self-validation results, and `TrxSerializer` and `JUnitSerializer`
  (`DemaConsulting.TestResults.IO`) for writing results files. See *TestResults*.
- **DemaConsulting.HelpCards**: loads, validates, composes, and serves the help cards of the
  tool and of the library for the `help` command. See *HelpCards*.

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

1. The host environment starts the tool process and passes command-line arguments to
   `Program.Main`.
2. `Program.Main` offers the arguments to `HelpCommand.TryRun`. When the first argument is
   `help`, the help command builds the card catalog (the library cards, the tool cards, and the
   tool overlays), writes its answer to the console, and
   `Program.Main` returns its exit code. Any other first argument returns at once without
   building the catalog.
3. `Program.Main` calls `Context.Create(args)`, which parses the arguments and opens the log
   file if `--log` was specified. An `ArgumentException` or `InvalidOperationException` at
   this point is caught, written to stderr, and causes exit code 1.
4. `Program.Run(context)` inspects the parsed flags and dispatches to one handler:
   - `--version` flag → `context.WriteLine(Version)`, then return.
   - `--list-rules` flag → `context.WriteLine(RuleCatalog.ToJson())`, then return (dispatched
     before the banner, like `--version`, so stdout remains a single parseable JSON document).
   - Otherwise, `PrintBanner` is called first unless linting JSON output was requested; then:
     - `--help` flag → `PrintHelp(context)`, which ends with the pointer to the help command,
       then return.
     - `--validate` flag → `Validation.Run(context)`.
     - No action flag → `RunToolLogic(context)`.
5. `RunToolLogic` creates the trusted scope of the command line and, from the file-access options, the content scope,
   loads the configuration through the trusted scope, creates a `LinterOptions` from the options of the `Context` with
   the content scope, and then a `Linter`. The `Linter` (in Ste100MarkCore) loads the merged dictionary through the
   content scope, resolves the Markdown file set, extracts prose segments, and evaluates structural and dictionary
   rules. `RunToolLogic` calls `LintFiles` with the trusted scope when globs were given and `LintConfiguredFiles`
   otherwise, writes `DiagnosticReporter.Format` of the `LintResult` as the only report text, and maps
   `LintResult.Outcome` to the exit code and, in text mode, to the closing error line. A `LintConfigurationException`,
   which includes a file that the content scope refuses, is an expected error: it is written through
   `Context.WriteError` and causes exit code 1.
6. `Validation.Run` or `RunToolLogic` drives `Context.ExitCode` by calling `WriteError`,
   `WriteNoFilesMatchedError`, `MarkFailure`, or `MarkNoFilesMatched` when a failure condition is
   detected.
7. `Program.Main` returns `context.ExitCode` (0 if no errors were reported, 1 for a failure, 2 for an
   empty file selection). An
   expected failure that escapes to `Program.Main` (an argument, operation, file-system,
   bad-data, lint configuration, or YAML parse exception; see `Program.IsExpectedError`) is written to stderr as
   `Error: {message}` and causes exit code 1; any other exception is written as
   `Unexpected error: {message}` and re-thrown.

## Design Constraints

- Platform: multi-targets net10.0 and net11.0 framework compatibility specifications
  on Windows, Linux, and macOS.
- Threading: single-threaded console application; no shared mutable state between invocations.
- Immutability: `Context` properties are set once at construction via `init` accessors and are
  read-only thereafter.
- Resource lifecycle: `Context` implements `IDisposable`; callers must dispose it to flush and
  close any open log file handle.
- Path safety: all caller-supplied path components are validated by `PathHelpers.SafePathCombine`
  before file-system use in the self-validation workflow.
- Output folders: every output file path (log file and results file) is passed to
  `PathHelpers.CreateParentDirectory` before the file is written, so a missing folder is created
  the same way for every output.
- Configuration format: lint configuration and project dictionary files use YAML read by the library with SharpYaml,
  with kebab-case keys.
- File selection semantics: include, exclude, and override pattern matching uses the glob syntax
  of FileScope, relative to the current working directory or configuration directory, as
  applicable; the tool passes the glob arguments to the library unchanged.
- File access: the paths that the user types are read through a trusted scope, and the files that the
  configuration names through the content scope of the file-access options, which is trusted by default.
