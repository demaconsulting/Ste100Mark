---
title: Troubleshooting
summary: Exit codes, common error messages, and how to fix them.
aliases:
  - errors
  - exit-codes
  - problems
  - faq
tags:
  - troubleshooting
order: 10
see-also:
  - command-line
  - configuration
  - suppressions
examples:
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown option. Exits 1.
    content: '{{tool}} --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: version-bad-argument
    kind: command
    language: shell
    description: --version does not hide a bad argument. Exits 1.
    content: '{{tool}} --version --bogus'
    exit: 1
    expect: "Error: Unsupported argument '--bogus'"
  - name: no-files
    kind: command
    language: shell
    description: No file matches the glob. Exits 2.
    content: '{{tool}} "docs/**/*.md"'
    exit: 2
    expect: 'found no files to check'
  - name: context-lines
    kind: command
    language: shell
    description: --context-lines needs the detailed format. Exits 1.
    content: '{{tool}} fixed.md --context-lines 3'
    exit: 1
    expect: '--context-lines is only valid with --format json-detailed'
  - name: missing-config
    kind: command
    language: shell
    description: The configuration file does not exist. Exits 1.
    content: '{{tool}} --config nope.yaml fixed.md'
    exit: 1
    expect: 'not found'
  - name: unknown-topic
    kind: command
    language: shell
    description: A help topic that does not exist. Exits 2.
    content: '{{tool}} help no-such-topic'
    exit: 2
    expect: 'no-such-topic'
  - name: missing-root
    kind: command
    language: shell
    description: A root that does not exist. Exits 1.
    content: '{{tool}} --allow-root no-such-root fixed.md'
    exit: 1
    expect: 'does not exist'
---
Find the exit code or the message you see, then apply the fix.

- Exit code 0: Success: no errors, or warnings only without --strict.
- Exit code 1: Errors in the text, or an argument or configuration error.
- Exit code 2: No file matched, or an unknown help topic (example: [[#unknown-topic]]).

## Messages

Argument and configuration errors exit 1.

- `Error: ...`: An argument error, such as an unknown option. It is printed even with --silent, and never logged
  (example: [[#unknown-option]]). --version prints only when every argument is valid (example:
  [[#version-bad-argument]]).
- `--context-lines is only valid with --format json-detailed`: Add `--format json-detailed`, or drop --context-lines
  (example: [[#context-lines]]).
- `found no files to check`: No file matched (example: [[#no-files]]). Quote the globs, run from the folder that the
  globs start at, or add --allow-empty when an empty selection is expected. Check that a glob does not end in `/`,
  which selects nothing, and that it does not rely on a folder link, which the tool enters only when the glob names
  it.
- `Invalid file pattern: ...`: A glob is malformed, for example `**` inside a name or an unclosed `[`. The message names
  the glob. Exit code 1.
- `The exclude pattern '!...' starts with '!'`: Write the `exclude` entry without the `!`.
- `Invalid profile in lint configuration file`: A profile `glob` is empty, malformed, or absolute.
- `Cannot select files: ...`: A folder or share that the glob needs cannot be read.
- `Lint configuration file ... not found`: The file that --config names does not exist (example: [[#missing-config]]).
- `Failed to parse lint configuration file`: A wrong value in the configuration.
- `Dictionary file ... was not found`: The message names the full path; paths in `dictionary` are relative to the
  configuration file.
- `matched no files`, a missing `definition`, or a `Conflict`: A glossary or deprecated file has a problem.
- `... is outside the allowed roots`: With --file-access within or block, the configuration names a file that is
  outside the roots. The message names the path. Move the file inside, add its folder with --allow-root, or run with
  --file-access follow. The same message covers a link and a hard link in those modes (more in
  [[command-line]]).
- `Option value '...' is not valid`: A wrong value of --file-access or --allow-root. The message names the fix, such as
  `write within instead of roots`. A root that does not exist is also reported this way (example: [[#missing-root]]).

## Other symptoms

A setting that has no effect may be misspelled: an unknown key is silently
ignored. --silent hides the findings and the configuration errors; only the
exit code remains. --format json prints no failure line; read `errorCount`.

A file named help must be written ./help, because `help` as the first
argument asks for help. HTML comments are checked as prose. To accept a
false positive, choose the narrowest scope (more in [[suppressions]]).
