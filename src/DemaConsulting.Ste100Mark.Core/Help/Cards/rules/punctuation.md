---
title: Semicolons and contractions
summary: Fix STE100-8.1 (semicolons) and STE100-4.2 (contractions).
aliases:
  - semicolons
  - contractions
  - ste100-8-1
  - ste100-4-2
tags:
  - reference
see-also:
  - configuration
---
STE100-8.1 reports a semicolon. It reports only the first semicolon of each
paragraph, list item, or table cell, so fix them all before you run the
check again. Make two sentences instead.

STE100-4.2 reports each contraction, such as `can't` or `don't`, and the fix
is to write the words in full. A possessive `'s` is not reported, except
after words such as `it`, `that`, and `there`, where `'s` means "is" or
"has".

```text
Before: Do not utilize the old valve; it can't hold the pressure.
After:  Do not use the old valve. It cannot hold the pressure.
```

The first line of the draft breaks both rules, and the rewrite passes. Text
in inline code is never reported.
To turn the rules off, set `allow-semicolons: true` or
`allow-contractions: true` (more in [[configuration]]).
