---
extends: output
see-also:
  - command-line
  - ci
examples:
  - name: json
    kind: command
    language: shell
    description: Print the findings as one JSON document. Exits 1.
    content: '{{tool}} draft.md --format json'
    exit: 1
    expect: '"ruleCode": "STE100-8.1"'
  - name: detailed
    kind: command
    language: shell
    description: Add the evidence of each word finding. Exits 1.
    content: '{{tool}} vocabulary.md --format json-detailed --context-lines 0'
    exit: 1
    expect: '"schema": "ste100mark-detailed/1"'
  - name: log
    kind: command
    language: shell
    description: Keep the text report in a log file only. Exits 1.
    content: '{{tool}} draft.md --silent --log lint.log'
    exit: 1
---

## Command line

{{tool}} prints its findings as text by default, or as one JSON document
with --format json or json-detailed. --list-rules prints the rule catalog,
and --log keeps a copy of the output.

```shell
{{tool}} draft.md --format json
```

The text report starts with a banner. A failed run also writes a line such as
`Ste100Mark found linting issues (4 error(s)).` to the error output.

--format json prints one JSON document, with no banner and no failure line
(example: [[#json]]). --format json-detailed prints the detailed document
(example: [[#detailed]]). --context-lines sets the lines of context, 0 to 10
(default 2), and is valid only with this format.

--list-rules prints the rule catalog. --log FILE also writes the console
output to a file, and with --silent only to the file (example: [[#log]]).
