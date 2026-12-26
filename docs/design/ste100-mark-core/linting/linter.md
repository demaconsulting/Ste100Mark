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
  dictionary error has been reported through `context.WriteError`.

`Run` delegates to `RunCore` and catches `InvalidOperationException` so expected
user-fixable configuration problems become normal lint errors rather than top-level crashes.

**RunCore**: Private implementation of the lint pass.

- *Parameters*: `ILintRunContext context` - run inputs and output channels of the host.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Files are resolved, diagnostics are reported, and the exit code is driven
  according to error and strict-mode semantics.

`RunCore` resolves the configuration path, loads `LintConfig`, resolves
files, reads file contents, extracts prose, resolves each file's mode/rules/allowed-terms/
allowed-phrases via `LintConfig.ResolveMode`/`ResolveRules`/`ResolveAllowedTerms`/
`ResolveAllowedPhrases` (applying any matching `Profile` deltas), evaluates structural and
dictionary rules against that per-file configuration, and reports the aggregated diagnostics.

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
  effective configuration.
- *Returns*: `List<string>` - absolute file paths sorted in ordinal order.
- *Preconditions*: `config` is not null.
- *Postconditions*: Positional globs fully replace configured include/exclude patterns for the
  invocation.

Include and exclude patterns are each resolved independently to absolute file paths via
`ResolvePatterns`, and excludes are subtracted from includes by absolute path equality. This
supports include/exclude patterns rooted differently from one another (for example, an
absolute include with a relative exclude), which a single shared `Matcher` cannot do.

**ResolvePatterns**: Resolves a list of glob patterns (including plain literal file paths, which
are simply patterns with no wildcard characters) to matched absolute file paths.

- *Parameters*: `IReadOnlyList<string> patterns` - glob patterns (or plain literal file paths).
- *Returns*: `List<string>` - matched absolute file paths (unsorted, may contain duplicates).

Because a `Matcher` only matches patterns relative to one root directory, patterns are grouped
by their effective root - the current directory for a relative pattern, or the fixed directory
computed by `ResolvePatternRoot` for a rooted (absolute) pattern - and one `Matcher` runs per
root group. A root that does not exist on disk is skipped, contributing zero matches rather
than throwing.

**ResolvePatternRoot**: Splits a rooted pattern into a fixed root directory and the remaining
pattern relative to it, at the first glob metacharacter (`*`, `?`, `[`).

- *Parameters*: `string pattern` - rooted glob pattern (or plain literal file path).
- *Returns*: `(string Root, string Pattern)` - the fixed absolute root directory and the
  remaining pattern relative to it.

A literal absolute file path with no metacharacter reduces to its parent directory and file
name. Both `\` and `/` separators are accepted. This enables any absolute pattern (Windows drive
letters, UNC paths, or POSIX-style leading `/`) to match, whether or not it contains wildcard
characters, whereas previously it was fed unchanged to a `Matcher` rooted at the current
directory and silently matched nothing.

#### Error Handling

`Run` propagates `ArgumentNullException` for a null context. It catches
`InvalidOperationException` from configuration or dictionary loading and reports the message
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
- **Microsoft.Extensions.FileSystemGlobbing** - resolves file-selection patterns.
- **.NET BCL** - file-system and file-content access.

#### Callers

- **Program** (Ste100Mark) - dispatches the default tool path to `Linter.Run` and passes its
  `Context` as the host.
