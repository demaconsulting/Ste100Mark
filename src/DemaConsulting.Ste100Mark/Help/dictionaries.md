---
extends: dictionaries
examples:
  - name: check
    kind: command
    language: shell
    description: Check a file with the project word lists. Exits 1.
    content: '{{tool}} --config vocabulary.yaml vocabulary.md'
    exit: 1
    expect: "Avoid 'Product A'; use 'Product B' instead."
  - name: embedded
    kind: command
    language: shell
    description: The same file with the embedded dictionary only. Exits 1.
    content: '{{tool}} vocabulary.md'
    exit: 1
    expect: "Avoid 'utilize'"
---

## Command line

Name the configuration of the sample with --config (full file: [[#config]]):

```shell
{{tool}} --config vocabulary.yaml vocabulary.md
```

An old term is reported as `Avoid 'old'; use 'new' instead.` (example:
[[#check]]). Without the configuration, only the embedded dictionary
applies (example: [[#embedded]]). The glob syntax of the glossary paths is the
syntax of the file globs (more in [[command-line]]).
