---
title: Sentence and paragraph length
summary: Fix STE100-4.1 (too many words in a sentence) and STE100-ADV-PARA (too many sentences).
aliases:
  - sentence-length
  - word-limit
  - ste100-4-1
  - paragraphs
  - ste100-adv-para
tags:
  - reference
see-also:
  - configuration
---
STE100-4.1 reports a sentence with more words than the limit of its mode:
{{maxWordsDescriptive}} in `descriptive` mode (the default) and
{{maxWordsProcedure}} in `procedure` mode. The message gives the count, the
limit, the mode, and the start of the sentence. Each list item and each table cell counts as
its own sentence, and inline code counts as one word.

To fix it, split the sentence where a condition or a second action starts,
and put the condition first:

```text
Before: When the operator opens the inlet valve and the pressure in the
        main supply line rises above the limit, the relief valve opens
        to release the pressure.
After:  When the pressure in the supply line rises above the limit, the
        relief valve opens.
```

Instructions use the shorter limit only in `procedure` mode, which a
profile sets for some files; in the default mode, a 22-word instruction
passes (more in [[configuration]]).

## Paragraph length

STE100-ADV-PARA is an advisory warning for a paragraph with more than
`max-sentences-paragraph` sentences ({{maxSentencesParagraph}} by default),
as in a paragraph of seven sentences. Split the paragraph, or make
the steps a list. It applies to paragraphs only, and 0 turns it off.
