## Program

![Ste100Mark Structure](Ste100MarkView.svg)

### Purpose

`Program` is the entry point and execution orchestrator for the Ste100Mark. Its single
responsibility is to hand the `help` command to `HelpCommand`, otherwise create a `Context`
from the command-line arguments, dispatch to the appropriate handler based on the parsed flags,
and return the exit code.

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
- *Returns*: `bool` — true for `ArgumentException`, `InvalidOperationException`, `IOException`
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
behavior before dispatch: the banner is suppressed only when `context.Format == OutputFormat.Json`
and both `context.Help` and `context.Validate` are false, because the main lint path must keep
stdout to a single JSON document. For all other paths, including `--help --format json` and
`--validate --format json`, `Run` prints the banner first. After that it dispatches in order:
(1) help via `PrintHelp`; (2) self-validation via `Validation.Run(context)`; (3) main lint tool
logic via `RunToolLogic(context)`. Exactly one path runs per invocation.

**PrintBanner**: Writes the tool name, version, and copyright line to `context`.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

**PrintHelp**: Writes the usage synopsis (including `ste100mark help [topic]`) and the umbrella
CLI options table to `context`,
including the lint-related options `--config`, `--format`, `--strict`, `--allow-empty`,
`--list-rules`, and the
optional input glob arguments used by the main lint workflow, plus a summary of the three exit
codes (0/1/2) and when `--allow-empty` changes that outcome. It ends with
`HelpCommand.Default.Footer`, the pointer to the help command.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

**RunToolLogic**: Invokes the current main lint tool implementation by calling
`Linter.Run(context)`. The method remains the structural hook where downstream projects could
replace the dispatched tool behavior, but in the current implementation it routes directly to the
linter.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

### Error Handling

`Main` handles errors at two levels. Expected errors (those for which `IsExpectedError` returns
true: argument, operation, file-system, bad-data, and YAML parse exceptions) are written to stderr as
`"Error: {message}"` and cause exit code 1 without a stack trace. Unexpected errors
(`Exception`) are written to stderr as `"Unexpected error: {message}"` and re-thrown so the
runtime can record them in event logs.
`Run`, `PrintBanner`, `PrintHelp`, and `RunToolLogic` do not catch exceptions; all errors
propagate to `Main`.

### Dependencies

- **HelpCommand** — `Program.Main` offers the arguments to `HelpCommand.Default.TryRun` before
  the options are parsed, and `PrintHelp` writes `HelpCommand.Default.Footer`.
- **Context** — `Program` reads parsed flags from `Context` and calls `Context.WriteLine` and
  `Context.WriteError` for all output.
- **RuleCatalog** (Ste100MarkCore) — `Program.Run` calls `RuleCatalog.ToJson()` when `context.ListRules`
  is set.
- **Validation** — `Program.Run` calls `Validation.Run(context)` when the `--validate` flag is
  set.
- **Linter** (Ste100MarkCore) — `Program.RunToolLogic` calls `Linter.Run(context)` for the main lint
  execution path; `Context` is passed as the `ILintRunContext` host.

### Callers

N/A - entry point, called by the host environment.
