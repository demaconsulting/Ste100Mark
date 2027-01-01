### Context

![Cli Structure](CliView.svg)

#### Purpose

`Context` handles command-line argument parsing and program output for one tool invocation. Its
single responsibility is to parse the argument list, expose the parsed flags as read-only
properties, own the two output channels (console and log file), and derive the exit code from
whether any errors were reported.

#### Data Model

**_logWriter**: `StreamWriter?` — Log file writer; `null` when logging is not active.

**_hasErrors**: `bool` — Set to `true` on the first `WriteError` or `MarkFailure` call; once set,
cannot return to `false` within the same invocation.

**_noFilesMatched**: `bool` — Set to `true` by `WriteNoFilesMatchedError` or
`MarkNoFilesMatched` when the file selection matched zero files and this was not accepted via
`AllowEmpty`.

**Version**: `bool` — `true` when `-v` or `--version` was present in the argument list.

**Help**: `bool` — `true` when `-?`, `-h`, or `--help` was present in the argument list.

**Silent**: `bool` — `true` when `--silent` was present in the argument list.

**Validate**: `bool` — `true` when `--validate` was present in the argument list.

**ResultsFile**: `string?` — Path supplied after `--results` or `--result`, or `null` if
neither flag was present.

**HeadingDepth**: `int` — Heading depth for markdown output; valid range 1–6, default 1;
supplied via `--depth`.

**AllowEmpty**: `bool` — `true` when `--allow-empty` was present in the argument list; opts a
zero-matched file selection back into a success exit code instead of the distinct
`NoFilesMatchedExitCode`.

**ListRules**: `bool` — `true` when `--list-rules` was present in the argument list; requests
that `Program.Run` dispatch to the rule-catalog JSON output path instead of the main lint flow.

**FileAccess**: `FileAccessCommandLine` — the file-access options of the run, parsed by the shared
FileScope helper of that name. `--file-access <follow|within|block>` sets the mode, and
`--allow-root <folder or file>` adds an allowed root, can be repeated, and implies `within`. The helper
decides the values, the case and white-space tolerance, the default (`follow`, with no root), the
conflict of a root with `follow`, the legacy values, and every message, so the `Context` holds no copy of
them. `FileAccess.Mode`, `FileAccess.Roots`, and `FileAccess.IsContained` are the parsed state, and
`FileAccess.CreateContentScope` creates the scope that `Program` reads the files of the configuration
through.

**Format**: `OutputFormat` — selected output format from `--format`: `Text` (default), `Json` or
`JsonDetailed`. `OutputFormat` and the `OutputFormatExtensions.IsJson` helper belong to the public
API of the Ste100MarkCore library (see the `DiagnosticReporter` unit design). The helper is true for
both JSON formats and is used by `Program` wherever a JSON format must keep stdout to one document.

**ContextLines**: `int` — number of source lines shown before and after a finding in the
`json-detailed` report; valid range 0–10, default 2 (`DefaultContextLines`, `MaxContextLines`,
which are the constants of `LinterOptions` in the library, so the limit is declared once),
supplied via `--context-lines`. It is accepted only together with `--format json-detailed`; the
check runs after all arguments are parsed, so the order of the two flags does not matter, and any
other use throws `ArgumentException`.

**NoFilesMatchedExitCode**: `int` (const, `2`) — The distinct exit code returned by `ExitCode`
when the file selection matched zero files and `AllowEmpty` was not specified. Kept as a single
named constant so `Program`'s help text and the derivation logic below share one source of
truth.

**ExitCode**: `int` (derived) — Returns 1 if `_hasErrors` is true; otherwise returns
`NoFilesMatchedExitCode` (2) if `_noFilesMatched` is true; otherwise returns 0. `_hasErrors`
takes precedence so a genuine reported error is never masked by the zero-files exit code.

#### Key Methods

**Create**: Factory method that parses arguments and returns a fully initialized `Context`.

- *Parameters*: `string[] args` — raw command-line argument array.
- *Returns*: `Context` — a new instance with all flags set.
- *Preconditions*: `args` is not null.
- *Postconditions*: All flag properties reflect the parsed argument state, including
  `ListRules`; the log file is open
  if `--log` was supplied.

Delegates to the private `ArgumentParser` helper to parse flags, then opens the log file by
calling `OpenLogFile` if `--log` was present. The parser offers an argument that is `--file-access` or
`--allow-root` (`FileAccessCommandLine.IsOption`) to `FileAccess.Consume`, which reads the option
and its value, which is the next argument whatever it looks like, and returns the index after it; the two
option names are also in the list of known options, so `--log --file-access` reports a missing value of `--log`.
`OpenLogFile` first calls
`PathHelpers.CreateParentDirectory` so that a log file in a folder that does not exist yet can
be written. Throws `ArgumentException` for unknown or
malformed arguments; throws `InvalidOperationException` if the folder cannot be created or the
log file cannot be opened.

**WriteLine**: Writes a message to standard output and to the log file.

- *Parameters*: `string message` — the message to write.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Message is on stdout (unless `Silent`) and in the log file (if open).

**WriteError**: Writes an error message, sets the error state, and records to the log file.

- *Parameters*: `string message` — the error message.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_hasErrors` is true; message is on stderr in red (unless `Silent`) and in
  the log file (if open). Shares its console/log-writing body with
  `WriteNoFilesMatchedError` via the private `WriteErrorLine` helper.

**WriteNoFilesMatchedError**: Writes the zero-files-matched failure message and sets the
distinct exit-code state, without affecting `_hasErrors`.

- *Parameters*: `string message` — the error message.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_noFilesMatched` is true; message is on stderr in red (unless `Silent`)
  and in the log file (if open); `ExitCode` returns `NoFilesMatchedExitCode` (2) unless a
  separate error was also reported.

**MarkFailure**: Sets the failure exit-code state without any console or log output, for JSON
output mode where the single buffered JSON document must not be interleaved with a stderr line
(the failure counterpart of `MarkNoFilesMatched`).

- *Parameters*: None.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_hasErrors` is true, so `ExitCode` returns 1 (it takes precedence over
  `_noFilesMatched`); no output is produced on stdout, stderr, or in the log file. Calling it
  again has no further effect. `Program` calls it when a lint run fails in a JSON format, after
  it wrote the JSON report with `WriteLine`; use `WriteError` when a human-readable error line is
  also wanted.

**MarkNoFilesMatched**: Sets the zero-files-matched exit-code state without any console or log
output, for JSON output mode where the single buffered JSON document must not be interleaved
with a stderr line (mirrors `MarkFailure`).

- *Parameters*: None.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_noFilesMatched` is true; no output is produced.

**Dispose**: Disposes the log file writer and is idempotent.

- *Parameters*: None.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_logWriter` is disposed and set to null; any buffered log content is
  flushed. Repeated calls are safe, do not throw, and have no additional effect after the first
  successful disposal.

#### Error Handling

`Create` throws `ArgumentException` for any unrecognized flag ("Unsupported argument '{arg}'") or missing required value
("{option} requires {description}"). A `PathException` (a subclass of `ArgumentException`) from `FileAccess.Consume`
reports a legacy, invalid, or missing value of the two file-access options with the message of the shared helper, for
example "Option value 'roots' is not valid; --file-access takes follow, within, or block: write within instead of
roots." A conflict of `--allow-root` with `--file-access follow`, and a root that does not exist, are not found while
the arguments are parsed: the helper raises them when `Program` creates the content scope. A token that is one of the
tool's own option names (an exact match against the parser's list of known options) is treated as a missing value, so
`--log --silent` is an error rather than a log file named `--silent`; any other value, including one that starts with
`-`, is accepted. The exception is created without a parameter name, so its message is exactly the text above with no
`(Parameter 'args')` suffix. It throws `InvalidOperationException` ("Failed to open log file '{path}': {detail}") when
the folder of the `--log` file cannot be created or the file cannot be opened. Both exceptions propagate to
`Program.Main`.

`WriteLine` and `WriteError` do not throw; they write to whichever output channels are
available. `MarkFailure` and `MarkNoFilesMatched` only set a state flag and cannot throw.

`Dispose` is idempotent: repeated calls are safe and do not throw. Any disposal errors are
silently ignored.

#### Dependencies

- **PathHelpers** — `CreateParentDirectory` creates the folder of the log file.
- **OutputFormat** (Ste100MarkCore, Linting subsystem) — `Context` uses the public `OutputFormat`
  enum that the library declares for the `--format` option, and the `LinterOptions` constants
  for the `--context-lines` limits. `Context` implements no interface of the library: it
  exposes `Globs`, `ConfigFile`, `Format`, `ContextLines`, `Strict`, and `AllowEmpty` as the run
  inputs that `Program` reads to create the `LinterOptions`, and `WriteLine`, `WriteError`,
  `WriteNoFilesMatchedError`, `MarkFailure`, and `MarkNoFilesMatched` as the output and failure
  channels that `Program` writes to. The library never sees the `Context`.
- **FileScope** (OTS) — `FileAccessCommandLine` parses the two file-access options and holds their state; see
  *FileScope*.
- **.NET BCL** — `Console`, `StreamWriter`, and `Path`.

#### Callers

- **Program** — creates `Context` via `Context.Create`, reads the run inputs, and calls
  `WriteLine`, `WriteError`, `WriteNoFilesMatchedError`, `MarkFailure`, and `MarkNoFilesMatched`.
- **Validation** — receives `Context` from `Program` and calls `WriteLine` and `WriteError`.
