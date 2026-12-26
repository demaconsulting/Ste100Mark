---
title: Suppressing findings
summary: Accept a false positive in the narrowest scope; there are no inline comments.
aliases:
  - suppress
  - ignore
  - allow
  - false-positives
  - disable
  - exceptions
tags:
  - reference
order: 6
see-also:
  - configuration
  - dictionaries
  - rules
examples:
  - name: config
    kind: source
    language: yaml
    save-as: suppress.yaml
    description: A configuration that accepts some findings.
    content: |
      rules:
        ing-form: off
      dictionary:
        allow:
          - utilize
        allow-in-phrase:
          - trail mix
      profiles:
        - glob: "docs/requirements/**/*.md"
          dictionary:
            allow:
              - shall
---
There are no inline suppression comments: an HTML comment is checked as
prose like any other text. Accept a finding in the configuration instead
(full file: [[#config]]), and choose the narrowest scope that works:

1. Rewrite the text. This is the best fix.
2. Add an approved project term to a glossary (more in [[dictionaries]]).
3. Allow a phrase with `allow-in-phrase`, such as `trail mix`. The word
   `mix` stays reported everywhere else.
4. Allow a word for some files with the `dictionary` of a profile.
5. Allow a word for all files with `allow` or `ignore`. An allowed word also
   gets no STE100-ADV-INGFORM warning.
6. Change a rule switch or severity, such as `ing-form: off`, for all files
   or in a profile (more in [[rules]]).
7. Leave files out with `exclude`.

With detailed findings (the `json-detailed` report format), Ste100Mark gives
ready-made `allow` and `allow-in-phrase` entries for each word finding, with
the warning `Use only for a true false positive` (more in [[output]]).
