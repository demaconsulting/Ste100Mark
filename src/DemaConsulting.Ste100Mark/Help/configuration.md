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
  - name: procedure
    kind: command
    language: shell
    description: A profile puts a file in procedure mode. Exits 1.
    content: '{{tool}} --config ste100mark.yaml procedure.md'
    exit: 1
    expect: '20-word limit for procedure mode'
  - name: profile-rules
    kind: command
    language: shell
    description: A profile turns off the paragraph warning for one file.
    content: '{{tool}} --config ste100mark.yaml paragraph.md'
    expect: '0 warning(s)'
  - name: missing
    kind: command
    language: shell
    description: A missing configuration file is an error. Exits 1.
    content: '{{tool}} --config missing.yaml fixed.md'
    exit: 1
    expect: "Lint configuration file 'missing.yaml' not found."
---
The tool reads .ste100mark.yaml from the current folder only, or the file
that --config names. Without one, it checks `**/*.md` with the defaults. In
the complete sample file (full file: [[#sample]]), the `rules` and
`dictionary` values are the defaults, apart from the lists and the glossary.

```shell
{{tool}} --config ste100mark.yaml procedure.md
```

## Keys

- include: Globs of the files to check; default `**/*.md`.
- exclude: Globs of files to leave out.
- default-mode: descriptive (25 words, the default) or procedure (20 words).
- profiles: Settings for the files that a glob matches.
- rules: Limits, switches, and severities (more in [[rules]]).
- dictionary: Word lists and files (more in [[dictionaries]]).

## Paths

The globs of `include`, `exclude`, and `profiles` are relative to the
current folder, so run the tool from the repository root. The file paths in
`dictionary` are relative to the folder of the configuration file. Globs on
the command line replace `include`, and `exclude` is then not applied.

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
or absolute glob is an error. More in [[command-line]].

## Profiles

A profile has a `glob` and any of `mode`, `rules`, and `dictionary`. The
first matching profile that sets a `mode` decides the mode (example:
[[#procedure]]). The `rules` of every matching profile apply in order
(example: [[#profile-rules]]). The `dictionary` of a profile takes only
`allow`, `ignore`, and `allow-in-phrase`.

## Mistakes

An unknown key is silently ignored, so check the spelling of every key. A
wrong value, such as `passive-voice: sometimes`, fails with
`Failed to parse lint configuration file`. A missing file named by --config
is an error (example: [[#missing]]).
