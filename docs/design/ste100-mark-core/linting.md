## Linting

![Linting Structure](LintingView.svg)

### Purpose

The `Linting` subsystem performs the Markdown prose analysis for ASD-STE100-style
writing. It loads the effective lint configuration and dictionary, selects the Markdown
files in scope, extracts prose from each file, evaluates structural and vocabulary rules,
and reports the aggregated diagnostics in text or JSON format. Its role in Ste100MarkCore is to
provide the lint workflow that every host runs through the public API: the `ste100mark` tool and any
.NET application that uses the library package.

### Overview

The subsystem contains one orchestration unit (`Linter`), one reporting unit (`DiagnosticReporter`), one error unit
(`LintConfigurationException`), four analysis units (`MarkdownProseExtractor`, `SentenceAnalyzer`, `StructuralRules`,
and `DictionaryChecker`), three configuration/data units (`LintConfig`, `LintDictionary`, and `LintGlossary`), one YAML
reading unit (`YamlLoader`), two part-of-speech units (`PartOfSpeechResolver` and `PartOfSpeechGuesser`), two rule
metadata units (`RuleCodes` and `RuleCatalog`), and supporting value types (`Diagnostic`, `FindingDetail`, and
`Severity`). Together they convert raw Markdown input into deterministic lint findings aligned with the tool's official
STE100 rule checks and advisory heuristics.

The public API of the subsystem is the part of these units that a host uses: `Linter` with
`LinterOptions`, `LintResult`, and `LintOutcome`; `LintConfig` with its section types;
`DiagnosticReporter` with `ReportOptions` and `OutputFormat`; `LintConfigurationException`;
`RuleCatalog` and `RuleCodes`; and the value types `Diagnostic`, `Severity`, and the `FindingDetail`
family of records. The option, result, and section types have no unit of their own and are documented
with the unit that owns them. The analysis, dictionary, glossary, and part-of-speech units, the YAML
binding shapes, and the `DictionaryEvidence` and `EvidenceSuggestion` records are `internal`; the
`EvidenceSense` record is public because `FindingMatch` exposes it. The source folder contains these units:

- `Severity` - public closed severity set (`Off`, `Warn`, `Error`) shared by configuration and
  diagnostics.
- `Diagnostic` - public immutable finding record carrying file, location, rule code, severity,
  message, optional suggestion and citations, and the optional detail of the detailed report.
- `LintConfigurationException` - the one public exception type for a configuration, dictionary,
  glossary, deprecated-term, profile-glob, or file-pattern problem that the user can correct. It
  carries the file and, for a YAML parse error, the line and column.
- `LintConfig` - public configuration model for file selection, mode overrides, rule tuning, and
  dictionary settings. A host builds it in code or loads it from a `.ste100mark.yaml` file or from
  YAML text; the YAML binding shapes that sit behind the loaders are internal.
- `LintDictionary` - merged effective dictionary built from the embedded baseline,
  project-supplied dictionary file, and inline allow/disallow/ignore lists, with each term
  carrying one or more part-of-speech-tagged senses. The unit is internal; the `PartOfSpeech` enum
  and the `DictionarySense` record that the configuration model uses are public.
- `LintGlossary` - loader and validator of the project glossary (approved terms with a part of
  speech) and deprecated terms, which builds the tagger glossary and the allowed-term set. The unit
  is internal; the `GlossaryEntry` type that holds an inline entry is part of the configuration
  model.
- `YamlLoader` - the only unit that calls the SharpYaml parser: it reads the YAML text of a configuration, dictionary,
  or glossary file into a tree of nodes under fixed limits, and its `YamlBinder` binds the nodes with the YAML 1.2 Core
  schema rules. The text is read as strict YAML 1.2 and no relaxed input is accepted. The unit is internal.
- `PhraseIndex` - token index over approved phrases (glossary and `allow-in-phrase`) that tells
    `DictionaryChecker`
  whether a dictionary hit lies inside an approved phrase, without a regex per phrase.
- `WordFormInflector` - generates inflected spellings of dictionary terms (verb forms and noun
  plurals) and inflects replacement words, used by `DictionaryChecker` for word-form matching.
- `PartOfSpeechResolver` - resolves whether a matched term is used as a noun, verb, adjective, or adverb at its
  match site, used to select the applicable sense(s) of a multi-sense dictionary entry. It
  implements the internal `IPartOfSpeechResolver` interface and delegates to the
  `DemaConsulting.PartOfSpeech` OTS tagger (`Tagger.Default`): the sentence containing the
  match is tagged in one call, and a noun, verb, adjective, or adverb answer at or above a
  documented minimum confidence (0.90) is accepted. A confident determiner is preserved as the
  resolver-only `Determiner` result and rules out role-specific senses; other unsupported outcomes are
  inconclusive. `DictionaryChecker` calls it for general noun/verb/adjective/adverb sense selection and
  resolver-only determiner evidence.
- `PartOfSpeechGuesser` - lightweight, deterministic regex/rule-based heuristic retained
  solely for the `-ing`-form advisory. Its `GuessIngFormRole` method is called by
  `StructuralRules`'s `-ing`-form check to distinguish a genuine present-participle verb use
  from a gerund/process noun, a material noun (for example a substance or component name
  ending in `-ing`), or a participial adjective modifying a following noun. A word-level
  tagger cannot make that distinction (it tags a gerund with a direct object as a verb), so
  the heuristic was kept for this purpose only.
- `MarkdownProseExtractor` - line-based Markdown extractor that keeps headings, list items,
  table cells, and paragraphs, removing fenced code blocks and link destinations while
  retaining inline code spans verbatim. A table's header row (the row immediately followed
  by its `---` separator row) is tagged with the distinct `SegmentRole.TableHeader`, rather
  than `SegmentRole.TableRow`, so column-header label cells (for example "Hazard", "Use")
  can be treated as labels, not prose. The extractor also exposes
  `FindAdmonitionLabelSpans` (a bold label such as `**Caution.**`/`**Warning:**` at the
  very start of a block) and `FindQuotedOrEmphasisSpans` (a double-quoted or
  italicized/emphasized span, such as a cited document title) as span finders that
  `StructuralRules` and `DictionaryChecker` use to exclude label text and mentioned-not-used
  text from prose-oriented checks.
- `SentenceAnalyzer` - sentence splitter and rule-aware word counter for Rules 4.1 and
  8.4-8.7.
- `StructuralRules` - official Rule 4.1, Rule 8.1, and Rule 4.2 enforcement plus advisory
  paragraph-length, passive-voice, complex-verb (perfect/modal-perfect tense), and `-ing`
  form heuristics. The `-ing`-form check (`STE100-ADV-INGFORM`) delegates its role decision
  to `PartOfSpeechGuesser.GuessIngFormRole` and skips `Heading`/`TableHeader` segments and
  any admonition-label or quoted/emphasis span, so a heading, table header cell, label, or
  cited title never triggers the advisory. The passive-voice check
  (`STE100-ADV-PASSIVE`) treats an "is"/"are" + participle match as a predicate adjective,
  not a passive construction, when the participle is one of a curated set of common
  stative/adjectival participles (for example "energized", "closed", "seated",
  "unobstructed") or when the sentence is led by a common imperative verb (for example
  "Keep", "Confirm", "Stop") - unless an explicit "by \<agent\>" phrase immediately follows
  the participle, which always overrides both exemptions back to a genuine passive finding.
  This exemption is restricted to "is"/"are" auxiliary forms; "was"/"were"/"be"/"being"/
  "been" constructions are always evaluated as passive voice.
- `DictionaryChecker` - case-insensitive whole-term vocabulary checker using the effective
  merged dictionary and `PartOfSpeechResolver` sense selection (via `Resolve`).
  `TableHeader` segments are skipped entirely (column-header labels are not prose), and a
  match that falls entirely inside an admonition-label or quoted/emphasis span (see
  `MarkdownProseExtractor` above) is also skipped, alongside the pre-existing
  inline-code-span and allowed-phrase exclusions. The flagged word's own text is always filtered
  (case-insensitively) out of its reported suggestion/citations, so a diagnostic never
  recommends the exact word it just flagged as one of its own alternatives.
- `DiagnosticReporter` - public static formatter that turns a `LintResult` into text, JSON, or
  detailed JSON output, as a string or on a writer of the host. The `OutputFormat` enum (`Text`,
  `Json`, `JsonDetailed`), its `IsJson` helper, and the `ReportOptions` class are declared with it;
  the host selects the format through `ReportOptions.Format`. The tool and every library host use
  this one code path.
- `FindingDetail` - builds the detail object of a dictionary finding (location, sentence,
  context lines, match and tagger evidence, confidence class, suppression hints) for the
  `json-detailed` format from the evidence `DictionaryChecker` collected. The detail records are
  public data; the builder is internal.
- `Linter` - public, sealed, immutable orchestration class that ties the subsystem together. A host
  creates it once from a `LintConfig` and `LinterOptions` (or through one of the factory methods that
  load a configuration), then calls `Lint` for a string, or `LintFiles` or `LintConfiguredFiles` for
  files. Each call returns a `LintResult` with the diagnostics, the counts, and the `LintOutcome`
  that a host maps to its exit status. The linter reads no command line and writes no output.
- `RuleCodes` - single shared registry of rule-code string constants, referenced by
  `StructuralRules`, `DictionaryChecker`, and `RuleCatalog` so every emitted code has exactly
  one authoritative spelling. The constants are public so that a host can compare a finding with a
  code.
- `RuleCatalog` - public static, hand-authored catalog of every rule code the subsystem can emit,
  with title, classification (official/mechanical/advisory), suggestion kind, and applicable
  mode(s), serializable as JSON for the tool's `--list-rules` dispatch path and for library hosts.

The unit design details for the subsystem are documented in the companion unit files in
this folder: *Diagnostic Design*, *DiagnosticReporter Design*, *DictionaryChecker Design*, *FindingDetail Design*,
*LintConfig Design*, *LintConfigurationException Design*, *LintDictionary Design*, *LintGlossary Design*,
*Linter Design*, *MarkdownProseExtractor Design*, *PartOfSpeechGuesser Design*, *PartOfSpeechResolver Design*,
*PhraseIndex Design*, *RuleCatalog Design*, *RuleCodes Design*, *SentenceAnalyzer Design*, *Severity Design*,
*StructuralRules Design*, *WordFormInflector Design*, and *YamlLoader Design*.

> **Dictionary notice:** The embedded default dictionary in
> `src/DemaConsulting.Ste100Mark.Core/Linting/DefaultDictionary.yaml` is a small,
> originally-authored, representative example. It is **not** the official ASD-STE100 Part 2
> Dictionary. Each term carries one or more part-of-speech-tagged senses (noun/verb/adjective/adverb/any);
> a term with a single sense is reported unless the resolved role is
> confidently incompatible with its part of speech, while a multi-sense term is disambiguated
> by `PartOfSpeechResolver` at lint time. Projects that
> require true ASD-STE100 Issue 9 compliance must supply your organization's licensed
> ASD-STE100 dictionary through `dictionary.file`, and should set
> `dictionary.use-embedded: false` to avoid mixing illustrative content with licensed
> vocabulary.

```mermaid
flowchart TD
    Linter --> LintConfig
    Linter --> LintDictionary
    Linter --> LintGlossary
    Linter --> LintConfigurationException
    LintConfig --> LintConfigurationException
    LintDictionary --> LintConfigurationException
    LintGlossary --> LintConfigurationException
    LintGlossary --> LintDictionary
    LintGlossary --> PartOfSpeechResolver
    LintConfig --> YamlLoader
    LintDictionary --> YamlLoader
    LintGlossary --> YamlLoader
    Linter --> MarkdownProseExtractor
    MarkdownProseExtractor --> SentenceAnalyzer
    MarkdownProseExtractor --> DictionaryChecker
    SentenceAnalyzer --> StructuralRules
    LintConfig --> StructuralRules
    LintConfig --> LintDictionary
    LintDictionary --> DictionaryChecker
    DictionaryChecker --> PartOfSpeechResolver
    DictionaryChecker --> PhraseIndex
    DictionaryChecker --> WordFormInflector
    DictionaryChecker --> FindingDetail
    FindingDetail --> DiagnosticReporter
    StructuralRules --> PartOfSpeechGuesser
    StructuralRules --> DiagnosticReporter
    DictionaryChecker --> DiagnosticReporter
    Severity --> Diagnostic
    Diagnostic --> DiagnosticReporter
    RuleCodes --> RuleCatalog
    RuleCodes --> StructuralRules
    RuleCodes --> DictionaryChecker
```

### Interfaces

**Linter creation**: Builds an immutable linter for one configuration.

- *Type*: In-process .NET constructor and static factory methods (`Linter(LintConfig, LinterOptions?)`,
  `Linter()`, `Linter.FromConfigFile`, `Linter.FromDirectory`, and `Linter.FromYaml`).
- *Role*: Provider.
- *Contract*: Copies the configuration and the options, loads the project glossary and the effective
  dictionary that the configuration names, and validates them. The factory methods first load the
  configuration from a file path, from the `.ste100mark.yaml` of one folder (the defaults when the
  folder has none), or from YAML text with a base directory, and they set the configuration
  directory of the options so that relative dictionary and glossary paths resolve against it.
- *Constraints*: A null configuration is rejected with `ArgumentNullException`, and an empty path,
  folder, or base directory with `ArgumentException`. Every problem in the configuration, the
  dictionary, the glossary, the deprecated terms, or a profile glob raises
  `LintConfigurationException` here and never later during a lint call. With a scope in the
  `LinterOptions`, the configuration file, the dictionary, glossary, and deprecated-term files are
  read through it, and a file outside its roots raises `LintConfigurationException` that names the path.

**Linter.Lint**: Lints one Markdown string held in memory.

- *Type*: In-process .NET instance method.
- *Role*: Provider.
- *Contract*: Accepts the Markdown text and an optional display path that names the document in the
  findings and decides which profiles apply (`document.md` when none is given). Returns a
  `LintResult` whose `Files` list holds the display path.
- *Constraints*: A null string is rejected with `ArgumentNullException` and an empty display path with
  `ArgumentException`. The call reads no file and changes no state.

**Linter.LintFiles and Linter.LintConfiguredFiles**: Lint the files that a selection names.

- *Type*: In-process .NET instance methods, each with an overload that takes a FileScope `Scope`.
- *Role*: Provider.
- *Contract*: `LintFiles` applies the glob patterns of the caller, and `LintConfiguredFiles` applies the `include` and
  `exclude` patterns of the configuration. Relative patterns are anchored at the base directory (the current directory
  when it is omitted, or `Scope.BaseDirectory` for the scope overloads), except that the configured patterns are
  anchored at the configuration directory when a scope of the caller is used, no base directory is given, and
  `LinterOptions.ConfigDirectory` is set
  and differs from its base folder. The display paths and the profile globs are written relative to the base directory.
  With a scope in the `LinterOptions` the calls without a scope use that scope, a base directory must then be omitted or
  name its base folder, and a scope that the caller passes to a call wins for that call. The call checks the
  cancellation token before the selection and between files. The result lists the checked files in a deterministic order
  and reports an empty selection through `LintResult.NoFilesMatched` unless the options accept it.
- *Constraints*: A malformed pattern, a path that a contained scope refuses, a part of the tree that
  cannot be read, and an `exclude` entry that starts with `!` raise `LintConfigurationException`. An
  unreadable linted file raises `IOException` or `UnauthorizedAccessException`, and a canceled run
  raises `OperationCanceledException`.

**LintResult**: Carries the findings and the pass or fail decision of one call.

- *Type*: Read-only .NET class, created only by `Linter`.
- *Role*: Provider.
- *Contract*: Holds the diagnostics, the display paths of the checked files, the error and warning
  counts, whether the selection was empty, and the `LintOutcome`. `Outcome` is `NoFilesMatched` when
  nothing was checked and an empty selection is not accepted, otherwise `Failed` when there is an
  error finding or, in strict mode, a warn finding, otherwise `Success`. The numeric values equal the
  exit codes 0, 1, and 2 of the tool.
- *Constraints*: The result and its lists are read-only and can be shared across threads.

**LintConfig.FromFile and LintConfig.FromYaml**: Load the configuration model.

- *Type*: In-process .NET static methods.
- *Role*: Provider.
- *Contract*: Read a `.ste100mark.yaml` file or YAML text into a `LintConfig`. An empty or
  comment-only document gives the defaults. They read the YAML only; the files that the
  configuration names are read when a `Linter` is created. `LintConfig.FromFile(Scope, string)` reads
  the file through a scope of the caller.
- *Constraints*: A missing file, a YAML parse error, a value of the wrong type, and an invalid profile
  glob raise `LintConfigurationException`; a parse error carries the file, the line, and the column.

**DiagnosticReporter.Format and DiagnosticReporter.Write**: Format a result as a report.

- *Type*: In-process .NET static methods.
- *Role*: Provider.
- *Contract*: `Format` returns the text, JSON, or detailed JSON report of a `LintResult` as one
  string, selected by `ReportOptions.Format`, and `Write` writes it with one line break to a
  `TextWriter` of the host. The tool and every library host get the same output from the same code.
- *Constraints*: A null result or writer is rejected with `ArgumentNullException`. The methods keep
  no state and perform no I/O other than the write to the writer.

**RuleCatalog.ToJson**: Returns the rule catalog as one JSON array.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: The array has one entry for each rule code with its title, classification, suggestion
  kind, and modes. `RuleCatalog.Entries` gives the same data as objects.
- *Constraints*: None.

### Design

The subsystem has one entry point class, `Linter`, and its work has two phases. The collaboration
sequence of the construction phase, which runs once for each linter, is:

1. `LintConfig.Snapshot` makes a deep copy of the configuration and compiles every profile glob, so
   an invalid glob is reported when the linter is created. The caller keeps no way to change the copy.
   `LintConfig.FromFile` and `LintConfig.FromYaml` have already read the YAML into the
   internal YAML binding shapes and mapped them to the public model, so that the YAML and the code
   routes meet in one model.
2. When `dictionary.enabled` is not `false`, `LintGlossary.Load` reads the project glossary and the deprecated terms
   (the inline entries and the files, through the FileScope scope in the options, or a trusted scope at the
   configuration directory when there is none), then `LintDictionary.Load` merges the embedded illustrative dictionary
   (unless disabled), the optional project dictionary file, inline `disallow` entries, the deprecated terms, and the
   `allow`/`ignore` removal lists. `LintGlossary.ValidateAgainst` rejects an approved term that is also a dictionary
   entry. When the glossary has tagging entries, the linter creates its own `PartOfSpeechResolver`; otherwise it uses
   the shared one. The multi-word glossary terms are indexed once in a `PhraseIndex`. When the dictionary check is
   disabled, none of this is loaded.

The collaboration sequence of a lint call, which can run many times and on several threads, is:

3. For `LintFiles` and `LintConfiguredFiles`, `Linter` builds one ordered pattern list and resolves
   it with `Scope.Glob` of FileScope. The patterns of the caller are used exactly as written; with
   `LintConfiguredFiles` the list is the configured `include` patterns in order (`**/*.md` when there
   are none), followed by each configured `exclude` pattern written as `!` plus the pattern, so an
   exclusion always wins. A pattern that starts with `!` excludes, and the last matching pattern wins.
   A malformed pattern, an unreadable location, or a refused path raises `LintConfigurationException`.
   Immediately afterward the result knows whether the selection is empty: with no file checked and
   `AllowEmptySelection` not set, the `LintResult` reports `NoFilesMatched`, no rule is evaluated, and
   the outcome is `NoFilesMatched`. The files are read as text through a FileScope scope and never
   directly: the scope in the options when it is set, the scope that the caller passes to the call, or a
   trusted scope that the call creates, so a contained scope confines every read.
4. For each document, `Linter` resolves the mode, rules, allowed terms, and allowed phrases through
   `LintConfig.ResolveMode`, `ResolveRules`, `ResolveAllowedTerms`, and `ResolveAllowedPhrases`,
   applying the profiles that match the display path. The display path is relative to the base
   directory of the call and uses `/`; for a string it is the display path that the caller gave.
   `MarkdownProseExtractor.Extract` emits the prose segments in document order, and
   `SentenceAnalyzer.Split` interprets them for the Rule 4.1 word-limit and the advisory
   paragraph and passive checks. `StructuralRules.Evaluate` and `DictionaryChecker.Evaluate` each
   return immutable `Diagnostic` values. The explicit allowed-phrase sets are indexed once for each
   distinct set of contributing profiles and kept in a bounded, concurrent cache of at most 64 sets.
5. When `DetailedFindings` is set, `DictionaryChecker` collects evidence and `Linter` builds one
   `FindingDetail` for each dictionary finding from the source lines and the context-line count of
   the options, attaches it to the `Diagnostic`, and drops the evidence so that the result does not
   keep the prose segments alive. Without that option, no evidence is collected.
6. `Linter` returns a `LintResult`. The result derives the error and warning counts and the outcome
   from the diagnostics and the options: error-severity diagnostics always fail the run; warn-severity
   diagnostics also fail it in strict mode; an empty selection that the options do not accept has the
   distinct outcome `NoFilesMatched`. The linter itself sets no exit status and writes no output.
7. The host passes the result to `DiagnosticReporter.Format` or `DiagnosticReporter.Write`, which
   writes the text, JSON, or detailed JSON report from the result and `ReportOptions` alone.

All per-call state is local to the call, and all instance state is read-only after construction
except the bounded phrase-index cache, which is a concurrent dictionary. This is why one `Linter` can
serve several threads, and why creating one linter and reusing it avoids the cost of loading the
dictionary and glossary again. The first dictionary check in the process also loads the
part-of-speech data, which later checks of any linter reuse.

The subsystem reports the following rule codes:

- `STE100-4.1` - Sentence word-count limit, using the counting rules implemented for Rules
  8.4-8.7. Official STE100 rule.
- `STE100-8.1` - Semicolon prohibition in prose. Official STE100 rule.
- `STE100-4.2` - Contraction prohibition in prose. Official STE100 rule.
- `STE100-ADV-PARA` - Paragraph sentence-count cap. Advisory heuristic; not an official
  STE100 rule.
- `STE100-ADV-PASSIVE` - Passive-voice detection (`to be` + past participle heuristic).
  Advisory heuristic; not an official STE100 rule.
- `STE100-ADV-COMPLEXVERB` - Perfect and modal-perfect tense detection. Advisory
  heuristic; not an official STE100 rule.
- `STE100-ADV-INGFORM` - `-ing` form detection. Advisory heuristic; not an official
  STE100 rule.
- `STE100-DICT` - Effective dictionary/disallow-list enforcement. Tool-defined dictionary
  check; reported as an error.

`STE100-4.1`, `STE100-8.1`, and `STE100-4.2` are always emitted at error severity when the
corresponding check is enabled. `STE100-ADV-PARA` emits a warning when
`rules.max-sentences-paragraph` is greater than zero and a paragraph exceeds the
configured cap. `STE100-ADV-PASSIVE` emits at the severity configured by
`rules.passive-voice`. `STE100-ADV-COMPLEXVERB` emits at the severity configured by
`rules.complex-verb`, and `STE100-ADV-INGFORM` emits at the severity configured by
`rules.ing-form`. `STE100-DICT` depends on the effective dictionary content; when a
project provides its own licensed dictionary file, that file becomes the authoritative
vocabulary source for the subsystem.

`RuleCatalog` is now the single source of truth for the rule-code metadata above (title,
classification, suggestion kind, and applicable modes), consumed by the tool's `--list-rules`
dispatch and by library hosts through the public API. `RuleCodes` is the single source of truth for
the code strings themselves: `RuleCatalog`, `StructuralRules`, and `DictionaryChecker` all reference
the same `RuleCodes` constants rather than duplicating rule-code literals, so a code cannot
be added to an emitter without a compile-time-visible corresponding constant. Every rule code
emitted by `StructuralRules` or `DictionaryChecker` has a corresponding `RuleCatalog.Entries`
row.
