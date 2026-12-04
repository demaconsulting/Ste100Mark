---
title: Getting started
summary: Install the tool, check a first file, and read and fix its findings.
aliases:
  - start
  - quickstart
  - examples
  - install
tags:
  - tutorial
order: 1
see-also:
  - command-line
  - rules
  - ci
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.Ste100Mark
  - name: ci-steps
    kind: snippet
    language: yaml
    save-as: ci-steps.yaml
    description: GitHub Actions steps that set up .NET and run the tool.
    content: |
      - name: Check out the repository
        uses: actions/checkout@v4
      - name: Set up .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.x
      - name: Restore the local .NET tools
        run: dotnet tool restore
      - name: Run {{tool}}
        run: dotnet {{tool}}
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: lint
    kind: command
    language: shell
    description: Check a draft with findings. Exits 1 on errors.
    content: '{{tool}} draft.md'
    exit: 1
    expect: 'STE100-DICT'
  - name: clean
    kind: command
    language: shell
    description: Check the rewritten text. Exits 0.
    content: '{{tool}} fixed.md'
    expect: 'Checked 1 file(s): 0 error(s), 0 warning(s).'
  - name: validate
    kind: command
    language: shell
    description: Run the built-in self-tests. Exits 0 when all pass.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the rule codes.
    content: '{{tool}} help rules'
    expect: 'STE100-4.1'
---
{{tool}} checks the prose of Markdown files against ASD-STE100 Simplified
Technical English rules and prints each finding with a rule code. It reads
only the Markdown, configuration, dictionary, and glossary files that you
name or that its configuration names. It writes only the files of --log and
--results (creating their folders), apart from a temporary folder that
--validate uses.

1. Install it in your repository as a local tool (needs the .NET 10 SDK or
   later). A local tool runs as `dotnet {{tool}}`, as in every command of
   these steps:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.Ste100Mark
   ```

2. Check a file. Give the files to check as paths or globs, and quote a glob
   so that the shell does not expand it. With no arguments, the tool checks
   `**/*.md` below the current folder, or the files that .ste100mark.yaml
   names (example: [[#lint]]):

   ```shell
   dotnet {{tool}} draft.md
   ```

3. Read the findings. Each finding prints as
   `file:line: [ERROR] CODE — message (Suggestion: ...)`, or with `[WARN]`
   for an advisory finding. A summary line counts the files, errors, and
   warnings. The exit code is 0 when no errors were found (warnings alone
   pass), 1 for errors, and 2 when the file selection matched no files.

4. Fix them. Rewrite the text as the suggestion says, then check it again
   (example: [[#clean]]). Every rule code, and how to rewrite the text, is
   in the rules topic (more in [[rules]]). Tune the rules in a configuration
   file (more in [[configuration]]), and accept a false positive only in the
   narrowest scope (more in [[suppressions]]).

Most other topics write commands as `{{tool}} ...`, the global form, and so
does this paragraph; with a local tool, start them with `dotnet {{tool}}`.
The CI topic uses the
local form, because the pipeline restores the tool from the manifest (more
in [[ci]]). Print any topic with `{{tool}} help TOPIC`, find one with
`{{tool}} help --search WORDS`, and add --json to get any help answer as
JSON. --version prints the version, and
--validate runs the self-tests (more in [[self-validation]]).

## Install details

Skip `dotnet new tool-manifest` when .config/dotnet-tools.json already
exists, and commit that file. In GitHub Actions, set up .NET 10 with
actions/setup-dotnet, run `dotnet tool restore`, and then run
`dotnet {{tool}}` from the repository root, where it reads .ste100mark.yaml
(steps: [[#ci-steps]]; more in [[ci]]).

For one machine, install it globally and run it as {{tool}}, without the
`dotnet` prefix:

```shell
dotnet tool install -g DemaConsulting.Ste100Mark
```

This help describes {{tool}} {{version}}.
