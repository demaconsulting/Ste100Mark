---
extends: rules/length
examples:
  - name: long-sentence
    kind: command
    language: shell
    description: A 27-word sentence breaks the 25-word limit. Exits 1.
    content: '{{tool}} draft.md'
    exit: 1
    expect: 'exceeding the 25-word limit for descriptive mode'
  - name: long-paragraph
    kind: command
    language: shell
    description: A paragraph of seven sentences gives a warning. Exits 0.
    content: '{{tool}} paragraph.md'
    expect: 'STE100-ADV-PARA'
  - name: descriptive
    kind: command
    language: shell
    description: A 22-word instruction passes in descriptive mode.
    content: '{{tool}} procedure.md'
    expect: '0 error(s)'
---

## Command line

A sentence that is too long gives an error, and the run exits 1 (example:
[[#long-sentence]]). A paragraph of seven sentences gives a warning only
(example: [[#long-paragraph]]). In the default mode, a 22-word instruction
passes (example: [[#descriptive]]).
