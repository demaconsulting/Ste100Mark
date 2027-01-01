### LintConfig

![Linting Structure](LintingView.svg)

#### Purpose

`LintConfig` and its supporting types are the public configuration model of the library. They model
the `.ste100mark.yaml` schema, so that a host builds the configuration in code or loads it from a YAML
file or from YAML text with the same result, and they provide the configuration behaviors the
subsystem needs at runtime: resolving the effective `LintMode`, `RulesConfig`, and per-file dictionary
allowances for a file. Document-type-scoped tuning (for example, a requirements folder that
legitimately uses "shall") is expressed through `Profiles`, whose deltas are layered over the global
`Rules` and `Dictionary` settings rather than duplicating the whole configuration file per document
type. The model, its section types, and the loaders are part of the public API of the library.

> **Dictionary notice:** The `dictionary.file` setting is how projects provide your
> organization's licensed ASD-STE100 dictionary when true ASD-STE100 Issue 9 compliance is
> required. The embedded default dictionary is only an illustrative example and must not be
> treated as the official ASD-STE100 Part 2 Dictionary.

#### Data Model

The section types are public, sealed, mutable classes (plain data), declared in `LintConfigSections.cs`.
The YAML keys are unchanged, and the default of every property is the default of the YAML file. A
`null` collection or section that a caller assigns is treated as empty or as the defaults.

**LintMode**: enum - selects the sentence-length profile applied to a file.

- `Procedure` - 20-word Rule 4.1 sentence limit.
- `Descriptive` - 25-word Rule 4.1 sentence limit.

**RulesConfig**: configuration class for structural and advisory rule tuning; also the global
`rules:` section value.

- `MaxWordsProcedure`: `int` - default 20.
- `MaxWordsDescriptive`: `int` - default 25.
- `AllowSemicolons`: `bool` - default `false`; disables Rule 8.1 when `true`.
- `AllowContractions`: `bool` - default `false`; disables Rule 4.2 when `true`.
- `MaxSentencesParagraph`: `int` - advisory paragraph cap; default 6; `0` disables it.
- `PassiveVoice`: `Severity` - advisory passive-voice severity; default `Warn`.
- `ComplexVerb`: `Severity` - advisory complex-verb (perfect/modal-perfect tense) severity;
  default `Warn`.
- `IngForm`: `Severity` - advisory `-ing` form severity; default `Warn`.
- `WithOverrides(RulesOverride? overrideValues)`: `RulesConfig` - internal; returns a copy of this
  instance with every non-null field of `overrideValues` applied on top; fields left `null` in
  `overrideValues` keep this instance's value. Used by `LintConfig.ResolveRules` to layer a
  matching profile's rule delta over the global rules.

**RulesOverride**: partial rule-tuning deltas bound from a `Profile`'s `rules:` section; every
property is nullable so a profile only states the knobs it changes.

- `MaxWordsProcedure`, `MaxWordsDescriptive`: `int?`
- `AllowSemicolons`, `AllowContractions`: `bool?`
- `MaxSentencesParagraph`: `int?`
- `PassiveVoice`, `ComplexVerb`, `IngForm`: `Severity?`

**DictionaryOverride**: partial dictionary deltas bound from a `Profile`'s `dictionary:`
section. Unlike the global `DictionaryConfig`, a profile cannot supply its own `file`/
`disallow`/`use-embedded` dictionary source - the merged term-to-sense dictionary is always
identical project-wide; a profile can only layer additional allowances on top of it for the
files it matches.

- `Allow`: `IList<string>` - additional terms allowed for matching files, unioned with the
  global `DictionaryConfig.Allow`.
- `Ignore`: `IList<string>` - additional terms ignored for matching files, unioned with the
  global `DictionaryConfig.Ignore`. Applied identically to `Allow`.
- `AllowInPhrase`: `IList<string>` - additional phrase-scoped allowances for matching files,
  unioned with the global `DictionaryConfig.AllowInPhrase`.

**Profile**: glob-scoped mode/rules/dictionary tuning entry (the `profiles:` list item type).

- `Glob`: `string` - one glob pattern relative to the base directory of the lint run, written with
  `/`. It has the glob syntax of FileScope: `*`, `**`, `?`, and `[...]` classes, names compared
  ignoring case, dot files matched like any other, and no folder shorthand (`docs/**`, not `docs/`).
  A malformed, empty, rooted (a drive, UNC, or root), or drive-relative glob is invalid. A leading
  `!` is a literal character here, so such a profile never matches.
- `Matches(relativeFilePath)`: `bool` - internal; compiles `Glob` once with `GlobPattern.Parse`,
  caches the compiled pattern together with the glob text it came from, rejects an invalid glob with
  a `LintConfigurationException`, and tests the path text in memory. It reads no file system.
- `Mode`: `LintMode?` - writing mode to apply when `Glob` matches, or `null` to leave mode
  resolution to `DefaultMode` or another matching profile.
- `Rules`: `RulesOverride?` - partial rule-tuning delta applied for files matching `Glob`, or
  `null` for no rule changes.
- `Dictionary`: `DictionaryOverride?` - additional dictionary allow/ignore/allow-in-phrase terms
  for files matching `Glob`, or `null` for no dictionary changes.

**DictionaryConfig**: global dictionary merge settings.

- `File`: `string?` - optional project dictionary file path, relative to the configuration
  directory or absolute.
- `Disallow`: `IDictionary<string, List<DictionarySense>>` - inline disallowed terms and their
  POS-tagged sense list(s). `DictionarySense` is a public record with `Pos` (`PartOfSpeech`),
  `Alternatives`, and `Note`; the `PartOfSpeech` value `Determiner` is for the resolver only and is
  rejected in a configuration.
- `Allow`: `IList<string>` - terms to remove from the effective dictionary, project-wide.
- `Ignore`: `IList<string>` - terms excluded for documentation clarity but removed the same
  way as `Allow`.
- `AllowInPhrase`: `IList<string>` - phrases within which a disallowed term match is
  suppressed, without suppressing the same term elsewhere in the segment; unlike `Allow`/
  `Ignore`, does not remove the term from the effective dictionary project-wide.
- `UseEmbedded`: `bool` - default `true`; disables the embedded illustrative baseline when
  `false`.
- `MatchWordForms`: `bool` - default `true`; when `false`, `DictionaryChecker` matches only the
  exact dictionary spelling and skips generated inflected forms (see `WordFormInflector`).
- `Enabled`: `bool` - default `true`; when `false`, `Linter` skips loading a dictionary
  entirely and does not run `DictionaryChecker`, disabling the `STE100-DICT` check project-wide
  without requiring any dictionary source. Distinct from `UseEmbedded`, which only removes the
  embedded baseline while the check itself still runs against any remaining sources.
- `GlossaryFiles`, `DeprecatedFiles`: `IList<string>` - paths or globs read by `LintGlossary`. The
  YAML keys are `glossary-file` and `deprecated-file`, each a single path or a list of paths (a
  mapping is an error).
- `GlossaryMode`: `GlossaryModeSetting` (`Hard` or `Soft`) - default `Hard`; any other value in the
  YAML is an error.
- `Glossary`: `IDictionary<string, GlossaryEntry>` - inline approved entries keyed by term.
- `DeferredError`: `LintConfigurationException?` - internal; the first shape error that was found
  in the glossary keys while the YAML was loaded. The glossary loader raises it only when the
  dictionary check is enabled, so a configuration that switches the check off never fails because
  of those keys.

**GlossaryEntry**: public class for one inline approved term.

- `Definition`: `string` - required and not empty; the loader rejects an empty definition.
- `PartsOfSpeech`: `IList<GlossaryPartOfSpeech>` - default `Noun` when empty; `GlossaryPartOfSpeech`
  is `Noun`, `Verb`, `Adjective`, `Adverb`, or `ProperNoun`.
- `Variants`: `IList<string>` - other spellings of the term.
- `Visible`: `bool` - default `true`.

**LintConfig**: root configuration class.

- `DefaultFileName`: `const string` - `.ste100mark.yaml`, the file name that `Linter.FromDirectory`
  looks for.
- `DefaultIncludePattern`: `internal const string` - `**/*.md`, used when `Include` is empty.
- `Include`: `IList<string>` - default empty; treated by `Linter` as `**/*.md` when empty. An entry
  that starts with `!` is an exclusion in the order of the list.
- `Exclude`: `IList<string>` - exclusion globs. `Linter` appends them after every include, so an
  exclusion always wins. An entry must not start with `!`.
- `DefaultMode`: `LintMode` - default `Descriptive`.
- `Profiles`: `IList<Profile>` - glob-scoped mode/rules/dictionary tuning, evaluated in
  declaration order (see Key Methods for the distinct first-match-wins vs. layered-merge
  resolution rules).
- `Rules`: `RulesConfig` - global rule tuning; defaults to a new `RulesConfig` instance.
- `Dictionary`: `DictionaryConfig` - global dictionary configuration; defaults to a new instance.
- `SourcePath`: `string?` - internal; the path or name that the configuration was loaded from, used in
  messages and to label inline glossary entries; `null` when it was built in code.

**YAML binding shapes**: the internal classes `LintConfigYaml`, `ProfileYaml`, `DictionaryOverrideYaml`,
`DictionaryConfigYaml`, and `DictionarySenseYaml` in `LintConfigYaml.cs`. Each has a `Read` method that binds its keys
from the nodes of the `YamlLoader` unit through `YamlBinder`, and `ToModel` and `CopyTo` map them into the public model.
They are separate from the public model so that the public types have typed members and documented defaults, while the
YAML keys stay as they were. `DictionarySenseYaml` is also the binding shape of the dictionary files that
`LintDictionary` reads.

#### Key Methods

**FromFile(string path)**: Loads a configuration from a YAML file.

- *Parameters*: `string path` - the file, absolute or relative to the current directory.
- *Returns*: `LintConfig` - a new, fully populated configuration.
- *Preconditions*: `path` is not null or empty.
- *Postconditions*: An empty or comment-only file gives the defaults. Relative paths inside the
  file are not resolved here; they resolve against `LinterOptions.ConfigDirectory` when a `Linter` is
  created. Every call returns an independent instance. The file is read through a trusted FileScope
  scope at the working directory that lasts for the call.

**FromFile(Scope scope, string path)**: The same, through a scope of the caller.

- *Parameters*: `Scope scope` - the scope that resolves the path and reads the file; the method does not
  dispose it; `string path` - absolute, or relative to `Scope.BaseDirectory`.
- *Preconditions*: `scope` is not null; `path` is not null or empty.
- *Postconditions*: The result is the one of the path overload. A contained scope refuses a path outside
  its roots (absolute, with `..`, or through a link) and a hard-linked file, and the refusal is a
  `LintConfigurationException` that names the path. `SourcePath` keeps the path as written.

**FromYaml**: Loads a configuration from YAML text.

- *Parameters*: `string yaml` - the text; `string? sourceName` - an optional name for messages and
  for the `FilePath` of a failure.
- *Returns*: `LintConfig`.
- *Preconditions*: `yaml` is not null.
- *Postconditions*: An empty string gives the defaults. No file is read.

`Load(path, scope)` is the internal common path: it treats a `null` path as "no configuration file resolved" and returns
the defaults, creates and later disposes a trusted scope when the caller gives none, asks the scope whether the file
exists (`Lint configuration file '...' not found.` when it does not), reads the text with `Scope.ReadAllText`, and calls
the parser. A `PathException` or `PathAccessException` of the scope becomes a `LintConfigurationException`
(`Lint configuration file '...' is refused: ...`) with the path in `FilePath`. The parser reads the text with
`YamlLoader.Read` into `LintConfigYaml` (kebab-case keys, a key that no property has is ignored, and the scalar rules of
the *YamlLoader* unit), maps it into the public model with `ToModel`, and then compiles every profile glob, so that a
malformed, empty, or rooted glob is reported when the configuration is loaded with the source named, and is not a
profile that silently never matches.

**Snapshot**: Creates a deep, independent copy of the configuration, internal.

- *Returns*: `LintConfig` - a copy with every collection and section copied (a `null` collection or
  section counts as empty or as the defaults) and every profile glob compiled.
- *Postconditions*: `Linter` works on the snapshot, so later edits to the object of the caller never
  change an existing linter, and the compiled globs are never written again, so concurrent readers
  need no lock.

**ResolveMode**: Resolves the effective mode for one file path.

- *Parameters*: `string relativeFilePath` - file path relative to the base directory of the run,
  using forward slashes.
- *Returns*: `LintMode` - the first matching profile's mode, or `DefaultMode`.
- *Preconditions*: `relativeFilePath` is not null.
- *Postconditions*: Iterates `Profiles` in declaration order and returns the `Mode` of the
  first entry that both matches the glob and has a non-null `Mode`; profiles matching the
  glob but carrying only `Rules`/`Dictionary` deltas (a `null` `Mode`) are skipped for this
  resolution and considered separately by `ResolveRules`/`ResolveAllowedTerms`. Returns
  `DefaultMode` when no matching profile specifies a mode.

**ResolveRules**: Resolves the effective `RulesConfig` for one file path.

- *Parameters*: `string relativeFilePath` - file path relative to the base directory of the run.
- *Returns*: `RulesConfig` - the global `Rules`, layered with every matching profile's
  `Rules` delta.
- *Preconditions*: `relativeFilePath` is not null.
- *Postconditions*: Unlike `ResolveMode` (first match wins), **every** profile whose glob
  matches and whose `Rules` is non-null contributes its delta via
  `RulesConfig.WithOverrides`, applied in declaration order, so a later matching profile
  wins over an earlier one for any single knob both set. A file can therefore pick up, for
  example, a stricter word limit from one profile and a relaxed passive-voice severity from
  another, simultaneously.

**ResolveAllowedTerms**: Resolves the additional dictionary allow/ignore terms for one file
path.

- *Parameters*: `string relativeFilePath` - file path relative to the base directory of the run.
- *Returns*: `IReadOnlyCollection<string>` - the global `Dictionary.Allow`/`Dictionary.Ignore`
  terms, unioned with the `Dictionary.Allow`/`Dictionary.Ignore` terms of every matching
  profile, case-insensitively de-duplicated.
- *Preconditions*: `relativeFilePath` is not null.
- *Postconditions*: The returned set is passed to `DictionaryChecker.Evaluate` as
  `extraAllowedTerms`, so it suppresses matches for this file only without altering the
  merged `LintDictionary` used for every other file.

**ResolveAllowedPhrases**: Resolves the phrase-scoped dictionary allowances for one file path.

- *Parameters*: `string relativeFilePath` - file path relative to the base directory of the run.
- *Returns*: `IReadOnlyCollection<string>` - the global `Dictionary.AllowInPhrase` phrases,
  unioned with the `Dictionary.AllowInPhrase` phrases of every matching profile,
  case-insensitively de-duplicated.
- *Preconditions*: `relativeFilePath` is not null.
- *Postconditions*: The returned set is indexed in a `PhraseIndex` that is passed to
  `DictionaryChecker.Evaluate` as
  `allowedPhrases`, so a term match falling wholly inside one of these phrases is suppressed
  for this file only, without suppressing the same term elsewhere in the segment or altering
  the merged `LintDictionary` used for every other file.

**ResolveAllowedPhraseKey**: Identifies which sources contribute explicit phrases to one file.

- *Parameters*: `string relativeFilePath` - file path relative to the base directory of the run.
- *Returns*: `string` - the comma-separated zero-based indexes of the matching profiles that
  carry `AllowInPhrase` entries (empty when only the global list applies).
- *Postconditions*: Two files with the same key have the same `ResolveAllowedPhrases` result,
  so `Linter` builds one `PhraseIndex` per key instead of per file.

Each profile glob check calls `Profile.Matches`, which uses the glob compiled once for that
profile, so each glob is evaluated independently.

#### Error Handling

`FromFile` and `FromYaml` raise `LintConfigurationException` when the file does not exist, cannot be read, is not valid
YAML, has a value of the wrong type (including a glossary key of the wrong shape when the dictionary check is enabled),
or has an invalid profile glob. The parser wraps every YAML failure, so a host has one exception type to catch. A YAML
parse error carries the path or source name, the line, and the column in `FilePath`, `Line`, and `Column`; the message
names the file or the source. A value of the wrong type (an unknown enum name such as `glossary-mode: strict`, or text
where a number is expected) is reported with the reason that the conversion gives, which names the value, followed by
the line and column and the trimmed text of that YAML line, which names the key. A syntax error, a second YAML document,
a nesting deeper than 64 levels, and aliases that expand to more than 100,000 nodes are reported with their reason
followed by `(line L, column C)`. The message keeps the prefix `Failed to parse lint configuration` and the source.
`FromFile` and `FromYaml` reject a null or empty argument with `ArgumentNullException` or `ArgumentException`. The
`Resolve*` methods and `Matches` raise the same `LintConfigurationException` for an invalid profile glob when a
configuration was never snapshotted, and `ArgumentNullException` propagates for a null path. A `LintConfig` is plain
mutable data and is not thread-safe while it is edited.

#### Dependencies

- **LintConfigurationException** - the exception type for every configuration problem.
- **YamlLoader** - reads the YAML text into nodes and binds them, and gives the failures their one-based position.
- **FileScope** (OTS) - `GlobPattern` for the profile glob match, and `FsPath.Classify` to refuse a
  rooted glob; see *FileScope*.
- **LintGlossary** - parses the inline glossary entries of the YAML into the public entry form.
- **Severity** - advisory severity configuration.
- **.NET BCL** - file-system access through `File`.

#### Callers

- **Linter** - loads the configuration (the factory methods and the constructor), copies it, and
  resolves each file's lint mode, effective rules, and per-file dictionary allowances.
- **Library hosts** - build a `LintConfig` in code, or load one with `FromFile` or `FromYaml`.
- **LintDictionary** - consumes the global `DictionaryConfig` during dictionary merge.
- **LintGlossary** - consumes the inline glossary entries and the glossary and deprecated-term paths.
- **DictionaryChecker** - consumes the per-file `ResolveAllowedTerms`/`ResolveAllowedPhrases`
  results as `extraAllowedTerms`/`allowedPhrases`.
