---
extends: suppressions
examples:
  - name: rule-off
    kind: command
    language: shell
    description: The -ing warning is turned off.
    content: '{{tool}} --config suppress.yaml advisory.md'
    expect: '0 warning(s)'
  - name: words
    kind: command
    language: shell
    description: The allowed word and phrase are not reported.
    content: '{{tool}} --config suppress.yaml vocabulary.md'
    expect: '0 error(s)'
  - name: snippets
    kind: command
    language: shell
    description: Print ready-made suppression entries for each word finding.
    content: '{{tool}} vocabulary.md --format json-detailed'
    exit: 1
    expect: '"kind": "allow-in-phrase"'
---

## Command line

Globs on the command line replace `include`, and `exclude` is then not
applied. The allowed word and phrase are not reported (example: [[#words]]),
and a rule that is off gives no finding (example: [[#rule-off]]).

With --format json-detailed, the tool prints ready-made `allow` and
`allow-in-phrase` entries for each word finding, with the warning
`Use only for a true false positive` (example: [[#snippets]]):

```shell
{{tool}} vocabulary.md --format json-detailed
```
