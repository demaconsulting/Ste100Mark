# Introduction

The workflow below shows how Ste100Mark is used: prepare your Markdown files and an optional
`.ste100mark.yaml`, run the `ste100mark` command locally or in a CI pipeline, and use the reported
findings and exit code as a writing-quality gate and in pull request reviews.

![Ste100Mark workflow: prepare Markdown files, an optional .ste100mark.yaml with profiles, and a dictionary file, run
ste100mark with globs and the config, format, and strict options, get text or JSON diagnostics with rule codes, a run
summary, and an exit code, then use them as a CI writing-quality gate, in pull request reviews, for tool integration,
and for clearer documentation](workflow.svg)

## Purpose

Ste100Mark is a .NET command-line tool for linting Markdown prose against ASD-STE100-style
rules. It also includes a built-in self-validation mode so teams can generate tool
qualification evidence for regulated environments.

## Scope

This user guide covers:

- Installation instructions
- Markdown linting usage and output formats
- `.ste100mark.yaml` configuration and dictionary setup
- The built-in `ste100mark help` command
- Self-validation usage
- Command-line options and practical examples
- Using the linter from your own .NET program as the `DemaConsulting.Ste100Mark.Core` library (the Library chapter)

# Continuous Compliance

This project follows the
[Continuous Compliance](https://github.com/demaconsulting/ContinuousCompliance) methodology, with
compliance evidence generated through the repository's documented CI requirements pipeline.

## Key Practices

- **Requirements Traceability**: Requirements link to passing tests as defined by the
  requirements set, while tests may also exist without requirement links
- **Linting Enforcement**: LintMark, TextLint, and YamlLint are enforced before any build proceeds
- **Automated Audit Documentation**: ReqStream generates the trace matrix and related compliance
  reports as part of the documented requirements pipeline
- **CodeQL and SonarCloud**: Security and quality analysis runs on every build

# Installation

Install the tool globally using the .NET CLI:

```bash
dotnet tool install -g DemaConsulting.Ste100Mark
```

To call the linter from your own .NET program instead, install the `DemaConsulting.Ste100Mark.Core` library. See the
*Library* chapter of this guide.

# ASD-STE100 Linting

The default tool path runs the Markdown linter:

```bash
ste100mark [globs...] [--config <file>] [--format text|json|json-detailed] [--strict]
           [--file-access follow|within|block] [--allow-root <folder or file>]
```

When no positional globs are supplied, Ste100Mark uses `include` and `exclude` patterns from
the resolved configuration file. If no configuration file is present, the tool falls back to
`**/*.md` in the current working directory. The `include` and `exclude` patterns are relative to the folder of the
configuration file, so with `--config ../shared/ste100mark.yaml` the pattern `docs/*.md` selects the files of
`../shared/docs`; for the default `.ste100mark.yaml` that folder is the current working directory. The paths in the
report, and the `glob` of a profile, are relative to the current working directory.

## Lint Markdown Files

Lint one or more Markdown files selected by positional globs:

```bash
ste100mark docs/**/*.md
ste100mark README.md docs/user_guide/**/*.md
```

Use the working-directory defaults:

```bash
ste100mark
```

Use JSON output for CI tooling:

```bash
ste100mark docs/**/*.md --format json
```

JSON mode writes one parseable JSON document to stdout. In that mode, the tool suppresses the
normal banner so no non-JSON text is mixed into the output.

## File Selection and Glob Syntax

The positional globs, the `include` and `exclude` lists of the configuration file, the `glob` of a
profile, and the glossary and deprecated-terms paths all use the same glob syntax. The tool never
selects folders, only files.

| Pattern | Meaning |
| --- | --- |
| `*` | Any run of characters within one folder level |
| `**` | Any number of folder levels, written as a whole segment (`docs/**/*.md`) |
| `?` | Exactly one character within a folder level |
| `[abc]`, `[a-z]` | One character from the set or range |
| `[!abc]` | One character that is not in the set |
| `[[]` | A literal `[` |

These rules also apply:

- Names compare without regard to case, so `**/*.md` selects both `a.md` and `B.MD`. The folder
  prefix before the first wildcard follows the case rule of the operating system: on Linux,
  `Docs/*.md` does not find the folder `docs`, and `**/Docs/*.md` does.
- Dot files and dot folders match like any other name, so `**/*.md` also selects `.hidden.md` and
  everything below `.git/` or `node_modules/`. Exclude those folders when you do not want them.
- Write `/` as the separator. On Windows, `\` is also a separator. On Linux and macOS, `\` is an
  ordinary name character.
- A pattern selects files and never folders. A trailing `/` selects nothing: write `docs/**/*.md`,
  not `docs/`.
- A folder link (a symbolic link or a junction) inside the tree is not entered, unless the pattern
  names the link, as in `current/*.md`.
- Braces are not expanded: `{a,b}` is literal text.
- An absolute pattern (`C:/docs/**/*.md`, `//server/share/docs/**/*.md`, `/home/me/docs/*.md`) is
  matched as written. The tool does not replace a link in the path with its target, so spell the
  folder the way the working directory is spelled.
- A drive-relative pattern (`C:docs/*.md`) and, on Windows, a root-relative pattern (`/docs/*.md`)
  are errors.
- A malformed pattern (for example `**x/*.md` or `docs/[`) is an error that names the pattern, and
  the exit code is `1`. A folder or share that exists but cannot be read is also an error. A root
  folder that does not exist selects no file.
- Files come in a fixed order, so the same selection gives the same report on every platform.

### Excluding With '!'

A pattern that starts with `!` excludes the files it matches. For positional globs, the list is
ordered and the last pattern that matches a file decides, so a later pattern can bring a file
back:

```bash
ste100mark 'docs/**/*.md' '!docs/drafts/**' 'docs/drafts/ready.md'
```

Quote a pattern that starts with `!` in a shell with history expansion, such as interactive
`bash`. A selection that has only excluding patterns selects nothing.

In the configuration file, the tool reads `include` (or `**/*.md` when there is none) in order and
then every `exclude` entry as an exclusion, so an `exclude` entry always wins over every `include`
entry. Write an `exclude` entry without the `!`, because every entry there already excludes. An
entry that starts with `!` is an error. An `include` entry may start with `!`; it keeps its place
in the list.

### Behavior Changes From Earlier Versions

Earlier versions used `Microsoft.Extensions.FileSystemGlobbing`. The tool now uses
`DemaConsulting.FileScope`. Names already compared without regard to case, and dot files already
matched, so nothing changed there. These changes can affect an existing configuration:

- `?` and `[...]` are now wildcards. They were literal characters, so a file named `file[1].md`
  no longer matches the pattern `file[1].md`; write `file[[]1].md`.
- A malformed pattern is now an error. It used to select nothing, or fail with an unhandled
  exception.
- `!` at the start of an `include` entry or a positional glob now excludes. It used to be a literal
  character that matched nothing.
- A trailing `/` no longer selects the files below a folder. Change `docs/` to `docs/**`. A profile
  `glob` that ends in `/` stops matching without an error, so check your profiles.
- A folder link inside the tree is no longer entered unless the pattern names it. Files below a
  link used to appear twice, once through the link and once through the real folder.
- `\` is a separator only on Windows. On Linux and macOS, write `/`.
- A pattern that starts with `/` is an error on Windows. It used to mean the root of the current
  drive.
- An absolute pattern is matched as written. It no longer matches the same folder under a different
  spelling, such as a symbolic link to the working directory.
- A path with a name that is not valid, or a name that is longer than 255 characters, is an error that
  names the path. It used to be read as it was written.
- A profile `glob` is checked when the configuration loads. An empty, malformed, or absolute glob
  is an error.
- A `glob` in a profile can start with `../`, and a double separator (`docs//x.md`) is accepted.
- A configuration `exclude` entry that starts with `!` is an error, and an `include` list that has
  only exclusions selects nothing.
- A file path that cannot be read stops the run with an error, so a run never checks fewer files
  without telling you.
- The files appear in ordinal order of their relative paths, which can change the order in the
  `files` array of the JSON report for some names on Windows.

The YAML of the configuration, dictionary, and glossary files is now read with SharpYaml. The files keep the meaning
that they had (see "YAML Reading Rules" above), and these things changed:

- The wording of the reason of a YAML syntax error comes from the new parser, and the message ends with
  `(line L, column C)`. The line and column are the same, counted from 1.
- A file that is nested deeper than 64 levels, or whose aliases expand to more than 100,000 nodes, is now an error with
  a position. It used to end the run with a crash.
- A control character is now an error, and a tab at the start of a line is now an error, as the YAML specification says.
- `*name:` is now an alias named `name:`. Write `*name :` with a space when an alias is a key.
- An alias inside the collection that it names is now an error when its value is read.

## Mechanical and Advisory Checks

Ste100Mark reports these official mechanical checks:

- `STE100-4.1` - sentence length, with procedure and descriptive limits
- `STE100-8.1` - semicolons in prose
- `STE100-4.2` - contractions in prose
- `STE100-DICT` - matched disallowed terms from the effective dictionary

It also reports these advisory heuristics:

- `STE100-ADV-PARA` - paragraph sentence-count cap
- `STE100-ADV-PASSIVE` - passive-voice heuristic
- `STE100-ADV-COMPLEXVERB` - perfect/modal-perfect tense heuristic
- `STE100-ADV-INGFORM` - `-ing` form heuristic

Advisory findings do not fail the process unless they are configured as `error` or `--strict`
is used.

## '-ing' Form Role Heuristic

`STE100-ADV-INGFORM` only flags an `-ing` word when it resolves as a genuine present-participle
verb use. A gerund or participial-adjective use of the same word is not flagged, including:

- the subject of a sentence or list item (for example, "Metering the flow is required.")
- the object of a preposition (for example, "before testing the gauge.")
- a gerund complement directly after a catenative verb such as "continue" or "begin" (for
  example, "continue monitoring the gauge.")
- a material noun (for example, "the housing")
- a participial adjective directly before a noun (for example, "the moving structure")
- any match inside a heading, a table column-header row, an admonition label, or a
  quoted/cited title

For example, "Checking the gauge is required." is not flagged (gerund subject), while "The
technician is checking the gauge." is still flagged (genuine present-participle verb).

## Passive-Voice Exemptions

`STE100-ADV-PASSIVE` does not flag an "is"/"are" plus past-participle match that reads as a
predicate adjective describing a current state rather than a genuine passive construction.
This exemption applies when either:

- the participle is one of a curated set of common stative/adjectival participles (for
  example "energized", "closed", "connected", "locked"), or
- the sentence is an imperative-mode instruction that begins with a common lead verb (for
  example "Keep", "Confirm", "Verify")

Either exemption is overridden - the match is still flagged as passive - when an explicit "by
\<agent\>" phrase immediately follows the participle, since naming the agent makes the
construction unambiguously passive again.

For example, "Keep the panel closed while it is energized." is not flagged, but "The panel is
closed by the technician." is still flagged, since an explicit agent follows the participle.

## Discovering Rule Codes

Run `ste100mark --list-rules` to display the full, machine-readable rule catalog as a JSON
array on stdout, without requiring any Markdown files to exist:

```bash
ste100mark --list-rules
```

Each entry has the shape:

```json
{
  "code": "STE100-4.1",
  "title": "Sentence word-count limit (Rules 4.1, 8.4-8.7).",
  "classification": "official",
  "suggestionKind": "advice",
  "modes": ["procedure", "descriptive"]
}
```

`classification` is one of `"official"` (an actual ASD-STE100 numbered rule), `"mechanical"`
(a tool-defined, dictionary-driven check that is not itself a numbered rule, for example
`STE100-DICT`; it is predictable but can miss or over-report a word where the part of speech
decides the result), or `"advisory"` (a heuristic that may under- or over-detect and is not itself
a numbered rule).

## Strict Mode

Use `--strict` when you want warn-severity findings to fail the run without changing the
reported diagnostic severity:

```bash
ste100mark docs/**/*.md --strict
```

This is useful when a project wants to treat advisory warnings as temporary release gates in
CI while still keeping the underlying rule configuration at `warn`.

## Configuration File

Ste100Mark reads `.ste100mark.yaml` from the current working directory by default. Use
`--config <file>` to select a different file:

```bash
ste100mark docs/**/*.md --config config/ste100mark.yaml
```

Configuration schema example:

```yaml
include:
  - docs/**/*.md
exclude:
  - docs/**/generated/**
default-mode: descriptive
profiles:
  - glob: docs/user_guide/procedures/**/*.md
    mode: procedure
  - glob: docs/requirements/**/*.md
    dictionary:
      allow: [shall]
    rules:
      passive-voice: off
rules:
  max-words-procedure: 20
  max-words-descriptive: 25
  allow-semicolons: false
  allow-contractions: false
  max-sentences-paragraph: 6
  passive-voice: warn
  complex-verb: warn
  ing-form: warn
dictionary:
  file: your-licensed-asd-ste-dictionary.yaml
  use-embedded: false
  disallow:
    utilize:
      - pos: verb
        alternatives: [use]
  allow:
    - ste100mark
  ignore:
    - api
  allow-in-phrase:
    - trail mix
```

Configuration fields:

- `include` - file-selection globs used when no positional globs are supplied, relative to the folder of the
  configuration file; see "File Selection
  and Glob Syntax" above
- `exclude` - exclusions applied after `include`, relative to the folder of the configuration file; an entry
  always wins over every `include` entry,
  and must not start with `!`
- `default-mode` - `descriptive` or `procedure`
- `profiles` - glob-scoped mode/rules/dictionary tuning; see "Profiles" below
- `rules` - global rule tuning for sentence limits, semicolons, contractions, paragraph
  cap, and passive voice
- `dictionary` - project dictionary file plus inline allow/disallow/ignore/allow-in-phrase
  lists, and a project glossary (`glossary`, `glossary-file`, `deprecated-file`,
  `glossary-mode`); see "Project Glossary" below

### YAML Reading Rules

The configuration file, the project dictionary files, and the glossary and deprecated-terms files are read as strict
YAML 1.2 with the Core schema, and no relaxed input is accepted. These rules apply to all of them:

- Only one YAML document is allowed. A second document (a `---` line after the content) is an error that gives its line
  and column.
- A flag is a plain `true`, `True`, `TRUE`, `false`, `False`, or `FALSE`. The YAML 1.1 spellings `yes`, `no`, `on`,
  `off`, `y`, and `n`, other cases such as `tRuE`, and a quoted flag (`"true"`) are errors. A whole number is a plain
  decimal integer with an optional sign. `0x1F`, `0b101`, `0o17`, `1_000`, `1:30`, and a quoted number are errors, and a
  leading zero is a decimal number (`010` is ten).
- A severity or a mode is a name, not a flag. `passive-voice: off`, `ing-form: off`, `warn`, and `error` are names,
  written without regard to case, and `off` is plain text in YAML 1.2, so they keep working.
- A key that is not part of the schema is ignored. A key that is repeated in a mapping is an error (`Duplicate key`),
  and so is a merge key (`<<`).
- A tag never converts a value, and only the Core tags are allowed: `!!null`, `!!bool`, `!!int`, `!!float`, `!!str`,
  `!!seq`, and `!!map`. A tag outside them (`!foo`, `!!timestamp`) is an error, and so is a Core tag on a value that is
  not of that type (`!!int abc`, `!!bool yes`). A glossary term or a dictionary word keeps its text, so `yes`, `no`,
  `on`, and `off` are plain text keys.
- A file can be nested at most 64 levels deep, and its aliases can expand to at most 100,000 nodes. A larger file is an
  error that gives its line and column.
- An error gives the reason, then the line and the column, counted from 1, for example `(line 3, column 5)`. A value of
  the wrong type also gives the YAML line that holds it.
- A control character (for example U+0001) is an error, and a tab cannot indent a line.

## Confining the Files That the Configuration Names

A configuration file names other files: the dictionary file, the glossary and deprecated-terms files, and the
`include` and `exclude` patterns. When you lint a repository that you do not own, or run the tool in a CI job for
other people's pull requests, you can keep the configuration from making the tool read any other file. The tool
has two options for this, and their values, defaults, and messages are the shared file-access options of the DEMA
Consulting tools (the file-access contract in `docs/user_guide/cli-contract.md` of the FileScope package):

- `--file-access follow|within|block` - `follow` (the default) opens any path and follows every link, as earlier
  versions did. `within` refuses a path outside the allowed roots. `block` does the same and also refuses a path
  that goes through a symbolic link or a junction.
- `--allow-root <folder or file>` - adds an allowed root. You can repeat it. It implies `within`, and it cannot go with
  `--file-access follow`.

```bash
ste100mark --file-access within
ste100mark docs/**/*.md --allow-root docs --allow-root ../shared
```

The roots of a contained mode are the current folder and the folder of the `--config` file, unless you give
`--allow-root`, which replaces them. A file that is outside the roots is a configuration error that names the path,
and the exit code is `1`; the tool never checks fewer files without saying so. The same happens for a path that goes
through a link to a folder outside the roots, for a file that is a hard link (its content can belong to a file
outside the roots), and for a `${VAR}` reference in a glossary or deprecated-terms path, because the environment is
not part of the configuration that a reviewer read. A root on a network share and hard links are refused in the
contained modes; use `--file-access follow` for them.

```text
Dictionary file '../shared/dictionary.yaml' ('/work/shared/dictionary.yaml') is refused: Path '/work/shared/dictionary.yaml' is outside the allowed roots; add a folder that contains it to the allowed roots.
```

The paths that you type on the command line stay trusted. The positional globs and the files that they select, the
`--config` file (and the default `.ste100mark.yaml` of the current folder), `--log`, and `--results` are not confined,
because you chose them. Only the files that a configuration file names are confined.

The old values of `--file-access` (`any`, `roots`, `no-symlinks`) are errors that name the value to write instead, for
example `write within instead of roots`.

## Profiles

A repository often mixes document types that need different linting behavior: procedural
step-by-step guides need the shorter Rule 4.1 sentence limit, while a requirements folder
legitimately uses the word "shall" in every entry and would otherwise trip a project's
dictionary. Each entry in `profiles` may set:

- `glob` (required) - one relative pattern identifying the files the profile applies to, with the
  syntax described in "File Selection and Glob Syntax". It is
  matched against each file's path relative to the directory where you run the tool (the
  current working directory), not the configuration file's directory. The tool checks every
  `glob` when it loads the configuration: an empty, malformed, or absolute `glob` is an error.
  Write `docs/**` for a folder, because `docs/` matches no file.
- `mode` (optional) - sets the writing mode for matching files. When a file matches more
  than one profile, the **first** declared profile that specifies a `mode` wins; a
  profile with no `mode` is skipped for mode resolution and falls through to
  `default-mode` or a later matching profile.
- `rules` (optional) - a partial override of the top-level `rules` section: only the
  knobs you list change, everything else keeps its global value. When a file matches
  multiple profiles that set `rules`, every matching profile's delta applies in
  declaration order, so a later profile wins on any single knob both profiles set.
- `dictionary.allow` / `dictionary.ignore` / `dictionary.allow-in-phrase` (optional) -
  additional terms/phrases allowed for matching files only, unioned with the
  corresponding top-level `dictionary` lists. A profile cannot supply its own
  `file`/`disallow`/`use-embedded` dictionary source - the merged term-to-sense
  dictionary is always the same project-wide; profiles only add per-file allowances on
  top of it.

## Project Dictionary Files

> **Important dictionary notice:** The embedded default dictionary in the tool is a small,
> originally-authored, illustrative and representative example. It is **not** the official
> ASD-STE100 Part 2 Dictionary. Ste100Mark does not provide full official ASD-STE100
> dictionary content out of the box.

Projects that require true ASD-STE100 Issue 9 compliance must supply your organization's
licensed ASD-STE100 dictionary file through `dictionary.file`. To avoid mixing illustrative
content with licensed vocabulary, set `dictionary.use-embedded: false` when you use your own
dictionary file.

### Word-Form Matching

By default a disallowed verb or noun also matches its inflected spellings. If `produce` is a
disallowed verb, the checker also flags "produces", "produced", and "producing"; a disallowed
noun also flags its plural. Matching is whole-word and case-insensitive, and an inflected
spelling goes through the same part-of-speech check as the base term, so a noun use of a
verb-only word is not flagged. The "-ed", "-ing", and irregular past or past-participle forms
(for example "produced" or "taken") are flagged only where the checker is confident the word
is used as a verb, because such forms are often adjectives ("the produced item") or nouns; an
uncertain match is not flagged. The base form and the "-s" and plural forms are unaffected.
Adjective, adverb, and general senses are matched only as
written, and for a multi-word term only the head verb of a phrasal verb inflects.

Four more cases are matched. A heading or table cell that holds a noun-phrase fragment, such as
"Performed checks", is not flagged for a past or -ing form unless an auxiliary verb ("is",
"has", "can", and similar) comes before it. A two-word verb with a particle, such as "carry
out", also matches when up to three words separate the verb from the particle ("carry the old
test out"). A verb also matches with one of the hyphen prefixes re, pre, cross, over, under,
out, mis, or co ("re-perform"); the message says "a prefixed form of". The irregular forms of a
verb built on an irregular base verb ("withstood" for "withstand") are also matched. Known
limit: "take the data off the page" matches "take off".

A spelling you allow (`dictionary.allow`, `dictionary.ignore`, an allowed phrase, or a
glossary term or variant) or list as its own dictionary key is never flagged as a generated
form. Allowing a base term also allows its forms. The message names the flagged form, for
example "Avoid 'produced' (a form of 'produce'); use 'made' instead." Alternatives are
inflected to match when this is safe, which includes the lexicon listing the inflected
spelling as a real form of the alternative (a preposition is never pluralized, for example).
Otherwise the base alternative is shown and the message
says so. To match only exact spellings, set:

```yaml
dictionary:
  match-word-forms: false
```

The project dictionary file uses the same YAML shape as the embedded example: each top-level
key is a disallowed term, mapping to a **list of one or more part-of-speech-tagged senses**.
Each sense has a `pos` (`noun`, `verb`, `adjective`, `adverb`, or `any` for a role-independent
connector), an `alternatives` list of suggested replacement words or phrases for that sense,
and an optional free-text `note`:

```yaml
utilize:
  - pos: verb
    alternatives: [use]
    note: Prefer the shorter, more common word.
impact:
  - pos: noun
    alternatives: [effect]
    note: Prefer the plain noun over the vague noun sense of "impact".
  - pos: verb
    alternatives: [affect]
    note: Prefer the plain verb over the vague verb sense of "impact".
prior to:
  - pos: any
    alternatives: [before]
    note: Simpler time relation.
```

A term with exactly one sense is reported using that sense unless the tagger confidently
resolves a role incompatible with the entry's part of speech (for example a verb-only entry
used as a noun); it is reported when the role is compatible or the result is inconclusive.
When a term has more than one sense, Ste100Mark uses the `DemaConsulting.PartOfSpeech`
part-of-speech tagger on the sentence that
contains the term to decide which sense applies. A confident noun, verb, adjective, or adverb decision reports
only the matching sense, whose alternatives are joined with natural "or"/Oxford-comma
phrasing, and the diagnostic message notes the grammatical role, for example
`Avoid 'impact'; use 'effect' instead (used as a noun).` When the tagger cannot decide (a
low-confidence answer, a part of speech other than noun, verb, adjective, adverb, or determiner, or a
multi-word term),
every sense is reported, grouped per part of speech and clearly labeled as ambiguous, for
example `Ambiguous part of speech for 'impact' — possible corrections: as a noun, use
'effect'; as a verb, use 'affect'.`

A confident determiner is a separate resolver result, not a dictionary sense role. It rules out
role-specific senses, so a determiner use such as `any` is not flagged against an adjective-only
entry. Only unsupported tags, low-confidence results, noun, verb or proper-noun tags on words that
the tagger does not recognize, and multi-word matches use the ambiguous
fallback.

The tagger is statistical, so it is not always right. It is bundled with the tool and runs
fully offline; nothing is downloaded. An answer is accepted only when its confidence is at
least 0.90, the strict threshold documented by the tagger library. A strict threshold favors
reporting a term as ambiguous over a wrong decision. Very short snippets and verbless
fragments (a heading such as "Heading:", a low-confidence noun compound, or a bare label) often get a
lower-confidence answer, so a term in them can be reported as ambiguous. The tagger also
reports whether a word is in its lexicon. A term that it does not recognize gets no noun or verb
decision, because the tagger's tag for that word is a guess, so the term is reported as
ambiguous. Known weak spots include a
sentence-initial imperative that reads like a noun phrase (for example "Test results daily")
and a verb followed by a number. In those cases a term can be reported with the wrong sense,
or not be reported at all. The writing mode does not influence the decision. Add an `allow`
entry or an `allow-in-phrase` entry to suppress a finding that you judge to be wrong.

A reported suggestion never includes the exact word that was just flagged as one of its own
alternatives, for both a confidently-resolved sense and an ambiguous, multi-sense result. For
example, if a matched inflected form such as "running" also appears in its sense's
alternatives list alongside "operating", only "operating" is suggested, since suggesting
"running" as a replacement for "running" would be a meaningless no-op.

The part-of-speech tagger also recognizes common technical plural nouns as the head of a
noun-noun compound. For example, in "Backup modules are monitored.", "backup" is tagged as a
noun modifier (not a verb) because the sentence context supports the noun reading.

A table's column-header row (for example a "Hazard"/"Use" header above a table of data rows)
and a bold admonition label at the very start of a block (for example `**Caution.**`) are
treated as short labels, not prose sentences, and are skipped entirely by `STE100-DICT` and
`STE100-ADV-INGFORM` - a bare label word is routinely a noun/verb/adjective/adverb-looking word out of any
sentence context, and flagging it would be noise rather than a genuine finding. The same word
appearing in an ordinary sentence elsewhere in the document, or in a table's data row rather
than its header row, is still checked normally.

A disallowed word appearing only inside a double-quoted span (for example a cited document
title) or a single-asterisk/underscore emphasis span (italicized text) is a mention of that
exact text, not a use of the word in the document's own prose, and is likewise skipped by
`STE100-DICT` and `STE100-ADV-INGFORM`. For example, in `The chapter is titled "System
Utilization".`, the disallowed word inside the quoted title is not flagged, while the same
word used in ordinary prose elsewhere in the document is still flagged.

**Why the real ASD-STE100 dictionary is not included:** The official ASD-STE100 Part 2
Dictionary is commercially-licensed, copyrighted content owned by ASD (Aerospace, Security
and Defence Industries Association of Europe). Because this repository is public and
published to NuGet, redistributing ASD's dictionary content would infringe ASD's copyright.
The embedded default dictionary shipped with Ste100Mark is therefore only an
originally-authored, illustrative and representative word list, intended to demonstrate the
feature and provide a reasonable default — it is **not** a substitute for the real standard.
Any organization that requires true ASD-STE100 compliance must obtain its own license from
ASD and supply its own dictionary file, in the format shown above, via the `dictionary.file`
configuration option.

## Project Glossary

A project glossary lists the terms that your project approves, such as product names and domain
words, and the part of speech of each term. The format is shared with DictionaryMark, so one file
can serve both tools. A glossary has three effects:

- An approved term is not reported as a dictionary finding.
- A multi-word approved term or variant is also an implicit `allow-in-phrase` entry (see
  "Phrase-Scoped Allowances"). A dictionary word inside it, for example `Test` inside `Test Mode`,
  is not reported there. The same word elsewhere is still reported. A longer disallowed term that
  contains the approved term, or a disallowed term that only partly overlaps it, is still
  reported. This applies to entries with `visible: false` and ignores letter case. It has no
  effect when `dictionary.enabled` is false.
- The part of speech of an approved term guides the tagger. This helps most when a term is a word
  that the tagger does not know, or when it changes how the words around it are read.

Add the glossary to the `dictionary` section of the configuration file:

```yaml
dictionary:
  glossary-file: docs/glossary.yaml          # one path or glob, or a list of them
  deprecated-file:
    - docs/deprecated-terms.yaml
    - ${SHARED_TERMS}/deprecated/*.yaml      # environment variable
  glossary-mode: hard                        # hard (default) or soft
  glossary:                                  # optional inline entries
    Zorbix: Name of Product A.
```

A glossary file maps each term to a definition string, or to an object. Every approved term must
have a definition that is not empty. A missing or empty definition is an error that names the term
and the file, even when `visible` is `false`:

```yaml
Zorbix:
  definition: Name of Product A.
  pos: proper-noun
  variants: [Zorbixes]
  visible: true
Test Mode:
  definition: A mode for acceptance tests.
  pos: noun
bleed valve: A valve that lets air out of a closed system.
```

- `definition` is required. In the object form it is a key; in the string form the string is the
  definition.
- `pos` is `noun` (the default), `verb`, `adjective`, `adverb`, or `proper-noun`. You can give a
  list. Variants must have the same number of words as the term.
- `visible: false` keeps the term in the tagger and allowed list, but marks it as hidden for
  DictionaryMark.
- An unknown key is an error.

A deprecated-terms file maps each retired term to its replacement:

```yaml
Product A:
  use: Product B
  where: Documents before 2.0.
```

`use` is required and `where` is optional. A deprecated entry has no definition. A finding for the term reads
`Avoid 'Product A'; use 'Product B' instead.`

**Paths:** A relative path or glob is resolved against the directory of the configuration file,
not the current directory, and a glob has the syntax described in "File Selection and Glob
Syntax". An absolute path and a UNC path (for example `\\server\share\terms.yaml`)
are used as they are. `${VAR}` is replaced by the environment variable; an undefined variable is an
error. Your CI job must be able to reach every shared location. A missing file, an unreachable
location, a malformed glob, and a glob that matches no file are errors, never an empty glossary.
The `dictionary.file` path follows the same rule: it is relative to the configuration file.

**Conflicts:** The same term in two sources is accepted when the entries are identical. These cases
are errors that name the term and the files, whatever the file order: a term with different fields
in two sources, a term that is both approved and deprecated, and an approved term that is also an
entry of the effective dictionary. To approve a dictionary word, use `dictionary.allow`; the
glossary is for terms that the dictionary does not contain. When `dictionary.enabled` is false, the
glossary is not loaded.

**Hard and soft mode:** In `hard` mode (the default) the tagger must use the part of speech from
the glossary for a matching term. This is the best choice for a curated glossary. In `soft` mode
the glossary only biases the tagger, and it changes few results. In both modes the glossary term
counts as a known word.

**Risks:**

- A wrong `pos` in a hard-mode entry forces a wrong tag. Check each entry.
- The tag of a term can change how the tagger reads the words next to it.
- A shared glossary can change without your project changing. Pin a versioned folder when you
  need repeatable results.
- A dictionary word inside an approved multi-word term is not checked there, but the same word
  alone is still checked. A longer disallowed term that contains the approved term is still
  reported.

## Phrase-Scoped Allowances

`dictionary.allow`/`dictionary.ignore` suppress a term project-wide, regardless of context -
useful for a term that is simply never a problem in your project (for example a product name).
Sometimes, though, a disallowed word is genuinely fine as part of one specific approved phrase,
but should still be flagged everywhere else it appears on its own. `dictionary.allow-in-phrase`
expresses exactly that: a match is suppressed only when it falls entirely inside an occurrence
of one of the listed phrases.

```yaml
dictionary:
  allow-in-phrase:
    - trail mix
    - primary mix
    - spark gap
    - stylus tip
    - duty cycle
```

For example, if `mix` is a disallowed term, `allow-in-phrase: [trail mix]` suppresses the
finding in "Fill the trail mix tank" (where "trail mix" is the name of a thing) while still
flagging "check the fuel mix" elsewhere in the same document. Matching is case-insensitive and
tolerant of extra whitespace: each space in the phrase matches one or more whitespace characters
(consecutive spaces need at least that many), and a tab or non-breaking space written in the
phrase matches only itself. A match is also suppressed when it lies inside an occurrence of the
phrase that overlaps another occurrence of the same phrase. A phrase made only of punctuation
cannot be matched. Like
`dictionary.allow`/`dictionary.ignore`, `dictionary.allow-in-phrase` can also be layered per
profile (see "Profiles" above) to scope a phrase allowance to matching files only.

## Detailed JSON Output

Use `--format json-detailed` when a tool or reviewer needs the evidence behind each dictionary
finding. The output is one JSON document. It keeps every field of the `json` format and adds a
`detail` object to each dictionary finding. The `text` and `json` formats do not change.

```bash
ste100mark docs/**/*.md --format json-detailed --context-lines 2
```

Use `--context-lines <n>` to set how many source lines appear before and after the finding
(0 to 10, default 2). The value 0 omits the `context` member. The option is valid only with
`--format json-detailed`; with any other format it is an argument error.

The root object adds `schema` (always `ste100mark-detailed/1`) and `contextLines`. Structural
findings, such as a semicolon finding, have no `detail` object. A dictionary finding has these
members in `detail`:

| Field | Description |
| --- | --- |
| `span` | Start and end line and column (1-based, end exclusive), segment offsets, and `columnsExact` |
| `sentence` | `text` of the sentence with the match, and `truncated` (capped at 400 characters) |
| `context` | `startLine` and `lines` (each capped at 300 characters); omitted when context is 0 |
| `contextKind` | `heading`, `table-cell`, `list-item`, `paragraph`, or `block-quote` |
| `match` | The matched text, the base term, and the form kinds (see below) |
| `tagger` | Role, probability, margin, threshold 0.90, outcome, and the fragment and participle rules |
| `confidence` | `class` and `reason`, from the table below |
| `suggestions` | The replacement alternatives |
| `suppression` | A `warning` and the `options` list of hints |

Columns are best effort. The tool finds the n-th occurrence of the text on its source line and
checks it against that line. In a table row, a column is accepted only when the text occurs once
in the row. When the tool cannot verify the location, `columnsExact` is `false` and the line
numbers remain correct. The form kinds are `base`, `third-person`, `past`, `participle`, `gerund`
and `plural`; the primary kind can also be `phrasal-split` or `hyphenated`. A generated form has no
separate "irregular" kind, because the word-form generator does not mark irregular forms.

### Confidence Classes

The classifier uses the first row that matches:

| Reason | Class | Condition |
| --- | --- | --- |
| `role-inconclusive` | doubtful | The tagger gave no role, and the outcome is not below-threshold or unknown-word |
| `multiple-senses` | doubtful | The word has more than one sense for the matched role |
| `tagger-below-threshold` | doubtful | The tagger was below the threshold, or did not know the word |
| `split-phrasal` | probable | A phrasal verb split by other words |
| `hyphenated-form` | probable | A hyphenated spelling of the term |
| `fragment-with-auxiliary` | probable | The match is in a fragment with an auxiliary verb |
| `participle-low-margin` | probable | A participle kept as a verb with a margin below 0.50 |
| `role-confident` | certain | The tagger gave a confident role |

Row 1 is narrower than "no role", so that row 3 stays reachable for low-confidence results.

### Suppression Hints

Each hint has a `kind`, a `snippet` of configuration YAML, and a `scope`:

- `allow` is always present. It uses the base term for a base or split match, and the lowercase
  surface text for a generated or hyphenated form.
- `allow-in-phrase` gives up to two phrases made of the match and a neighbor word from the same
  sentence. Punctuation between the words blocks a neighbor.
- `glossary` appears only for a generated form that is not split or hyphenated. The part of speech
  is adjective for past and participle forms, noun for gerund and plural forms, and none for
  third-person forms.

The `warning` always starts with "Use only for a true false positive". A hint hides every finding
it covers, so do not apply one to remove a real finding, for example the valve example "Perform the
test".

# Usage

## Display Version

Display the tool version:

```bash
ste100mark --version
```

## Display Help

Display usage information:

```bash
ste100mark --help
```

The usage information ends with a pointer to the built-in help.

## Built-in Help

The `help` command prints help topics that explain each task with worked examples, for people and
for AI agents that have only the installed tool: how to fix each rule code, how to configure the
checker and its dictionaries, how to accept a false positive, and how to run it in CI. List the
topics, then print one with its examples:

```bash
ste100mark help
ste100mark help rules
ste100mark help rules ste100-adv-passive
```

After `rules`, a rule code in lower case, such as `ste100-adv-passive` or `ste100-4-1`, finds the
card that explains how to rewrite the text. Add `--search <words>` to find a topic, `--example <name>` to
print one example of a topic, and `--json` to get any help answer as JSON. `help` is a command, not
an option: it must be the first argument, and `--silent` and `--log` do not apply to it. To lint a
file named `help`, write it as `./help`. The command exits with code 0 on success, and with code 2
after printing a hint for an unknown topic or a wrong help argument (see Error Handling).

## Self-Validation

Self-validation produces a report demonstrating that Ste100Mark is functioning
correctly. This is useful in regulated industries where tool validation evidence is required.

### Running Validation

To perform self-validation:

```bash
ste100mark --validate
```

To save validation results to a file:

```bash
ste100mark --validate --results results.trx
```

The `--result` option is an accepted alias for `--results`.

The results file format is determined by the file extension: `.trx` for TRX (MSTest) format,
or `.xml` for JUnit format. The folder of the results file is created when it does not exist.

### Heading Depth

Use `--depth <#>` to control the heading level of the validation output (default: `1`).
This is useful when embedding the validation report into a larger markdown document:

```bash
# Embed validation at heading level 2
ste100mark --validate --depth 2
```

### Validation Report

The validation report contains the tool version, machine name, operating system version,
.NET runtime version, timestamp, and test results.

Example validation report:

```text
# DEMA Consulting Ste100Mark

| Information         | Value                                              |
| :------------------ | :------------------------------------------------- |
| Tool Version        | 0.0.0                                              |
| Machine Name        | BUILD-SERVER                                       |
| OS Version          | Ubuntu LTS                                         |
| DotNet Runtime      | .NET                                               |
| Time Stamp          | 2024-01-15 10:30:00 UTC                            |

✓ Ste100Mark_VersionDisplay - Passed
✓ Ste100Mark_HelpDisplay - Passed
✓ Ste100Mark_LintCleanFileNoDiagnostics - Passed
✓ Ste100Mark_LintViolationFileDetectsIssues - Passed
✓ Ste100Mark_LintJsonOutputIsValidJson - Passed
✓ Ste100Mark_LintFileAccessRefusesOutsideRoot - Passed

Total Tests: 6
Passed: 6
Failed: 0
```

### Validation Tests

Each test proves specific functionality works correctly:

- **`Ste100Mark_VersionDisplay`** - `--version` outputs a valid version string.
- **`Ste100Mark_HelpDisplay`** - `--help` outputs usage and options information.
- **`Ste100Mark_LintCleanFileNoDiagnostics`** - linting a fully compliant Markdown file
  produces no diagnostics and a zero exit code.
- **`Ste100Mark_LintViolationFileDetectsIssues`** - linting a file with deliberate
  violations detects each expected rule code and returns a non-zero exit code.
- **`Ste100Mark_LintJsonOutputIsValidJson`** - `--format json` output parses as valid JSON.
- **`Ste100Mark_LintFileAccessRefusesOutsideRoot`** - `--file-access within` refuses a dictionary
  that the configuration names outside the allowed roots, with exit code 1, and names the file.

## Silent Mode

Suppress console output:

```bash
ste100mark --silent
```

## Logging

Write output to a log file:

```bash
ste100mark --log output.log
```

The folder of the log file is created when it does not exist, for example with
`--log artifacts/logs/ste100mark.log`.

## Error Handling

Unrecognized arguments cause the tool to print an error message to standard error and exit
with a non-zero exit code. Missing or malformed configuration and dictionary files also cause
a non-zero exit code. For example:

```text
Error: Unsupported argument '--unknown'
```

This behavior enables automated scripts and CI/CD pipelines to detect and surface
misconfiguration failures automatically. Argument errors are found before `--silent` and `--log`
take effect, so they are always printed and never logged. Errors found later, such as a results
file that cannot be written, follow `--silent` and `--log`: they are hidden from the console by
`--silent`, written to the log file by `--log`, and still give exit code 1.

Exit codes are: `0` for a clean pass (including a pass with only warn-severity findings when
`--strict` is not active), `1` when an error-severity lint finding was reported, a warn-severity
finding was reported with `--strict` active, or an argument/configuration error occurred (this
includes a malformed file pattern), and
`2` when the file selection (positional globs, or configured `include`/`exclude` patterns)
matched zero files. The `2` exit code exists because
`filesChecked: 0` alone is indistinguishable from a genuine clean pass to a caller that only
inspects the exit code — a typo'd glob, a misconfigured include pattern, or a moved directory
could otherwise silently "pass" a CI job that verified nothing. The JSON report also carries
an explicit `noFilesMatched: true` field for this case. When an empty selection is
legitimately expected (for example, a glob scoped to a directory that does not always exist),
pass `--allow-empty` to accept it as a normal success:

```bash
ste100mark docs/optional/**/*.md --allow-empty
```

The `help` command also uses exit code `2`, for an unknown help topic or a wrong help argument.
The two meanings cannot occur in the same invocation, because a lint run never starts with `help`.

# Command-Line Options

The following command-line options are supported:

| Option | Description |
| --- | --- |
| `[globs...]` | Optional Markdown globs/paths to lint; `!` excludes. Defaults to include/exclude patterns. |
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display help message |
| `--silent` | Suppress console output |
| `--validate` | Run self-validation |
| `--results <file>`, `--result <file>` | Write validation results to file (TRX or JUnit format) |
| `--depth <#>` | Set heading depth for markdown output (default: 1) |
| `--log <file>` | Write output to log file |
| `--config <file>` | Path to lint configuration file (default lookup: `.ste100mark.yaml`) |
| `--file-access <mode>` | How configuration-named files are opened: `follow` (default), `within`, or `block` |
| `--allow-root <folder or file>` | A folder or file that those files may be in (repeatable; implies `within`) |
| `--format <text\|json\|json-detailed>` | Diagnostic output format for linting (default: `text`) |
| `--context-lines <#>` | Context lines for `json-detailed` (0-10, default: 2; only with `json-detailed`) |
| `--strict` | Promote warn-severity lint findings to a failing exit code |
| `--allow-empty` | Treat a file selection that matches zero files as success (default: exit code 2) |
| `--list-rules` | Display the rule catalog as a JSON array and exit |

The configuration-named files are the dictionary, the glossary and deprecated-terms files, and the `include` and
`exclude` patterns. The globs that you type on the command line stay trusted, as do `--config`, `--log`, and
`--results`.

# Examples

## Example 1: Lint Markdown Files

```bash
ste100mark docs/**/*.md
```

## Example 2: Lint with JSON Output and Explicit Config

```bash
ste100mark docs/**/*.md --config .ste100mark.yaml --format json
```

## Example 3: Strict Mode

```bash
ste100mark docs/**/*.md --strict
```

## Example 4: Self-Validation with Results

```bash
ste100mark --validate --results validation-results.trx
```

## Example 5: Silent Mode with Logging

```bash
ste100mark --silent --log tool-output.log
```

## Example 6: Confine the Files That the Configuration Names

```bash
ste100mark docs/**/*.md --file-access within
ste100mark docs/**/*.md --allow-root docs --allow-root ../shared
```

## References

N/A
