# Ste100Mark

![Ste100Mark Structure](Ste100MarkView.svg)

## Architecture

The Ste100Mark is a command-line application built on .NET. It is structured as one
system containing one top-level unit (`Program`) and four subsystems (`Cli`, `Linting`,
`SelfTest`, and `Utilities`):

```mermaid
flowchart TD
    Program
    subgraph Cli
        Context
        HelpCommand
    end
    subgraph Linting
        Severity
        Diagnostic
        LintConfig
        LintDictionary
        LintGlossary
        PhraseIndex
        MarkdownProseExtractor
        SentenceAnalyzer
        StructuralRules
        DictionaryChecker
        PartOfSpeechResolver
        DiagnosticReporter
        Linter
        RuleCatalog
    end
    subgraph SelfTest
        Validation
    end
    subgraph Utilities
        PathHelpers
    end
    Program --> HelpCommand
    Program --> Context
    Program --> Linter
    Program --> Validation
    Program --> RuleCatalog
    Validation --> Program
    Validation --> PathHelpers
    Context --> PathHelpers
    Linter --> LintConfig
    Linter --> LintDictionary
    Linter --> LintGlossary
    Linter --> PhraseIndex
    Linter --> MarkdownProseExtractor
    MarkdownProseExtractor --> StructuralRules
    MarkdownProseExtractor --> DictionaryChecker
    StructuralRules --> SentenceAnalyzer
    StructuralRules --> Diagnostic
    DictionaryChecker --> Diagnostic
    DictionaryChecker --> PartOfSpeechResolver
    DictionaryChecker --> PhraseIndex
    Linter --> DiagnosticReporter
```

The diagram shows the principal units and their main relationships; the `Linting` subsystem
design lists every unit. `PartOfSpeechResolver` is the unit through which `DictionaryChecker`
uses the PartOfSpeech OTS tagger to decide whether a matched term is used as a noun or a verb.

`Program` is the entry point. It first offers the arguments to `HelpCommand`, which answers the
`help` command from the built-in help cards; otherwise it creates a `Context` from the `Cli`
subsystem, dispatches to `RuleCatalog.ToJson` when `--list-rules` is passed, dispatches to
`Validation.Run` when `--validate` is passed, dispatches to `Linter.Run`
otherwise, and returns the exit code from `Context`. `Validation` is therefore a distinct
Program dispatch mode, not a recursive call path back into `Program`; within its own workflow
it may create additional `Context` instances and invoke `Program.Run` to exercise specific
behaviors during self-testing. `Validation` also uses `PathHelpers` to construct safe
temporary file paths, and `Context` and `Validation` both use `PathHelpers` to create the folder of
an output file before writing it. Output ownership is shared through the supplied `Context`: `Program`
writes banner, help, and version text through `context.WriteLine`; `Validation` writes
validation progress, summaries, and failures through the same context; and `Linter` writes
diagnostics and summaries through `DiagnosticReporter` into that context's output channels.

## External Interfaces

**Command-Line Interface**: The primary input interface for tool invocation.

- *Type*: CLI.
- *Role*: Consumer (the host environment invokes the system with command-line arguments).
- *Contract*: Accepts the `help` command as the first argument (see Help Command below), or
  positional Markdown glob arguments `[globs...]` plus
  `-v`/`--version`, `-?`/`-h`/`--help`, `--silent`, `--validate`, `--results <file>`,
  `--result <file>` (legacy alias for `--results`), `--depth <n>`, `--log <file>`,
  `--config <file>`, `--format <text|json>`, `--strict`, `--allow-empty`, and
  `--list-rules`. Returns exit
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

**Help Command**: Built-in help, answered from help cards embedded in the tool assembly.

- *Type*: CLI.
- *Role*: Provider.
- *Contract*: `ste100mark help` prints the topic index (a `Help topics (ste100mark help <topic>):`
  header, then an id and description row for each topic) and `ste100mark help <topic>` prints a
  topic card with its examples; HelpCards adds `--example`, `--search`, and `--json`. Returns exit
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

- **DemaConsulting.TestResults**: provides `TestResults`, `TestResult`, and `TestOutcome` for
  accumulating self-validation results, and `TrxSerializer` and `JUnitSerializer`
  (`DemaConsulting.TestResults.IO`) for writing results files. See *TestResults*.
- **YamlDotNet**: provides YAML deserialization for `.ste100mark.yaml` and project dictionary
  files. See *YamlDotNet*.
- **DemaConsulting.PartOfSpeech**: provides the part-of-speech
  tagger used to resolve noun, verb, adjective, and adverb usage of dictionary terms and preserve
  confident determiner evidence. See *PartOfSpeech*.
- **Microsoft.Extensions.FileSystemGlobbing**: provides glob evaluation for file selection and
  mode overrides. See *Microsoft.Extensions.FileSystemGlobbing*.
- **DemaConsulting.HelpCards**: loads, validates, and serves the built-in help cards for the
  `help` command. See *HelpCards*.

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

1. The host environment starts the tool process and passes command-line arguments to
   `Program.Main`.
2. `Program.Main` offers the arguments to `HelpCommand.TryRun`. When the first argument is
   `help`, the help command builds the card catalog, writes its answer to the console, and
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
     - No action flag → `Linter.Run(context)`.
5. `Linter.Run` resolves the effective configuration path, loads `LintConfig`, loads the merged
   `LintDictionary`, resolves the Markdown file set, extracts prose segments, evaluates
   structural and dictionary rules, and reports diagnostics through `DiagnosticReporter`.
6. `Validation.Run` or `Linter.Run` drives `Context.ExitCode` by calling `WriteError` or
   `MarkFailure` when a failure condition is detected.
7. `Program.Main` returns `context.ExitCode` (0 if no errors were reported, 1 otherwise). An
   expected failure that escapes to `Program.Main` (an argument, operation, file-system,
   bad-data, or YAML parse exception; see `Program.IsExpectedError`) is written to stderr as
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
- Configuration format: lint configuration and project dictionary files use YAML parsed through
  YamlDotNet's hyphenated naming convention.
- File selection semantics: include, exclude, and override pattern matching uses
  Microsoft.Extensions.FileSystemGlobbing matcher semantics relative to the current working
  directory or configuration directory, as applicable.
