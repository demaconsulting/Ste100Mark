---
extends: rules
examples:
  - name: list
    kind: command
    language: shell
    description: Print the rule catalog as JSON.
    content: '{{tool}} --list-rules'
    expect: '"code": "STE100-ADV-INGFORM"'
  - name: draft
    kind: command
    language: shell
    description: Check a draft that breaks most rules. Exits 1.
    content: '{{tool}} draft.md'
    exit: 1
    expect: '[WARN] STE100-ADV-PASSIVE'
---

## Command line

Errors fail the run (exit 1); warnings fail it only with --strict. --list-rules
prints the rule catalog, with the `classification` of each rule (example:
[[#list]]).

Look up a code in lower case, as in `{{tool}} help rules ste100-adv-passive`.
A draft that breaks most of the rules shows them at once (example:
[[#draft]]).
