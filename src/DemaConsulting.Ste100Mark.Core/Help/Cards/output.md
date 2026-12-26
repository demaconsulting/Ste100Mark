---
title: Output formats
summary: The text and JSON reports, the detailed JSON evidence, and the rule catalog.
aliases:
  - formats
  - format
  - json
  - json-detailed
  - reports
tags:
  - reference
order: 7
---
Ste100Mark reports its findings as text by default, or as one JSON document,
in a plain or a detailed form. One class, `DiagnosticReporter`, writes every
report, so a program that uses the library prints exactly what the
`ste100mark` tool prints.

## Text

The default. One line per finding, and a summary line such as
`Checked 1 file(s): 4 error(s), 3 warning(s).` When no file matches, a
message says so.

## JSON

The plain JSON format is one document. Its root has `filesChecked`,
`noFilesMatched`, `errorCount`, `warningCount`, `files` (each with `path` and
`status`), and `diagnostics`. Each diagnostic has `file`, `line`, `column`,
`ruleCode`, `severity`, `message`, `suggestion`, and `citations`.

## Detailed JSON

The detailed JSON format is the JSON document with `schema`
(`{{detailedSchema}}`) and `contextLines` at the root. Each word finding also
has a `detail` with the span, the sentence, the context lines, the matched
term, the tagger result, a confidence class (`certain`, `probable`, or
`doubtful`) with a reason, the suggestions, and the `suppression` entries
(more in [[suppressions]]). The context lines are 0 to
{{contextLinesMax}} (default {{contextLinesDefault}}), and apply only to
this format.

## Rule catalog

The rule catalog is data: a JSON array with the `code`, `title`,
`classification`, `suggestionKind`, and `modes` of each rule (more in
[[rules]]).
