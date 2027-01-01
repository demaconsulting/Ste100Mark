## FileScope

This document describes the integration and usage design for the `DemaConsulting.FileScope`
OTS software item (package `DemaConsulting.FileScope`).

### Purpose

FileScope is chosen as the file selection and path resolution library for the project. It
replaces `Microsoft.Extensions.FileSystemGlobbing` and the glob and root-splitting code that the
`Linter` class carried around it. It selects the files of a lint run from an ordered list of
glob patterns, matches the profile globs against the relative path of a file in memory, and
resolves glossary, deprecated-terms, and dictionary paths against the folder of the
configuration file. One library defines the glob syntax for every path setting of the tool.

### Features Used

- `Scope.Trusted()` and `Scope.Trusted(string baseDirectory)` - a scope with the base folder
  captured once (the working directory, or the configuration file folder), no roots, and no
  operating-system handles; `Scope.BaseDirectory` and `Scope.Resolve(string)` (lexical path
  resolution that throws `PathException`)
- `Scope.Contained` (and the link modes `LinkMode.Within` and `LinkMode.Block`), `Scope.IsContained`, and
  `Scope.ReadAllText(string)`, `Scope.FileExists(string)`, and `Scope.FolderExists(string)` - the
  scope that a library caller passes in `LinterOptions.Scope` or to the `Scope` overloads of the file
  methods, and the three calls through which the library reads and probes every file; a contained scope
  refuses a path outside its roots (absolute, with `..`, or through a link) with a `PathException` or
  a `PathAccessException` (the fault kinds `OutsideRoots`, `LinkRefused`, and `HardLinkRefused`), and a
  hard-linked file, and it names the path as the caller wrote it
- `PatternList.Of(IEnumerable<string>)` - an ordered pattern list in which a leading `!` marks an
  exclude, the last matching entry wins, and a path that no include matches is not selected
- `Scope.Glob(PatternList)` - the files below the base folder that the list selects, as
  `GlobResult.Matches` (`GlobMatch.FullPath`), already de-duplicated and sorted in ordinal order of the
  forward-slash path relative to the base folder, plus `GlobResult.Diagnostics`
  (`PathDiagnostic.Kind` and `Message`)
- `GlobPattern.Parse(string)`, `GlobPattern.IsMatch(string)`, and `GlobPattern.HasWildcard` - an
  in-memory match of one pattern against a relative path, and the test that tells a glob from a
  literal path
- `FsPath.Resolve(string baseDirectory, string path)` and `FsPath.Classify(string)` (`PathForm`) -
  static lexical path resolution without a scope, and the form of a path (relative, fully
  qualified, extended-length, network, device, drive-relative, or root-relative)
- `PathException` and `PathAccessException` - the exceptions for a malformed pattern or a path form that the platform
  does not allow (`PathException`), and for a path that a contained scope refuses (`PathAccessException`)
- `FileAccessCommandLine` - the shared parser, help text, message set, and content-scope factory of the options
  `--file-access` and `--allow-root`, used by the tool. `IsOption` and `Consume` read an option and its value from the
  argument list, `Mode`, `Roots`, and `IsContained` hold the parsed state, `HelpLines` gives the two help lines, and
  `CreateContentScope(workingDirectory, sourceFiles)` creates the scope for the files that the configuration names: a
  trusted scope for the mode `follow`, and otherwise a contained scope over the roots (the working directory and the
  folder of each source file when the user gave none). The helper refuses the legacy values, a missing or invalid value,
  a root that does not exist, and the conflict of a root with `follow`, with its own messages.

The design is written for FileScope 0.4.0, the minimum version. Two behavior changes of that release reach this
project. Every name in a path is checked before any decision, so a name that is empty, a lone `.` or `..` as a name,
or invalid for the platform, and a name longer than 255 characters, is refused with a `PathException` (with the kind
`InvalidName` or `TooLong`) at every level, and `GlobPattern.Parse` of a pattern with an unpaired surrogate is refused
with `InvalidPattern`, which is a `PathException`. The write, delete, and move changes of the release do not affect this
read-only project.

The library has no other dependency. The `GlobOptions` defaults are used and no `GlobOptions`
value is constructed: names are compared ignoring case from the first wildcard onward, braces are
ordinary characters, dot names match like any other name, links are not followed, and the depth is
not limited.

### Integration Pattern

The package is consumed as a NuGet package reference in the Ste100MarkCore library project and, because the tool uses it
directly for the file-access options, also in the Ste100Mark tool project, with the same plain (minimum) version. It is
also a dependency of the library package, because `Scope` is part of the public API of the library: the `LinterOptions`
has a `Scope` and the `Linter` has `LintFiles` and `LintConfiguredFiles` overloads that take a `Scope`. The reference is
a plain (minimum) version, so a new release arrives through the weekly dependency update. The package is stable: its
public API is frozen in its shipped API baseline, a breaking change to a shipped member needs a new major version, and
additions come in minor releases (the 0.4.0 release, which added the shared command-line options, is the current
baseline), so a minor or patch update does not break the code of this project. The minimum version of the reference is
the one that has the APIs in use, and the OTS tests and the build verify that a new release still works, and the code is
fixed in the same change as the update if a test or the build fails. The `FileScopeBannedApis` build option of the
package is not enabled, because the library uses `System.IO` widely.

Every file that the `Linter` reads goes through a `Scope`; the library reads no file with `System.IO` directly. The
`Linter` uses the scope in `LinterOptions.Scope` when it is set, and otherwise creates one `Scope.Trusted` for the call
and disposes it at the end of the call: for the base directory (the working directory when the caller gives none) in the
file methods that take no `Scope` (`LintFiles` and `LintConfiguredFiles` with a base directory), for the configuration
directory in the `Linter` constructor, and at the working directory in `LintConfig.FromFile(string)` and the discovery
of `Linter.FromDirectory`. The text is the one that any other reader gets, because the trusted scope follows links,
enforces no roots, and reads a file as UTF-8 unless a byte-order mark says otherwise. The overloads that take a `Scope`
anchor the patterns at `Scope.BaseDirectory`, select the files through that scope, and read them with
`Scope.ReadAllText`, so a caller can pass a contained scope (`Scope.Contained`) that refuses every path outside its
roots; the library reports such a refusal as a `LintConfigurationException`, and it does not dispose the scope of the
caller. A scope in the options is used for the configuration file, the dictionary, glossary, and deprecated-term files,
the selection, and the documents, and a scope that the caller passes to a call wins for that call. The glossary,
deprecated-term, and dictionary paths that the configuration names resolve against the configuration directory, so when
the scope has another base folder the library anchors them in the text with `FsPath.Resolve` before the scope judges
them; a `${VAR}` reference in them is refused under a contained scope, as the file-access contract of FileScope requires
for the contained modes. The `include` and `exclude` patterns of the configuration are relative to the configuration
directory in the same way: when `LinterOptions.ConfigDirectory` is set and the scope has another base folder, the
library anchors each entry in the text with `FsPath.Resolve` (keeping a leading `!`) before the scope judges it, and
the decision to allow or refuse the path stays with the scope; a base directory that the caller names for
`LintConfiguredFiles` wins over the configuration directory. The scope is the only place where the working directory is
read. `Linter.ResolvePatterns` is
the one place that calls `Scope.Glob`. It builds the `PatternList`, maps a `PathException` to a
`LintConfigurationException` that names the problem as a configuration error, and fails the run when a diagnostic has
the kind `Unreadable` or `Refused`, so that a run never reports success for part of a tree that it could not read. The
other diagnostic kinds (`NoMatch`, `MissingLiteral`, `LinkNotEntered`, `CycleSkipped`, and `DepthLimited`) are ignored:
the library reports an empty selection through its own no-files-matched result.

A profile of the lint configuration compiles its glob once with `GlobPattern.Parse`, caches the compiled pattern,
and calls `IsMatch` with the relative path of each file. The `Linter` constructor compiles every profile
glob of its private copy of the configuration, so a malformed glob fails at construction and not during a run.
`LintDictionary` resolves the project dictionary file with `FsPath.Resolve`, and reads it with `Scope.FileExists` and
`Scope.ReadAllText`. `LintGlossary` decides with `Scope.FileExists` and `Scope.FolderExists` whether a literal path
is a file, a missing file, or an unreachable folder.

The following decisions are recorded here because they set what the tool accepts:

- **Ordered `!` excludes.** The positional globs of the command line go to `PatternList.Of`
  verbatim, so the last matching pattern wins and a later pattern can restore a file. For the
  configuration file, the list is the `include` entries (or `**/*.md` when there are none) in
  order, followed by each `exclude` entry written as `!` plus the entry. The `exclude` entries
  come last, so an exclusion always wins over every include. An `exclude` entry that starts with
  `!` is an error, because it would exclude a name that starts with `!` and so exclude nothing. A
  list that has only exclusions selects nothing.
- **Case.** The library applies the case option from the first wildcard onward. The literal folder
  prefix of a pattern follows the case rule of the operating system, so `Docs/*.md` finds `docs`
  on Windows and macOS but not on Linux. The profile globs, which are matched in memory, ignore
  case entirely. The previous library also ignored case everywhere, and it also matched dot files
  and dot folders, so neither is a change.
- **Braces.** Brace expansion is not enabled. `{a,b}` is a literal text, as it was before.
- **Trailing slash.** A pattern that ends in `/` selects no files. The tool does not rewrite it to
  `/**`, so that the meaning stays the one of the library. The previous library rewrote it.
- **Links.** A folder link inside the tree is not entered, unless the pattern names the link. The
  previous library followed links without a guard against cycles.
- **Absolute patterns.** Matching is lexical. The library does not replace a link in the working
  directory path with its target, so an absolute pattern must spell the folder the way the
  working directory is spelled. The previous code compared the real paths.
- **Profile globs.** A profile glob must be a single relative pattern. A malformed, empty, or
  rooted glob is rejected when the configuration file loads, and the error names the glob and
  the file. A leading `!` in a profile glob stays a literal character.
- **Separators.** `\` is a separator on Windows only. On Linux and macOS it is a name character, so
  a pattern must use `/`.
- **Path helpers unchanged.** `PathHelpers.SafePathCombine` of the tool project stays. The
  `FsPath.ResolveUnder` function of the library is not equivalent: it refuses an absolute path
  even when the path is inside the base folder, it returns a normalized fully qualified path where
  `SafePathCombine` keeps the text of `Path.Combine`, and it adds reserved-name checks. The helper
  guards the self-test and test paths and never a user glob.
- **Two scopes in the tool.** `Program` reads the paths that the user types (the configuration file, the
  positional globs, and the files that they select) through a trusted scope, and the files that the
  configuration names through the content scope that `FileAccessCommandLine.CreateContentScope` creates. The
  `--log` and `--results` files are written with the file system of the platform, as before, because they are
  output paths that the user types and the tool never writes through a scope. The configuration file is loaded by
  the tool and not by `Linter.FromConfigFile` or `Linter.FromDirectory`, because those read it through the
  scope in the options, and `--allow-root docs` must not stop the tool from reading its own configuration file.
- **Options are not configuration.** The file-access options are parsed with the helper and never read from the
  configuration file or the environment, so a configuration file cannot widen its own roots.
