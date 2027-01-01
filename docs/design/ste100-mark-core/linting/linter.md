### Linter

![Linting Structure](LintingView.svg)

#### Purpose

`Linter` is the public entry point of the library and the orchestrator of the `Linting` subsystem.
Its single responsibility is to run the end-to-end lint workflow for one configuration: a host
creates a `Linter` once and then lints Markdown strings and files with it as often as it needs. The
linter reads no command line and writes no output. Each call returns a `LintResult`, and the host
decides how to report it and what exit status to give. `Linter` is a public, sealed class and is part
of the public API of the library; so are the `LinterOptions`, `LintResult`, and `LintOutcome` types
that this unit declares, in `Linter.cs`, `LinterOptions.cs`, and `LintResult.cs`.

#### Data Model

**DefaultDisplayPath**: `const string` - `document.md`, the name of a string that is linted without a
display path.

**MaxCachedPhraseIndexes**: `const int` - 64, the largest number of distinct explicit allowed-phrase
sets whose index the linter keeps.

**Instance state**: every field is `readonly` and is set by the constructor, except the contents of
the phrase-index cache.

- `_config`: `LintConfig` - the private deep copy of the configuration with every profile glob
  compiled.
- `_options`: `LinterOptions` - the private copy of the options. It holds the scope of the caller by
  reference.
- `_glossary`: `LintGlossary?` and `_dictionary`: `LintDictionary?` - the project glossary and the
  merged dictionary, both `null` when `dictionary.enabled` is `false`.
- `_resolver`: `IPartOfSpeechResolver` - the shared resolver, or a resolver built with the tagger
  glossary when the glossary has tagging entries.
- `_glossaryPhrases`: `PhraseIndex?` - the index of the multi-word approved glossary terms, or
  `null` when there are none.
- `_phraseIndexes`: `ConcurrentDictionary<string, PhraseIndex?>` - the cache of the indexes of the
  explicit `allow-in-phrase` sets, keyed by the contributing profiles.

**LinterOptions**: `public sealed class` with init-only properties, so an instance is immutable.

- `ConfigDirectory`: `string?` - the folder against which relative dictionary, glossary, and
  deprecated-term paths resolve; `null` means the current directory when the linter is created. The
  factory methods set it and replace any value that the caller gave.
- `Scope`: `DemaConsulting.FileScope.Scope?` - default `null`; the scope through which the linter reads
  every file. `null` means a trusted scope that the linter creates for each call and disposes at the
  end, which reads any path as earlier versions did. A contained scope confines the configuration
  file, the dictionary, glossary, and deprecated-term files, the files that the patterns select, and
  the documents. The caller owns the scope: the linter never disposes it, keeps the same instance in
  the copy that `Options` returns, and raises `ObjectDisposedException` when it is used after the
  caller disposed the scope. An explicit scope that is passed to a file method wins for that call.
- `Strict`: `bool` - default `false`; warn-severity findings fail the run.
- `AllowEmptySelection`: `bool` - default `false`; an empty file selection is accepted.
- `DetailedFindings`: `bool` - default `false`; dictionary findings carry `Diagnostic.Detail`.
- `ContextLines`: `int` - default `DefaultContextLines` (2); the setter accepts 0 to
  `MaxContextLines` (10) and throws `ArgumentOutOfRangeException` for any other value.

These settings are options and not part of `LintConfig`, because they are not keys of the YAML file.

**LintResult**: `public sealed class`, created only by `Linter`, with read-only members. The
constructor copies the lists it receives into read-only snapshots, so no caller can change a result.

- `Diagnostics`: `IReadOnlyList<Diagnostic>` - the findings, in the order the files were checked and,
  within a file, the structural findings followed by the dictionary findings.
- `Files`: `IReadOnlyList<string>` - the display paths of the checked files, with `/`, in evaluated
  order.
- `ErrorCount` and `WarningCount`: `int` - the number of findings of each severity, derived from
  `Diagnostics`.
- `NoFilesMatched`: `bool` - `true` only when no file was checked and `AllowEmptySelection` is
  `false`; it is the `noFilesMatched` field of the JSON reports.
- `Strict` and `ContextLines`: copies of the options that the reports need.
- `Outcome`: `LintOutcome` - `NoFilesMatched` when `NoFilesMatched` is `true`; otherwise `Failed`
  when `ErrorCount` is above 0 or, with `Strict`, `WarningCount` is above 0; otherwise `Success`.
- `IsSuccess`: `bool` - `Outcome` is `Success`.

**LintOutcome**: `public enum` - `Success` (0), `Failed` (1), and `NoFilesMatched` (2). The values
equal the exit codes of the command-line tool, so a host can reproduce them with a cast.

#### Key Methods

**Linter(LintConfig config, LinterOptions? options = null)**: Creates a linter.

- *Parameters*: `config` - the configuration, copied; `options` - the run options, or `null` for the
  defaults, copied.
- *Preconditions*: `config` is not null.
- *Postconditions*: The linter is fully built and immutable. The configuration is copied with
  `LintConfig.Snapshot`, which compiles every profile glob. When the dictionary check is enabled,
  `LintGlossary.Load` reads the inline and file glossary and the deprecated terms through the scope of
  the options (or a trusted FileScope scope at the configuration directory when the options have none),
  `LintDictionary.Load` builds the effective dictionary with the deprecated terms and reads the
  dictionary file through the same scope, and `LintGlossary.ValidateAgainst` rejects an approved term
  that is also a dictionary entry. Relative paths always resolve against the configuration directory:
  when the scope has another base folder, the paths are anchored in the text before the scope judges them
  (see *LintGlossary*). When the glossary has tagging entries, a `PartOfSpeechResolver` is created with
  the tagger glossary; the multi-word glossary terms are indexed once in a `PhraseIndex`. When the
  dictionary check is disabled, the glossary is not loaded.

`Linter()` is the same as `new Linter(new LintConfig())`. The `Options` property returns the
effective copy of the options.

**FromConfigFile**: Creates a linter from a configuration file.

- *Parameters*: `string path`, `LinterOptions? options`.
- *Returns*: `Linter`.
- *Postconditions*: The file is loaded with `LintConfig.FromFile(scope, path)` through the scope of
  the options, or through a trusted scope at the working directory when the options have none; a
  relative path is relative to the base folder of that scope. The `ConfigDirectory` of the options
  becomes the folder of the file.

**FromDirectory**: Creates a linter from the default configuration file of a folder.

- *Parameters*: `string directory`, `LinterOptions? options`.
- *Returns*: `Linter`.
- *Postconditions*: `.ste100mark.yaml` is loaded from `directory` when it exists, and the built-in
  defaults apply otherwise. The existence check and the load go through the scope of the options, so a
  folder or a configuration file outside the roots of a contained scope, and a hard-linked file, raise a
  `LintConfigurationException` that names the path. Only that folder is searched, never its parents,
  which is the discovery rule of the tool. The `ConfigDirectory` of the options becomes `directory`.

**FromYaml**: Creates a linter from YAML text.

- *Parameters*: `string yaml`, `string baseDirectory`, `LinterOptions? options`.
- *Returns*: `Linter`.
- *Postconditions*: The text is loaded with `LintConfig.FromYaml`, and the `ConfigDirectory` of the
  options becomes `baseDirectory`, so the relative paths in the text resolve against it.

**Lint**: Lints one Markdown string.

- *Parameters*: `string markdown` - the text; `string? displayPath` - the name of the document.
- *Returns*: `LintResult`.
- *Preconditions*: `markdown` is not null. `displayPath` is null or not empty.
- *Postconditions*: The path, with `\` changed to `/`, names the document in every finding and is the
  path that the profile globs see. A string that is linted without a path is `document.md`. The
  result lists the one display path, so `NoFilesMatched` is `false`.

**LintFiles(patterns, baseDirectory, cancellationToken)**: Lints the files that glob patterns select.

- *Parameters*: `IEnumerable<string> patterns` - the ordered patterns; `string? baseDirectory` -
  the anchor of relative patterns, the current directory when `null`; `CancellationToken`.
- *Returns*: `LintResult`.
- *Preconditions*: `patterns` has at least one pattern, and no pattern is empty.
- *Postconditions*: The patterns replace the configured `include` and `exclude` lists for the call.
  The files are selected and read through the scope of the options when it is set, and then
  `baseDirectory` must be `null` or name the base folder of that scope, or an `ArgumentException` is
  raised, because a scope cannot be re-based and ignoring the argument would change the display paths
  and the profile matching. Without a scope in the options, a trusted FileScope scope at the base
  directory selects the files and reads them with `Scope.ReadAllText`.

**LintFiles(scope, patterns, cancellationToken)**: The same, through a scope of the caller.

- *Parameters*: `Scope scope` - the scope that anchors the patterns at `Scope.BaseDirectory`,
  selects the files, and reads them; the linter does not dispose it.
- *Postconditions*: A contained scope refuses a pattern or a file outside its folder. This scope is
  used for the call instead of the scope in the options, so a host can read the documents that it names
  itself through a trusted scope while the files of the configuration stay confined.

**LintConfiguredFiles(baseDirectory, cancellationToken)** and **LintConfiguredFiles(scope,
cancellationToken)**: Lint the files that the configuration selects, with the same two access
routes as `LintFiles`.

- *Postconditions*: The pattern list is built by `BuildConfiguredPatterns`. The scope rule of `LintFiles` applies: the
  scope of the options is used when it is set (with the same `baseDirectory` rule), and an explicit scope wins. The
  patterns are relative to the configuration folder when the scope is one of the caller (the scope of the options, or an
  explicit scope) and no `baseDirectory` is given: when `LinterOptions.ConfigDirectory` is set and is not the base
  folder of the scope, each entry is anchored in the text with `FsPath.Resolve` before the scope judges it, in the same
  way as the glossary and dictionary paths (see *LintGlossary*), and the scope alone decides whether the resulting path
  is allowed. A `baseDirectory` that the caller gives (which must be the base folder of the scope in the options)
  anchors the patterns and the configuration folder is not used. Without a scope in the options, the trusted scope for
  `baseDirectory` anchors the patterns, as before. The display paths and the profile globs stay relative to
  `Scope.BaseDirectory`. The display paths and the profile globs stay relative to `Scope.BaseDirectory`.

**BuildConfiguredPatterns**: Builds the ordered pattern list from the configuration.

- *Parameters*: `Scope scope` - the scope that selects the files; `bool anchorAtConfigDirectory` - false when the
  caller gave a base directory, or the scope was created for the base directory of the call.
- *Returns*: `List<string>` - the `include` patterns in order (`**/*.md` when there are none),
  followed by each `exclude` pattern written as `!` plus the pattern, each entry anchored at the configuration
  directory when the rule above applies (a leading `!` of an include stays in front). The exclusions come last, so an
  exclusion always wins over every include. An `include` entry may itself start with `!` and keeps
  its place in the order. An `exclude` entry that starts with `!` is rejected with a
  `LintConfigurationException`, because it would exclude a name that starts with `!` and so exclude
  nothing.

**ResolvePatterns**: Resolves an ordered list of glob patterns (including plain literal file paths,
which are patterns with no wildcard character) to matched absolute file paths.

- *Parameters*: `IReadOnlyList<string> patterns` - ordered glob patterns; `Scope scope` - the scope
  that anchors relative patterns.
- *Returns*: `List<string>` - matched absolute file paths, de-duplicated and in the order of the
  scope (ordinal on the forward-slash path relative to the base directory).
- *Postconditions*: A missing root or folder contributes no match and is not an error. The method is
  `internal static`, and `LintGlossary` also calls it for its glob values.

`ResolvePatterns` calls `Scope.Glob(PatternList.Of(patterns))`. It maps a `PathException` (a malformed
pattern, or a root-relative or drive-relative form) to a `LintConfigurationException` with the text
`Invalid file pattern: ` and the message of the library, which names the pattern. It also fails with
`Cannot select files: ` and the message of the diagnostic when the result has a diagnostic of the kind
`Unreadable` (a folder or share that exists but cannot be read) or `Refused`, so a run never checks
fewer files than selected without saying so. It ignores the diagnostics that describe a normal outcome
(no match, a missing literal, a link that was not entered, a folder skipped as already visited, and a
depth limit).

The glob syntax is the one of FileScope (see *FileScope*): `*`, `**`, `?`, and `[...]` classes, names
compared ignoring case from the first wildcard on, dot files and dot folders matched like any other,
files selected and never folders (so `docs/` selects nothing and `docs/**` selects the files), and a
link to a folder entered only when the pattern names it. Rooted patterns (a drive letter, a UNC path,
an extended-length path, or a POSIX absolute path) are matched lexically: their spelling follows the
pattern and no symbolic link alias of the base directory is resolved.

**LintSelection**: Selects the files, lints each one, and builds the result.

- *Parameters*: the scope, the ordered patterns, and the cancellation token.
- *Returns*: `LintResult`.
- *Postconditions*: The token is checked before the selection and before each file. `ReadFile` reads
  every selected file with `Scope.ReadAllText`, so no read bypasses the scope, and maps a `PathException`
  or a `PathAccessException` to a `LintConfigurationException` that names the file. The display path
  of a file is its path relative to `Scope.BaseDirectory`, written with `/`; the profile globs see
  that path. A selection with no file gives a result whose `NoFilesMatched` is `true` unless the
  options accept an empty selection, and then no rule is evaluated. Without that rule, an empty
  selection would look like a clean pass to a host that inspects only the outcome, so a mistyped glob
  could pass a CI job that checked nothing.

**LintDocument**: Runs the structural and dictionary checks over one document.

- *Parameters*: the display path, the Markdown text, and the list that receives the findings.
- *Postconditions*: The linter resolves the mode, rules, allowed terms, and allowed phrases for the
  display path through `LintConfig.ResolveMode`, `ResolveRules`, `ResolveAllowedTerms`, and
  `ResolveAllowedPhrases`, extracts the prose with `MarkdownProseExtractor`, and evaluates
  `StructuralRules` and, when the dictionary is loaded, `DictionaryChecker`. The allowed terms passed
  to `DictionaryChecker` are the union of the configured allowed terms and the glossary allowed terms,
  and the glossary phrases are passed as a separate `PhraseIndex`. With `DetailedFindings`, the checker
  collects evidence, `FindingDetail.Build` turns it into the public detail with the context lines of
  the options, and the evidence is dropped from the finding so that the result does not keep the prose
  segments alive.

**ResolvePhraseIndex**: Returns the index of the explicit allowed phrases that apply to a file.

- *Postconditions*: The index is built once for each distinct set of contributing sources (the global
  list plus each matching profile that carries `allow-in-phrase` entries, identified by
  `LintConfig.ResolveAllowedPhraseKey`) and reused for every file with the same key. At most 64 sets
  are cached, so memory stays bounded: lookups are lock-free, and the admission of a new set is
  serialized, so concurrent runs never exceed the bound. One file never sees the phrases of another
  profile.

#### Error Handling

Every problem that the user can correct raises `LintConfigurationException`: a configuration, a dictionary, a glossary,
or a deprecated-term file that is missing, malformed, or inconsistent; an invalid profile glob; a malformed file
pattern; a path that a scope refuses (outside the roots, through a link, or a hard link, including a `${VAR}` reference
in a glossary path under a contained scope); a part of the tree that cannot be read; an `exclude` entry that starts with
`!`; and a base directory that is not valid for a scope. The configuration problems surface when the linter is created.
The file problems surface in the file methods. A null argument raises `ArgumentNullException`, an empty or white-space
path, folder, base directory, display path, or pattern raises `ArgumentException`, and so does a base directory that
differs from the base folder of the scope in the options. A context-line count outside its range raises
`ArgumentOutOfRangeException` when `LinterOptions` is created. A canceled token raises `OperationCanceledException`, and
a linted file that cannot be read raises `IOException` or `UnauthorizedAccessException`; those exceptions pass through
unchanged. `Linter` catches no exception to hide it and sets no exit status: a host that wants the behavior of the tool
catches `LintConfigurationException`, reports its message, and fails.

#### Dependencies

- **LintConfig** - supplies the configuration copy and resolves per-file mode, rules, and allowed
  terms.
- **LintConfigurationException** - the exception type for every user-correctable problem.
- **LintDictionary** - builds the effective dictionary, including the deprecated terms.
- **LintGlossary** - loads the project glossary and deprecated terms and builds the tagger glossary.
- **PhraseIndex** - indexes the glossary's multi-word terms and each distinct set of configured
  `allow-in-phrase` entries for the dictionary check.
- **PartOfSpeechResolver** - created with the tagger glossary when a glossary is configured.
- **MarkdownProseExtractor** - extracts prose segments from each Markdown document.
- **StructuralRules** and **DictionaryChecker** - produce the diagnostics.
- **FindingDetail** - builds the detail of a dictionary finding when detailed findings are requested.
- **Diagnostic** and **Severity** - the finding records that the result holds and counts.
- **FileScope** (OTS) - selects the files of a pattern list, resolves paths, and reads every file
  through a scope, trusted or contained; see *FileScope*.
- **.NET BCL** - strings, collections, and the path helpers; no file is read with the file system
  of the platform directly.

#### Callers

- **Program** (Ste100Mark) - the tool logic creates a `Linter` from its options, calls `LintFiles`
  or `LintConfiguredFiles`, writes the report with `DiagnosticReporter`, and maps `LintResult.Outcome`
  to the exit code.
- **Library hosts** - any .NET application that references the library package.
- **LintRunHost** (tests) - the test host that emulates the command-line loop over this public API.
