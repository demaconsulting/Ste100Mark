### LintGlossary

![Linting Structure](LintingView.svg)

#### Purpose

`LintGlossary` loads the project glossary: approved terms with a part of speech, and deprecated
terms with a replacement. It reads them from the configuration file and from glossary files,
merges and validates them, and builds the `DemaConsulting.PartOfSpeech` `Glossary` that the
`PartOfSpeechResolver` passes to the tagger. The entry format is shared with DictionaryMark, so
one file can serve both tools.

#### Data Model

**GlossaryTerm**: immutable record of one approved term: `Term`, `Definition`, `Pos` (a set of
universal part-of-speech tags), `Variants`, `Visible`, and `Source` (the file path or the
configuration file).

**DeprecatedTerm**: immutable record of one deprecated term: `Term`, `Use` (the replacement),
`Where` (optional context), and `Source`.

**Entry shape**: an approved entry is a string (the definition, noun by default) or an object with
the keys `definition`, `pos`, `variants`, and `visible`. The `definition` is required and must not
be empty or only white space, whatever the value of `visible`; a missing or empty definition is an
error that names the term and the source file. `pos` is one value or a list of `noun`,
`verb`, `adjective`, `adverb`, and `proper-noun`. A deprecated entry is an object with a required
`use` and an optional `where`. An unknown key is an error. A host that builds its configuration in
code supplies the same data as public `GlossaryEntry` objects (`Definition`, `PartsOfSpeech` with the
`GlossaryPartOfSpeech` values, `Variants`, and `Visible`), and the loader applies the same checks to
them, so both routes give the same messages.

**Sources**: `dictionary.glossary` (inline approved entries, the `DictionaryConfig.Glossary`
dictionary), `dictionary.glossary-file` and `dictionary.deprecated-file` (a path or glob, or a list
of them, the `GlossaryFiles` and `DeprecatedFiles` lists), and `dictionary.glossary-mode`
(`hard` by default, or `soft`). `LintGlossary`, `GlossaryTerm`, and `DeprecatedTerm` are internal.

#### Key Methods

**Load**: `Load(LintConfig, string? configPath, Scope configScope, string? configDirectory = null)` reads inline and
file entries and returns a `LintGlossary`. `configScope` is the FileScope scope through which every glossary and
deprecated-terms file is read: by default a trusted scope whose base folder is
the configuration directory of the linter (the folder of the configuration file, the base directory
that the caller gave, or the working directory), created by the `Linter` constructor, or the scope in
the `LinterOptions` of the caller, which can be contained. `configDirectory` is the folder that anchors relative
paths and defaults to `configScope.BaseDirectory`. A shape error
in the glossary keys that the YAML loader kept (`DictionaryConfig.DeferredError`) is raised here, so
it matters only when the dictionary check is enabled. `configPath` labels the inline entries in
messages (`the configuration` when the configuration was built in code).

- *Path rules*: `${VAR}` references are expanded first (an undefined variable is an error); when the
  scope is contained (`Scope.IsContained`), a reference is refused instead, with an error that names the
  variable and the path, because the environment is not part of the configuration that a reviewer read
  (the rule of the FileScope command-line contract for the contained modes). A path is anchored at `configDirectory`
  with `FsPath.Resolve` when that folder differs from the base folder of the scope, and is left as written
  otherwise, so the default behavior does not change; a glob is parsed with `GlobPattern.Parse` on the text as
  written first, so a `..` after a wildcard is still refused. A
  value that has a wildcard (the test is `GlobPattern.HasWildcard`, so the `?` of an
  extended-length `\\?\` prefix is not a wildcard) is a glob that `Linter.ResolvePatterns`
  resolves through `configScope`, with the glob syntax of FileScope: `*`, `**`, `?`, `[...]`,
  and names compared ignoring case. Any other value is a literal path: a relative path against the
  configuration directory, and an absolute or UNC path as
  written. A malformed value is an error that names the path (`<kind> path '<value>' is not
  valid: ...`). A pattern that matches nothing, a missing file, and an unreachable directory are
  errors with distinct messages. The literal check asks `Scope.FileExists`; when the answer is
  no, `Scope.FolderExists` on the folder tells a missing file (`was not found`) from an unreachable
  folder (`is unreachable (directory ... does not exist or cannot be accessed)`), and an `IOException` or
  `UnauthorizedAccessException` (a file that another process holds open exclusively) is
  `is unreachable: ...`. A path that the scope refuses (outside the roots, through a link, or a hard link,
  for a literal path, a glob, or a file that a glob matched) is a `LintConfigurationException` that names the path
  (`<kind> '<configured>' ('<full path>') is refused: ...`). A name that is not valid, or longer than 255
  characters, is refused in every scope.
- *Merge rules*: terms compare case-insensitively after whitespace normalization. Identical
  duplicates collapse into one. A term whose fields differ between two sources, a term that is
  both approved (or a variant of an approved term) and deprecated, and a deprecated term that is
  defined twice with different values are errors. The message lists every conflict in an order
  that does not depend on the file order, naming the term and the sources.

**ValidateAgainst**: checks that no approved term or variant is an effective dictionary entry,
so a glossary never silently overrides the dictionary. The error names the term and the
dictionary source. A term that `allow` or `ignore` removed is not a conflict.

**GetAllowedTerms**: the approved terms and variants, which `DictionaryChecker` treats as allowed
by whole-term or variant equality.

**GetAllowedPhrases**: the multi-word approved terms and variants, including entries with
`visible: false`. `Linter` builds a `PhraseIndex` from them once, when it is created, so each is an implicit
allow-in-phrase entry: a dictionary hit entirely inside it is not reported, while the same word
elsewhere is. Single-word entries are left out because `GetAllowedTerms` already exempts them.

**Tagging**: the package `Glossary` built from the approved terms (each entry of the package
glossary receives the real definition) with the configured mode. The
package rejects duplicate token sequences and variants with a different token count; the error is
re-thrown with the term name. A term with `visible: false` is still tagged and allowed.

#### Error Handling

Every problem raises `LintConfigurationException` with a message that names the file, the term, or
the pattern. The `Linter` constructor lets it propagate, so the host sees it when it creates the linter,
and it does not fail a later lint call. A glossary is not loaded when `dictionary.enabled` is false.

#### Dependencies

- **LintConfig** (`DictionaryConfig`) - the configuration values.
- **LintConfigurationException** - the exception type for every glossary problem.
- **LintDictionary** - the effective dictionary for conflict checks.
- **YamlLoader** - reads glossary files.
- **FileScope** (OTS) - resolves globs and literal paths and reads the files through the scope; see *FileScope*.
- **PartOfSpeech** (OTS) - the `Glossary` type.

#### Callers

- **Linter** - loads the glossary once, when a linter is created.
- **LintConfig** - uses `ParseGlossaryEntry` to turn the inline glossary keys of the YAML into
  `GlossaryEntry` objects.
