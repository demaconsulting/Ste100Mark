### LintDictionary

![Linting Structure](LintingView.svg)

#### Purpose

`LintDictionary` builds and serves the effective vocabulary used by the dictionary check. Its
single responsibility is to merge the embedded illustrative baseline, any project-supplied
dictionary file, and inline allow/disallow/ignore configuration into one case-insensitive
lookup structure that `DictionaryChecker` can evaluate consistently for every file in a lint
run.

> **Dictionary notice:** The embedded default dictionary resource is a small,
> originally-authored, representative example. It is **not** the official ASD-STE100 Part 2
> Dictionary. Projects that require true ASD-STE100 Issue 9 compliance must supply your
> organization's licensed ASD-STE100 dictionary through `dictionary.file`.

#### Data Model

**PartOfSpeech**: enum of grammatical roles a sense applies to - `Any`, `Noun`, `Verb`,
`Adjective`, `Adverb`.

**DictionarySense**: immutable record describing one grammatical sense of a term.

- `Pos`: `PartOfSpeech` - grammatical role this sense applies to.
- `Alternatives`: `IReadOnlyList<string>` - suggested replacements for this sense.
- `Note`: `string?` - optional rationale.

**DictionaryEntry**: immutable record describing one disallowed term.

- `Term`: `string` - disallowed word or phrase.
- `Senses`: `IReadOnlyList<DictionarySense>` - one or more POS-tagged senses, in declaration
  order. A term with exactly one sense is the sole candidate for `DictionaryChecker`: it is
  reported plainly, with no role label, when the resolver is inconclusive or resolves a role
  its `Pos` allows (a `Any` sense is never excluded). It is not reported when the resolver
  confidently resolves a role that the sense's `Pos` excludes, nor when the resolver is
  inconclusive and the entry is self-referential (a sense lists the term itself as an
  alternative). A multi-sense term whose resolution is inconclusive is reported as one
  ambiguous diagnostic listing every sense.

**EmbeddedResourceName**: `const string` - manifest-resource name of the embedded default
dictionary file.

**_entries**: `Dictionary<string, DictionaryEntry>` - effective merged entries keyed
case-insensitively by term.

**Entries**: `IReadOnlyCollection<DictionaryEntry>` - exposes the merged entry values.

**DictionarySenseYaml**: internal YAML binding class used both while parsing dictionary files
(embedded and project) and by `LintConfig.DictionaryConfig.Disallow` for inline entries - a
single shared binding type for the per-term sense-list schema.

#### Key Methods

**Load**: Produces the effective merged dictionary for one lint run.

- *Parameters*: `LintConfig config` - effective lint configuration; `string configDirectory`
  - base directory for resolving a relative `dictionary.file` path. `Load` resolves the path
  with `FsPath.Resolve(Path.GetFullPath(configDirectory), file)` of FileScope: a relative path
  resolves against the base directory (`Path.GetFullPath` reads the working directory only when
  `configDirectory` is itself relative), and an absolute or
  UNC path is used as written (normalized).
- *Returns*: `LintDictionary` - merged dictionary ready for lookups.
- *Preconditions*: Both arguments are non-null.
- *Postconditions*: Merge order is embedded dictionary (unless disabled), project dictionary
  file, inline `disallow`, then removal of every term listed in `allow` or `ignore`. Each
  layer performs a full per-term sense-list replacement rather than a per-sense merge. An
  optional third argument supplies the deprecated terms from `LintGlossary`; they are applied
  after the inline `disallow` layer as single `Any`-sense entries whose alternative is the `use`
  value and whose note is `Used in: {where}`, and they are removed again by `allow` or `ignore`.
  The removed `allow`/`ignore` spellings are retained (`IsAllowedSpelling`) so an allowed
  inflected spelling is not flagged as a generated form of another term, and
  `MatchWordForms` carries the `dictionary.match-word-forms` setting (default `true`).
**TryGetSource**: Returns the label of the layer that supplied an effective term (the embedded
dictionary, the dictionary file path, the configuration `disallow` list, or the deprecated file
path). `LintGlossary.ValidateAgainst` uses it to name the conflicting source.

**TryGetEntry**: Attempts an exact case-insensitive lookup by term.

- *Parameters*: `string term` - candidate term; `out DictionaryEntry? entry` - result slot.
- *Returns*: `bool` - `true` when the term exists in `_entries`.
- *Preconditions*: `term` is not null.
- *Postconditions*: `entry` is populated only when a matching term exists.

**LoadEmbeddedDictionary**: Reads the embedded manifest resource and parses it.

- *Parameters*: None.
- *Returns*: `IEnumerable<DictionaryEntry>` - parsed embedded entries.
- *Postconditions*: Throws if the resource is missing because that indicates a packaging
  defect rather than user input.

**LoadDictionaryFile**: Reads a project-supplied dictionary file from disk and parses it.

- *Parameters*: `string path` - resolved file path.
- *Returns*: `IEnumerable<DictionaryEntry>` - parsed project entries.
- *Postconditions*: The file must exist and conform to the dictionary YAML schema.

**ParseDictionaryYaml**: Converts raw YAML text into `DictionaryEntry` records.

- *Parameters*: `string yaml` - raw YAML content; `string source` - source description for
  error reporting.
- *Returns*: `List<DictionaryEntry>` - parsed entries in source declaration order.

**ConvertSenses**: Converts raw YAML-bound senses into immutable `DictionarySense` records.

- *Parameters*: `List<DictionarySenseYaml>? raw` - bound YAML sense list.
- *Returns*: `IReadOnlyList<DictionarySense>` - immutable converted senses, or an empty list
  when no senses were supplied.

#### Error Handling

`Load` throws `InvalidOperationException` when the embedded manifest resource is missing,
when a configured project dictionary file does not exist, when the dictionary file path is not
valid (FileScope throws a `PathException`, which `Load` reports as an `InvalidOperationException`
that names the path), or when YamlDotNet cannot parse a
dictionary source. `TryGetEntry` delegates to the underlying dictionary and propagates
`ArgumentNullException` for a null key. The class performs file and resource I/O only during
loading; once constructed, lookups are in-memory only.

#### Dependencies

- **LintConfig** - supplies `DictionaryConfig` settings.
- **YamlDotNet** - deserializes the dictionary YAML schema.
- **FileScope** (OTS) - `FsPath.Resolve` resolves the project dictionary file path; see *FileScope*.
- **.NET BCL** - uses `File`, `Path`, `StreamReader`, and assembly manifest-resource APIs.
- **DictionaryChecker** - consumes the merged entries during lint evaluation.

#### Callers

- **Linter** - loads the effective dictionary once per lint run.
- **DictionaryChecker** - consumes `Entries` and `TryGetEntry` semantics while matching
  disallowed terms.
