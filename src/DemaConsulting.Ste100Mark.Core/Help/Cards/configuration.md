---
title: Configuration file
summary: 'The .ste100mark.yaml file: files to check, modes, profiles, and rules.'
aliases:
  - config
  - ste100mark-yaml
  - settings
  - profiles
  - modes
tags:
  - reference
order: 4
see-also:
  - rules
  - dictionaries
  - suppressions
examples:
  - name: sample
    kind: source
    language: yaml
    save-as: ste100mark.yaml
    description: A complete configuration file with two profiles.
    content: |
      include:
        - "**/*.md"
      exclude:
        - "**/generated/**"
      default-mode: descriptive
      profiles:
        - glob: "procedure*.md"
          mode: procedure
          dictionary:
            allow-in-phrase:
              - check valve
        - glob: "paragraph.md"
          rules:
            max-sentences-paragraph: 0
      rules:
        max-words-procedure: 20
        max-words-descriptive: 25
        allow-semicolons: false
        allow-contractions: false
        max-sentences-paragraph: 6
        passive-voice: warn
        complex-verb: warn
        ing-form: warn
      dictionary:
        enabled: true
        use-embedded: true
        match-word-forms: true
        allow:
          - ste100mark
        ignore: []
        allow-in-phrase:
          - trail mix
        disallow:
          leverage:
            - pos: verb
              alternatives: [use]
              note: Prefer the plain verb.
        glossary-file: []
        deprecated-file: []
        glossary-mode: hard
        glossary:
          Zorbix: The brand name of the pump.
---
A configuration is the `{{configFile}}` file, or the same settings built in
code (more in [[library]]). Without one, the defaults check `**/*.md`. In the
complete sample file (full file: [[#sample]]), the `rules` and `dictionary`
values are the defaults, apart from the lists and the glossary.

## Keys

- include: Globs of the files to check; default `**/*.md`.
- exclude: Globs of files to leave out.
- default-mode: descriptive ({{maxWordsDescriptive}} words, the default) or procedure ({{maxWordsProcedure}} words).
- profiles: Settings for the files that a glob matches.
- rules: Limits, switches, and severities (more in [[rules]]).
- dictionary: Word lists and files (more in [[dictionaries]]).

## Paths

The globs of `profiles` are relative to the base directory of the run: the
current folder unless the caller names another. The globs of `include` and
`exclude` are relative to the folder of the configuration file when the
caller sets `LinterOptions.ConfigDirectory` and the scope has another base
folder, and to the base directory otherwise. The file paths in `dictionary`
are relative to the folder of the configuration file.

A host can confine these files to some folders with a scope in
`LinterOptions.Scope` (more in [[library]]). The files that `include` and
`dictionary` name must then stay inside the folders, and a `${VAR}` reference
in a glossary path is refused.

## Globs

The globs of `include`, `exclude`, and `profiles`, and the paths of a
glossary, use one syntax: `*`, `**`, `?`, `[abc]`, and `[!abc]`, with names
compared without regard to case and dot files matched. A glob selects files,
so write `docs/**` and not `docs/`. A folder link is not entered unless the
glob names it. The tool reads `include` in order and then each `exclude`
entry as an exclusion, so `exclude` always wins. Write an `exclude` entry
without a `!`: an entry that starts with `!` is an error. An `include` entry
that starts with `!` excludes, in order. A glob in a profile must be
relative, and the tool checks it when it loads the file: an empty, malformed,
or absolute glob is an error.

## Profiles

A profile has a `glob` and any of `mode`, `rules`, and `dictionary`. The
first matching profile that sets a `mode` decides the mode. The `rules` of
every matching profile apply in order. The `dictionary` of a profile takes
only `allow`, `ignore`, and `allow-in-phrase`.

## Mistakes

An unknown key is silently ignored, so check the spelling of every key. A
wrong value, such as `passive-voice: sometimes`, fails with
`Failed to parse lint configuration file`. A configuration file that does
not exist is an error.
