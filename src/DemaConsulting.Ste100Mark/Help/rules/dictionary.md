---
extends: rules/dictionary
examples:
  - name: word
    kind: command
    language: shell
    description: A word that the dictionary does not approve. Exits 1.
    content: '{{tool}} vocabulary.md'
    exit: 1
    expect: "Avoid 'utilize'; use 'use' instead."
---

## Command line

Run the tool on a file that has such a word to see the message (example:
[[#word]]).
