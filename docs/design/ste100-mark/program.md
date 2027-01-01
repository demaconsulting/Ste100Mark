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
  `FormatException`, `InvalidDataException`, and SharpYaml's `YamlException`; false otherwise.
- *Preconditions*: None.
- *Postconditions*: None; the method has no side effects.

The listed failures are caused by what the user supplied (arguments, files, or data), so they
are reported as a plain error rather than as a defect. The tool parses YAML configuration and
dictionary files with SharpYaml, so `YamlException` is in the list; it has no network code, so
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
including the lint-related options `--config`, `--file-access`, `--allow-root`, `--format` (`text`,
`json`, or `json-detailed`),
`--context-lines`, `--strict`, `--allow-empty`, `--list-rules`, and the
optional input glob arguments used by the main lint workflow, plus a summary of the three exit
codes (0/1/2) and when `--allow-empty` changes that outcome. The two file-access lines are
`FileAccessCommandLine.HelpLines` of the shared helper, word for word. The table pads every usage to one
column (30 characters, which holds the longest help line) and puts an option whose usage is longer, such as
`--format <text|json|json-detailed>`, on a line of its own. A paragraph states which paths are
confined and which stay trusted. It ends with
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

The method runs six steps:

1. It creates the two scopes of the run. The trusted scope `host` (`Scope.Trusted()`, at the working
   directory) reads the paths that the user typed. The content scope is
   `Context.FileAccess.CreateContentScope(host.BaseDirectory, sourceFiles)`, where `sourceFiles` is the
   `--config` path when it was given. It is created before any input is read, so every mistake of the
   options is reported first. With the default mode `follow` it is a trusted scope, and with `within`, `block`, or
   `--allow-root` it is a contained scope over the roots: the ones given, else the working directory and the
   folder of the `--config` file.
2. It loads the configuration through `host`, not through the content scope: the named `--config` file,
   or else `.ste100mark.yaml` of the working directory when that file exists, with
   `LintConfig.FromFile(host, path)`. The configuration file is a path that the user typed, so it stays
   readable even when the roots exclude its folder. The folder of the file, or the working directory,
   is the `ConfigDirectory` of the options, which is what `Linter.FromConfigFile` and `Linter.FromDirectory` do.
3. It creates a `LinterOptions` from the context: `Strict`, `AllowEmptySelection` (from
   `AllowEmpty`), `DetailedFindings` (true for the `json-detailed` format), `ContextLines`
   (0 to 10, default 2; only the `json-detailed` evidence uses it, and `Context.Create` has
   already rejected `--context-lines` with any other format), the `ConfigDirectory`, and the content scope as
   `Scope`. It creates the `Linter` with them, so the dictionary, glossary, and deprecated-terms files are
   read through the content scope.
4. It calls `Linter.LintFiles(host, globs)` with the glob arguments when there are any, so the positional globs replace
   the configured `include` and `exclude` patterns and the files that they select are read through the trusted scope,
   and `Linter.LintConfiguredFiles()` otherwise, which uses the content scope of the options. The configured `include`
   and `exclude` patterns are relative to the folder of the configuration file: for an external `--config` file the
   library anchors them at that folder (the `ConfigDirectory` of the options) in the text, before the content scope
   judges them, so a pattern such as `docs/*.md` selects the files beside the configuration file and not those of the
   working directory. The decision to allow or refuse the selected path stays with the content scope. For the default
   file the folder is the working directory, so nothing changes. The display paths and the profile globs stay relative
   to the working directory.
5. It writes the string from `DiagnosticReporter.Format` as the only report text, with the
   `OutputFormat` of the context and the `--allow-empty` advice of the tool for an empty
   selection. The tool does no formatting of its own, so the output equals the library report for
   the same result.
6. It maps `LintResult.Outcome` to the exit state. `NoFilesMatched` calls
   `Context.MarkNoFilesMatched` in the JSON formats and `Context.WriteNoFilesMatchedError` in
   text mode (exit code 2). `Failed` calls `Context.MarkFailure` in the JSON formats; in text
   mode it writes the closing line "Ste100Mark found linting issues" with the number of errors,
   or with the number of warnings that `--strict` promoted to errors, through `Context.WriteError`
   (exit code 1). `Success` leaves the exit code 0. The numeric values of `LintOutcome` equal the
   exit codes.

A `LintConfigurationException` from steps 2 to 4 is an expected, user-correctable error: the
method catches it and writes its message through `Context.WriteError`, so the message goes to
stderr and the log file as any other lint failure, and the exit code is 1. This includes a file that
the content scope refuses: the message names the path, and the run is an error and not an empty selection, so
a refused file never makes the tool check fewer files without saying so. A mistake that the helper finds in
step 1 (a root that does not exist, `--allow-root` with `--file-access follow`, a root on a network share) is a
`PathException` or a `PathAccessException`, which `Main` prints as `Error: {message}` like any
argument error.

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
- **Linter**, **DiagnosticReporter**, **LintResult**, **LintConfig**, and **LinterOptions** (Ste100MarkCore) —
  `Program.RunToolLogic` loads the configuration with `LintConfig.FromFile(Scope, string)`, creates the `Linter` from
  the options, calls its lint methods, formats the result with `DiagnosticReporter`, and reads `LintResult.Outcome`.
  Only the public API of the library is used, and `Context` is never passed to the library.
- **FileScope** (OTS) — the trusted `Scope` for the command line, the content scope that
  `FileAccessCommandLine.CreateContentScope` creates, and `FileAccessCommandLine.HelpLines` for the usage text; see
  *FileScope*.
- **LintConfigurationException** (Ste100MarkCore) — an expected error of the lint path.

### Callers

N/A - entry point, called by the host environment.
