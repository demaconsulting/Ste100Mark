## Program

![Ste100Mark Structure](Ste100MarkView.svg)

### Purpose

`Program` is the entry point and execution orchestrator for the Ste100Mark. Its single
responsibility is to hand the `help` command to `HelpCommand`, otherwise create a `Context`
from the command-line arguments, dispatch to the appropriate handler based on the parsed flags,
and return the exit code. For the main lint path it is also the only consumer of the public lint
API of the Ste100MarkCore library: it turns the options of the `Context` into a linter run and the
result of the run into the report and the exit code, and it holds no lint logic of its own.

### Data Model

**Version**: `string` (static property) — The tool version read from
`AssemblyInformationalVersionAttribute` on every access, falling back to `AssemblyVersion`, then
`"0.0.0"`. No caching is applied; callers that need the value more than once should store it
locally.

### Key Methods

**Main**: Entry point for the tool process.

- *Parameters*: `string[] args` — command-line arguments from the host environment.
- *Returns*: `int` — exit code; 0 for success, 1 for expected errors, 2 for a file selection
  that matched zero files; for the `help` command, the exit code of `HelpCommand` (see *Help
  Command* in the system design).
- *Preconditions*: None.
- *Postconditions*: Exit code reflects whether any errors were reported during execution.

First calls `HelpCommand.Default.TryRun(args, out exitCode)`. The `help` command is not an
option, so `Context.Create` would treat it as a glob; when the help command answers, `Main`
returns its exit code. Otherwise creates a `Context` using `Context.Create(args)`, calls
`Run(context)`, and returns `context.ExitCode`. Catches any exception for which `IsExpectedError`
returns true — writes `"Error: {message}"` to stderr and returns 1. Catches any other `Exception`
— writes `"Unexpected error: {message}"` to stderr and re-throws so the runtime can record it.

**IsExpectedError**: Classifies an exception that reached `Main`.

- *Parameters*: `Exception ex` — the exception; not null.
- *Returns*: `bool` — true for `ArgumentException`, `InvalidOperationException`,
  `LintConfigurationException` (the library error for configuration, dictionary, glossary, and
  file-pattern problems), `IOException`
  (and its subclasses, such as `FileNotFoundException`), `UnauthorizedAccessException`,
  `FormatException`, `InvalidDataException`, and YamlDotNet's `YamlException`; false otherwise.
- *Preconditions*: None.
- *Postconditions*: None; the method has no side effects.

The listed failures are caused by what the user supplied (arguments, files, or data), so they
are reported as a plain error rather than as a defect. The tool parses YAML configuration and
dictionary files with YamlDotNet, so `YamlException` is in the list; it has no network code, so
no HTTP exception is listed. A new parser or network dependency adds its exceptions to this
single list.

**Run**: Dispatches execution based on parsed flags.

- *Parameters*: `Context context` — the parsed context.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Exactly one handler has been called.

Inspects flags in priority order. First, if `context.Version` is true, it writes only the
version string and returns without printing the banner. Next, if `context.ListRules` is true, it
writes `RuleCatalog.ToJson()` and returns, also without printing the banner - dispatched at this
priority (immediately after `--version`, ahead of the banner decision) specifically so that
`--list-rules` output remains a single parseable JSON document regardless of any other flags
supplied alongside it, mirroring `--version`'s no-banner behavior. Otherwise it determines banner
behavior before dispatch: the banner is suppressed only when `context.Format` is a JSON format
(`OutputFormat.IsJson()`) and both `context.Help` and `context.Validate` are false, because the main lint path must keep
stdout to a single JSON document. For all other paths, including `--help --format json` and
`--validate --format json`, `Run` prints the banner first. After that it dispatches in order:
(1) help via `PrintHelp`; (2) self-validation via `Validation.Run(context)`; (3) main lint tool
logic via `RunToolLogic(context)`. Exactly one path runs per invocation.

**PrintBanner**: Writes the tool name, version, and copyright line to `context`.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

**PrintHelp**: Writes the usage synopsis (including `ste100mark help [topic]`) and the umbrella
CLI options table to `context`,
including the lint-related options `--config`, `--format` (`text`, `json`, or `json-detailed`),
`--context-lines`, `--strict`, `--allow-empty`, `--list-rules`, and the
optional input glob arguments used by the main lint workflow, plus a summary of the three exit
codes (0/1/2) and when `--allow-empty` changes that outcome. It ends with
`HelpCommand.Default.Footer`, the pointer to the help command.

The help text states that `json-detailed` adds evidence to the JSON report, and that
`--context-lines <#>` sets the number of context lines per finding for `json-detailed`, from 0 to
10 with a default of 2. The option applies only to the `json-detailed` format: `Context.Create`
rejects it with any other format.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

**RunToolLogic**: Runs the main lint workflow through the public API of the Ste100MarkCore
library and turns the result into the report and the exit code.

- *Parameters*: `Context context` — output target and source of the run options.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: The report is written to the context, and the context holds the exit state
  that matches `LintResult.Outcome`.

The method runs five steps:

1. It creates a `LinterOptions` from the context: `Strict`, `AllowEmptySelection` (from
   `AllowEmpty`), `DetailedFindings` (true for the `json-detailed` format), and `ContextLines`
   (0 to 10, default 2; only the `json-detailed` evidence uses it, and `Context.Create` has
   already rejected `--context-lines` with any other format).
2. It creates a `Linter` with `Linter.FromConfigFile` when `--config` was given, and with
   `Linter.FromDirectory` for the current folder otherwise, which loads `.ste100mark.yaml` only
   when that file exists.
3. It calls `Linter.LintFiles` with the glob arguments when there are any, and
   `Linter.LintConfiguredFiles` otherwise, so the positional globs replace the configured
   `include` and `exclude` patterns.
4. It writes the string from `DiagnosticReporter.Format` as the only report text, with the
   `OutputFormat` of the context and the `--allow-empty` advice of the tool for an empty
   selection. The tool does no formatting of its own, so the output equals the library report for
   the same result.
5. It maps `LintResult.Outcome` to the exit state. `NoFilesMatched` calls
   `Context.MarkNoFilesMatched` in the JSON formats and `Context.WriteNoFilesMatchedError` in
   text mode (exit code 2). `Failed` calls `Context.MarkFailure` in the JSON formats; in text
   mode it writes the closing line "Ste100Mark found linting issues" with the number of errors,
   or with the number of warnings that `--strict` promoted to errors, through `Context.WriteError`
   (exit code 1). `Success` leaves the exit code 0. The numeric values of `LintOutcome` equal the
   exit codes.

A `LintConfigurationException` from steps 2 and 3 is an expected, user-correctable error: the
method catches it and writes its message through `Context.WriteError`, so the message goes to
stderr and the log file as any other lint failure, and the exit code is 1.

### Error Handling

`Main` handles errors at two levels. Expected errors (those for which `IsExpectedError` returns
true: argument, operation, file-system, bad-data, lint configuration, and YAML parse exceptions) are written to
stderr as
`"Error: {message}"` and cause exit code 1 without a stack trace. Unexpected errors
(`Exception`) are written to stderr as `"Unexpected error: {message}"` and re-thrown so the
runtime can record them in event logs.
`Run`, `PrintBanner`, and `PrintHelp` do not catch exceptions; all errors
propagate to `Main`. `RunToolLogic` catches `LintConfigurationException` only, and reports it
through `Context.WriteError` so that `--silent` and `--log` apply.

### Dependencies

- **HelpCommand** — `Program.Main` offers the arguments to `HelpCommand.Default.TryRun` before
  the options are parsed, and `PrintHelp` writes `HelpCommand.Default.Footer`.
- **Context** — `Program` reads parsed flags from `Context` and calls `Context.WriteLine` and
  `Context.WriteError` for all output.
- **RuleCatalog** (Ste100MarkCore) — `Program.Run` calls `RuleCatalog.ToJson()` when `context.ListRules`
  is set.
- **Validation** — `Program.Run` calls `Validation.Run(context)` when the `--validate` flag is
  set.
- **Linter**, **DiagnosticReporter**, **LintResult**, and **LinterOptions** (Ste100MarkCore) —
  `Program.RunToolLogic` creates the `Linter` from the options, calls its lint methods, formats
  the result with `DiagnosticReporter`, and reads `LintResult.Outcome`. Only the public API of
  the library is used, and `Context` is never passed to the library.
- **LintConfigurationException** (Ste100MarkCore) — an expected error of the lint path.

### Callers

N/A - entry point, called by the host environment.
