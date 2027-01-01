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

**PartOfSpeech**: public enum of grammatical roles a sense applies to - `Any`, `Noun`, `Verb`,
`Adjective`, `Adverb`, and `Determiner`. `Determiner` is a result of the resolver only; a dictionary or
configuration sense that uses it is rejected. The enum has the same name as the `DemaConsulting.PartOfSpeech`
namespace of the OTS package, which the public namespace documentation notes.

**DictionarySense**: public immutable record describing one grammatical sense of a term. It is the
element type of `DictionaryConfig.Disallow`.

- `Pos`: `PartOfSpeech` - grammatical role this sense applies to.
- `Alternatives`: `IReadOnlyList<string>` - suggested replacements for this sense.
- `Note`: `string?` - optional rationale.

`LintDictionary` and `DictionaryEntry` are internal; only the two types above are part of the public
API of the library.

**DictionaryEntry**: internal immutable record describing one disallowed term.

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

**DictionarySenseYaml**: internal YAML binding class, declared in `LintConfigYaml.cs`, used while
parsing dictionary files (embedded and project). `ParseDictionaryYaml` maps it to `DictionarySense`
values. Inline `dictionary.disallow` entries of a configuration are bound by the configuration
loader straight into `DictionarySense` values, and `ConvertSenses` validates both.

#### Key Methods

**Load**: Produces the effective merged dictionary for one lint run.

- *Parameters*: `LintConfig config` - effective lint configuration; `string configDirectory`
  - base directory for resolving a relative `dictionary.file` path; `Scope? scope` - the scope that
  reads the dictionary file, or `null` for a trusted scope at `configDirectory` that lasts for the call.
  `Load` resolves the path
  with `FsPath.Resolve(Path.GetFullPath(configDirectory), file)` of FileScope: a relative path
  resolves against the base directory (`Path.GetFullPath` reads the working directory only when
  `configDirectory` is itself relative), and an absolute or
  UNC path is used as written (normalized). The resolved, fully qualified path is what the scope
  judges, so a scope with another base folder still decides on the right file.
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

**LoadDictionaryFile**: Reads a project-supplied dictionary file through a scope and parses it.

- *Parameters*: `string path` - resolved, fully qualified file path; the path as configured, for messages;
  the configuration directory; the scope or `null`.
- *Returns*: `IEnumerable<DictionaryEntry>` - parsed project entries.
- *Postconditions*: `Scope.FileExists` decides that the file exists (a folder or a missing file gives
  `Dictionary file '...' was not found.`), and `Scope.ReadAllText` reads it, so no read bypasses the scope.
  A path that a contained scope refuses (outside the roots, through a link, or a hard link) is a
  `LintConfigurationException` (`Dictionary file '<configured>' ('<path>') is refused: ...`). The file must
  conform to the dictionary YAML schema.

**ParseDictionaryYaml**: Converts raw YAML text into `DictionaryEntry` records.

- *Parameters*: `string yaml` - raw YAML content; `string source` - source description for
  error reporting.
- *Returns*: `List<DictionaryEntry>` - parsed entries in source declaration order.

**ConvertSenses**: Validates senses and converts them into independent `DictionarySense` records.

- *Parameters*: `IList<DictionarySense>? raw` - the senses of a dictionary source or of the
  configuration.
- *Returns*: `IReadOnlyList<DictionarySense>` - independent converted senses, or an empty list
  when no senses were supplied.
- *Postconditions*: A sense that uses `PartOfSpeech.Determiner` raises a
  `LintConfigurationException`.

#### Error Handling

`Load` throws `LintConfigurationException` when the embedded manifest resource is missing,
when a configured project dictionary file does not exist, when the dictionary file path is not
valid (FileScope throws a `PathException`, which `Load` reports as a `LintConfigurationException`
that names the path), when a sense uses the resolver-only part of speech `Determiner`, or when
the YAML of a dictionary source cannot be read. `TryGetEntry` delegates to the underlying dictionary and
propagates `ArgumentNullException` for a null key. The class performs file and resource I/O only during
loading; once constructed, lookups are in-memory only and the dictionary is immutable, so one instance
can serve several threads.

#### Dependencies

- **LintConfig** - supplies `DictionaryConfig` settings.
- **LintConfigurationException** - the exception type for every load problem.
- **YamlLoader** - reads the dictionary YAML schema.
- **FileScope** (OTS) - `FsPath.Resolve` resolves the project dictionary file path, and `Scope.FileExists` and
  `Scope.ReadAllText` read it; see *FileScope*.
- **.NET BCL** - uses `Path`, `StreamReader`, and assembly manifest-resource APIs.
- **DictionaryChecker** - consumes the merged entries during lint evaluation.

#### Callers

- **Linter** - loads the effective dictionary once, when a linter is created, and shares it between
  all lint calls.
- **DictionaryChecker** - consumes `Entries` and `TryGetEntry` semantics while matching
  disallowed terms.
