---
title: Command-line options
summary: Every option of the tool, and the order in which a run handles them.
aliases:
  - options
  - flags
  - usage
  - arguments
tags:
  - reference
order: 2
see-also:
  - configuration
  - output
  - troubleshooting
examples:
  - name: usage
    kind: command
    language: shell
    description: Print the short usage text. It ends with a pointer to this help.
    content: '{{tool}} --help'
    expect: "Run '{{tool}} help' for topics and examples."
  - name: glob
    kind: command
    language: shell
    description: Check the files that a quoted glob matches.
    content: '{{tool}} "fixed*.md"'
    expect: 'Checked 1 file(s)'
  - name: exclude-glob
    kind: command
    language: shell
    description: A character class selects two files, and a glob that starts with ! removes one.
    content: '{{tool}} "[fa]*.md" "!advisory.md"'
    expect: 'Checked 1 file(s)'
  - name: silent-log
    kind: command
    language: shell
    description: Hide the console output and keep it in a log file.
    content: '{{tool}} --silent --log output.log --version'
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown argument is an error, printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: file-access-within
    kind: command
    language: shell
    description: Confine the files that the configuration names to the folder of the run.
    content: '{{tool}} --file-access within "fixed*.md"'
    expect: 'Checked 1 file(s)'
  - name: file-access-legacy
    kind: command
    language: shell
    description: An old value of --file-access is an error that names the value to write. Exits 1.
    content: '{{tool}} --file-access roots fixed.md'
    exit: 1
    expect: 'write within instead of roots.'
---
{{tool}} takes globs of the Markdown files to check and options, in any
order. Every operation is an option; the only command is `{{tool}} help`.
Common runs:

```shell
{{tool}} "docs/**/*.md"
{{tool}} "docs/**/*.md" --strict --format json
{{tool}} --config ste100mark.yaml README.md
```

## Files

Arguments that do not start with `-` are globs of the Markdown files to
check (example: [[#glob]]). A plain path is a glob without wildcards, and
either may be relative or absolute. Quote a glob so that the shell does not
expand it. Globs replace the `include` and `exclude` settings of the
configuration.

## Glob syntax

A glob selects files, never folders. `*` matches within one folder level,
`**` matches any number of levels, `?` matches one character, and `[abc]`,
`[a-z]`, and `[!abc]` match one character of a set. Write `[[]` for a literal
`[`. Names match without regard to case, and dot files match like any other
file. Write `/` as the separator. A trailing `/` selects nothing, so write
`docs/**/*.md` and not `docs/`. A folder link below the start folder is not
entered unless the glob names it. A malformed glob is an error that names it
and exits 1.

A glob that starts with `!` removes the files it matches. The globs form an
ordered list, and the last glob that matches a file decides, so a later glob
can bring a file back (example: [[#exclude-glob]]). Quote a glob that starts
with `!` in a shell with history expansion. More in [[configuration]].

## Options

- -v, --version: Print only the version.
- -?, -h, --help: Print the short usage text (example: [[#usage]]).
- --silent: Hide console output. Errors still set the exit code.
- --log FILE: Also write the output to a file. A missing folder is created.
- --config FILE: The configuration file (more in [[configuration]]).
- --file-access MODE: follow (default), within, or block; how the files that
  the configuration names are opened (more under File access below).
- --allow-root FOLDER: A folder or file that those files may be in; repeat it
  for more. It implies within.
- --format NAME: text (default), json, or json-detailed (more in [[output]]).
- --context-lines N: Context lines for json-detailed, 0 to 10; default 2.
- --strict: Warnings also fail the run (exit 1).
- --allow-empty: An empty file selection passes (exit 0).
- --list-rules: Print the rule catalog as JSON (more in [[rules]]).
- --validate: Run the self-tests (more in [[self-validation]]).
- --results FILE: Self-test results as .trx or .xml. --result also works.
- --depth N: First heading level of the self-test report, 1 to 6.

## File access

A configuration names files: the dictionary, the glossary, the
deprecated-terms files, and the `include` and `exclude` globs. With the
default `follow`, any path works, as in earlier versions. With `within`, a
path must be inside the allowed roots, and with `block` it must also not go
through a link (example: [[#file-access-within]]). A path outside the roots,
a hard-linked file, and a `${VAR}` reference in a glossary path are errors
that name the path, and the run exits 1; it never checks fewer files without
saying so. Without `--allow-root`, the roots are the current folder and the
folder of the `--config` file. `--allow-root` replaces them, implies `within`,
and cannot go with `--file-access follow`. The contained modes refuse
roots on a network share and hard links; use `follow` for those.

The paths that you type stay trusted: the globs, `--config` (and the default
file of the current folder), `--log`, and `--results`. An old value
(`any`, `roots`, `no-symlinks`) is an error that names the new one (example:
[[#file-access-legacy]]).

## Order

--version, when all arguments are valid, prints only the version and skips
everything else. Else --list-rules prints the rule catalog. Else the tool
prints a banner, which a check with --format json or json-detailed leaves
out, then handles the first of --help, --validate, or the check of the
files. `{{tool}} --silent --log output.log --version` writes the version to
the log file only (example: [[#silent-log]]).

## Errors

An unknown argument, an option without its value, or a number out of range
prints `Error: ...` and exits 1 (example: [[#unknown-option]]). These errors
are found before --silent and --log take effect, so they are always printed
and never logged. Errors found later, such as the errors of a check or a
results file that cannot be written, follow --silent and --log: --silent
hides them, --log records them, and they still exit 1.

`help` is a command, not an option, and must be the first argument.
--silent and --log do not apply to it, and an unknown topic exits 2.
