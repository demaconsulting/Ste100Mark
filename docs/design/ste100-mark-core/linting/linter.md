### Linter

![Linting Structure](LintingView.svg)

#### Purpose

`Linter` is the subsystem orchestrator and sole entry point. Its single responsibility
is to run the end-to-end lint workflow for one invocation of the host. The run inputs and the
output channels come from the host through the `ILintRunContext` interface, which `ILintRunContext.cs`
declares as part of this unit.

#### Data Model

**DefaultIncludePattern**: `const string` - `**/*.md`, used when neither positional globs nor
configured include patterns are available.

`Linter` holds no mutable instance state; all run-specific data lives in local variables
inside `RunCore`.

**ILintRunContext**: `internal interface` - the contract of the host. It has the read-only run
inputs `Globs` (`IReadOnlyList<string>`), `ConfigFile` (`string?`), `Format` (`OutputFormat`),
`ContextLines` (`int`), `Strict` (`bool`), and `AllowEmpty` (`bool`), and the methods `WriteLine`,
`WriteError`, `WriteNoFilesMatchedError`, `MarkFailure`, and `MarkNoFilesMatched`. `WriteError`
and `MarkFailure` make the host fail the run, and `WriteNoFilesMatchedError` and
`MarkNoFilesMatched` make the host report the empty file selection. The interface is internal;
the command-line tool implements it in its `Context` class through `InternalsVisibleTo`.

#### Key Methods

**Run**: Public wrapper for one lint pass.

- *Parameters*: `ILintRunContext context` - run inputs and output channels of the host.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Either a full lint report has been written or an expected configuration/
  dictionary/file-pattern error has been reported through `context.WriteError`.

`Run` creates `Scope.Trusted()`, the FileScope scope for the working directory, and passes it to
`RunCore`. It is the one place that reads the working directory, so a later public entry point
that takes a scope from its caller needs no change to the steps of the run. `Run` delegates to
`RunCore` and catches `InvalidOperationException` so expected user-fixable configuration problems
become normal lint errors rather than top-level crashes.

**RunCore**: Private implementation of the lint pass.

- *Parameters*: `ILintRunContext context` - run inputs and output channels of the host;
  `Scope workingScope` - the scope for the working directory.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Files are resolved, diagnostics are reported, and the exit code is driven
  according to error and strict-mode semantics.

`RunCore` resolves the configuration path, loads `LintConfig`, creates a second trusted scope for
the folder of the configuration file (the working directory when no file is used), resolves
files, reads file contents, extracts prose, resolves each file's mode/rules/allowed-terms/
allowed-phrases via `LintConfig.ResolveMode`/`ResolveRules`/`ResolveAllowedTerms`/
`ResolveAllowedPhrases` (applying any matching `Profile` deltas), evaluates structural and
dictionary rules against that per-file configuration, and reports the aggregated diagnostics.
The relative path that the profile globs see is the path of the file relative to the working
directory, written with `/`.

Immediately before resolving files, when the dictionary is enabled, `RunCore` loads the project
glossary with `LintGlossary.Load`, then `LintDictionary` (passing the deprecated terms), and then
calls `LintGlossary.ValidateAgainst` so that an approved term that is also a dictionary entry is
reported as an error. When the glossary has tagging entries it creates a
`PartOfSpeechResolver` for the run with the tagger glossary; otherwise it uses the shared
resolver. The allowed terms passed to `DictionaryChecker` are the union of the configured allowed
terms and the glossary's allowed terms. The glossary's multi-word terms and variants
(`LintGlossary.GetAllowedPhrases`) are indexed once per run in a `PhraseIndex` that is passed to
`DictionaryChecker.Evaluate`, separate from each file's configured allowed phrases. Those
configured phrases are indexed once per distinct set of contributing sources (the global list plus
each matching profile that carries `allow-in-phrase` entries, identified by
`LintConfig.ResolveAllowedPhraseKey`) and the index is reused for every file with the same key;
at most 64 sets are cached, so memory stays bounded and one file never sees another profile's
phrases. A glossary or
dictionary load failure is reported as an
error and fails the run. When `dictionary.enabled` is false, the glossary is not loaded.

When `Format` is `JsonDetailed`, `RunCore` calls `DictionaryChecker.Evaluate` with detail
collection on and keeps a parallel list of `FindingDetail?` (one entry per diagnostic, `null`
for a rule without detail), built with `FindingDetail.Build` from the file's lines and
`ILintRunContext.ContextLines`, then passes it to `DiagnosticReporter.Report`. The two places that keep
stdout to one JSON document (the zero-files case and the configuration-error path) test
`Format.IsJson()`, so they treat both JSON formats alike.

Immediately after resolving files, `RunCore` computes
`noFilesMatched = files.Count == 0 && !context.AllowEmpty` and passes it to
`DiagnosticReporter.Report`. When `true`, it calls `context.MarkNoFilesMatched()` (JSON format)
or `context.WriteNoFilesMatchedError(...)` (text format) and returns early, before reaching the
diagnostics-derived `hasFailure` logic - which is a no-op in that branch anyway, since a
zero-file run produces zero diagnostics, but the explicit early return keeps the two failure
paths textually separate for reviewers. This distinguishes a misconfigured/empty file selection
(exit code 2, `noFilesMatched: true`) from a genuine clean pass, unless `--allow-empty` opts the
invocation out of that treatment.

**ResolveConfigPath**: Chooses the configuration file path.

- *Parameters*: `string? configFileArgument` - explicit `--config` value, or `null`.
- *Returns*: `string?` - explicit path unchanged, `.ste100mark.yaml` when present in the
  current directory, or `null` to signal built-in defaults.

**ResolveFiles**: Computes the Markdown file set for the run.

- *Parameters*: `IReadOnlyList<string> globs` - positional globs; `LintConfig config` -
  effective configuration; `Scope scope` - the scope for the working directory.
- *Returns*: `List<string>` - absolute file paths in the deterministic order of the scope
  (ordinal on the forward-slash path relative to the working directory).
- *Preconditions*: `config` is not null.
- *Postconditions*: Positional globs fully replace configured include/exclude patterns for the
  invocation.

`ResolveFiles` builds one ordered pattern list and passes it to `ResolvePatterns`:

- With positional globs, the list is the globs exactly as written. A glob that starts with `!`
  excludes the files it matches, the last matching glob wins, and a later glob can restore a file.
- Without positional globs, the list is the configured `include` patterns in order (`**/*.md`
  when there are none), followed by each configured `exclude` pattern written as `!` plus the
  pattern. The exclusions come last, so an exclusion always wins over every include. An `include`
  entry may itself start with `!`; it keeps its place in the order. An `exclude` entry that starts
  with `!` is rejected with an `InvalidOperationException`, because it would exclude a name that
  starts with `!` and so exclude nothing.
- A list that has only exclusions selects no file, and the run then reports that no files matched.

Because the patterns share one list and one base, an absolute include with a relative exclude
works, and an excluded folder is not walked.

**ResolvePatterns**: Resolves an ordered list of glob patterns (including plain literal file
paths, which are simply patterns with no wildcard characters) to matched absolute file paths.

- *Parameters*: `IReadOnlyList<string> patterns` - ordered glob patterns (or plain literal file
  paths); `Scope scope` - the scope that anchors relative patterns.
- *Returns*: `List<string>` - matched absolute file paths, de-duplicated and in the order of
  the scope.
- *Postconditions*: A missing root or folder contributes no match and is not an error.

`ResolvePatterns` calls `Scope.Glob(PatternList.Of(patterns))`. It maps a `PathException`
(a malformed pattern, or a root-relative or drive-relative form) to an `InvalidOperationException`
with the text `Invalid file pattern: ` and the message of the library, which names the pattern. It
also fails with `Cannot select files: ` and the message of the diagnostic when the result has a
diagnostic of the kind `Unreadable` (a folder or share that exists but cannot be read) or `Refused`,
so a run never checks fewer files than selected without saying so. It ignores the diagnostics that
describe a normal outcome (no match, a missing literal, a link that was not entered, a folder
skipped as already visited, and a depth limit). `LintGlossary` also calls it for its glob values.

The glob syntax is the one of FileScope (see *FileScope*): `*`, `**`, `?`, and `[...]` classes,
names compared ignoring case from the first wildcard on, dot files and dot folders matched like any
other, files selected and never folders (so `docs/` selects nothing and `docs/**` selects the
files), and a link to a folder entered only when the pattern names it. Rooted patterns (a drive
letter, a UNC path, an extended-length path, or a POSIX absolute path) are matched lexically: their
spelling follows the pattern and no symbolic link alias of the working directory is resolved.

#### Error Handling

`Run` propagates `ArgumentNullException` for a null context. It catches
`InvalidOperationException` from configuration, dictionary, or file-pattern handling (a malformed
pattern, an unreadable location, or an exclude entry that starts with `!`) and reports the message
through `ILintRunContext.WriteError`. Other exceptions are not caught and propagate to the host
as unexpected failures; the command-line tool handles them in `Program.Main`.

#### Dependencies

- **ILintRunContext** and **OutputFormat** - provide the run inputs and output channels of the host.
- **LintConfig** - loads configuration and resolves per-file mode, rules, and allowed terms.
- **LintDictionary** - builds the effective dictionary, including deprecated terms.
- **LintGlossary** - loads the project glossary and deprecated terms and builds the tagger glossary.
- **PhraseIndex** - indexes the glossary's multi-word terms and each distinct set of configured
  `allow-in-phrase` entries for the dictionary check.
- **PartOfSpeechResolver** - created per run with the tagger glossary when a glossary is configured.
- **MarkdownProseExtractor** - extracts prose segments from each Markdown file.
- **StructuralRules** and **DictionaryChecker** - produce diagnostics.
- **DiagnosticReporter** - formats and writes the final report.
- **FileScope** (OTS) - selects the files of a pattern list and resolves paths; see *FileScope*.
- **.NET BCL** - file-system and file-content access.

#### Callers

- **Program** (Ste100Mark) - dispatches the default tool path to `Linter.Run` and passes its
  `Context` as the host.
