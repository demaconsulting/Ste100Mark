---
extends: rules/verbs
examples:
  - name: warning
    kind: command
    language: shell
    description: An -ing verb form gives a warning. Exits 0.
    content: '{{tool}} advisory.md'
    expect: 'STE100-ADV-INGFORM'
  - name: strict
    kind: command
    language: shell
    description: With --strict, the warning fails the run. Exits 1.
    content: '{{tool}} advisory.md --strict'
    exit: 1
    expect: 'promoted to errors by --strict'
---

## Command line

These rules give warnings by default (example: [[#warning]]), so they fail
the run only with --strict (example: [[#strict]]) or when the configuration
makes them errors.
