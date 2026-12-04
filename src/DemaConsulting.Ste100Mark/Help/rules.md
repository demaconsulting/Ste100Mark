---
title: Rule codes
summary: What each rule code means, its severity, and how to turn it off.
aliases:
  - rule-codes
  - codes
  - checks
  - findings
  - list-rules
tags:
  - reference
order: 3
see-also:
  - configuration
  - suppressions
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
Each finding names a rule code. Official rules are ASD-STE100 rules and are
errors. STE100-DICT is a mechanical word check of this tool, not a numbered
ASD-STE100 rule, and is an error. Advisory rules are heuristics of this
tool, not ASD-STE100 rules, and are warnings by default. Errors fail the
run (exit 1); warnings fail it only with --strict.

## Codes

Each code with its kind (the `classification` that --list-rules reports,
example: [[#list]]), its severity, and how to change it in `rules`:

- STE100-4.1: Official, error. Raise `max-words-descriptive` or `max-words-procedure`; there is no off switch (more in
  [[rules/length]]).
- STE100-8.1: Official, error. Set `allow-semicolons: true` (more in [[rules/punctuation]]).
- STE100-4.2: Official, error. Set `allow-contractions: true` (more in [[rules/punctuation]]).
- STE100-DICT: Mechanical, error. Set `enabled: false` in `dictionary` (more in [[rules/dictionary]]).
- STE100-ADV-PARA: Advisory, always a warning. Set `max-sentences-paragraph: 0` (more in [[rules/length]]).
- STE100-ADV-PASSIVE: Advisory, warn. Set `passive-voice` to off, warn, or error (more in [[rules/verbs]]).
- STE100-ADV-COMPLEXVERB: Advisory, warn. Set `complex-verb` to off, warn, or error (more in [[rules/verbs]]).
- STE100-ADV-INGFORM: Advisory, warn. Set `ing-form` to off, warn, or error (more in [[rules/verbs]]).

Look up a code in lower case, as in `{{tool}} help rules ste100-adv-passive`.
A draft that breaks most of the rules shows them at once (example:
[[#draft]]).

## What is checked

Headings, paragraphs, list items, and each table cell. Fenced code, YAML
front matter, and link URLs are skipped. Inline code counts as one word,
and no rule checks the text inside it.
