---
extends: rules/punctuation
examples:
  - name: draft
    kind: command
    language: shell
    description: A sentence with a semicolon and a contraction. Exits 1.
    content: '{{tool}} draft.md'
    exit: 1
    expect: "Contraction 'can't' is not permitted"
  - name: fixed
    kind: command
    language: shell
    description: The same text, rewritten. Exits 0.
    content: '{{tool}} fixed.md'
    expect: '0 error(s)'
---

## Command line

Fix them all before you run the tool again. The first line of the draft
breaks both rules, and the rewrite passes (examples: [[#draft]], [[#fixed]]).
