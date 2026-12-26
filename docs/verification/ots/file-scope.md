## FileScope Verification

This document provides the verification evidence for the FileScope OTS software item (package
`DemaConsulting.FileScope`). Requirements for this OTS item are defined in the FileScope OTS
Software Requirements document.

### Required Functionality

FileScope is the file selection and path resolution library used by the Linting subsystem, and its
`Scope` is part of the public API of the library through the file methods of the `Linter` that take
a scope. It selects the files of a lint run from an ordered list of include and `!` exclude globs,
matches the profile globs against relative paths in memory, refuses malformed patterns, resolves
configuration-relative paths, and gives a trusted or a contained scope that reads the files of the
run. Correct selection, ordering, matching, refusal, resolution, and scoped access confirm that the
library works for the project's usage.

### Verification Approach

FileScope has no self-validation command of its own, so it is verified by transitive evidence
from the passing tests of the Linting subsystem, which call the real library. Each scenario names
a test method that exercises the `Linter` (through the lint methods of its public API or through the test
host of the command-line flow), `LintConfig`, `LintGlossary`, or `LintDictionary`, all
of which depend directly on FileScope. The scenarios assert the behavior of this project's
units, not the internals of the library. A passing run of all scenarios is evidence that the
library selects, matches, refuses, resolves, and reads as the subsystem relies on. The scenarios that
need a Windows-only concept (a root-relative path, a UNC share) are linked with the `windows@`
source filter. The scenarios that create a folder link are skipped when the platform cannot
create one.

### Test Scenarios

#### Enumeration, PatternForms, Ordering, and MissingRoot

The requirements `Ste100Mark-OTS-FileScope-Enumeration`, `-PatternForms`, `-Ordering`, and `-MissingRoot`
are verified by the scenarios of this section. The scenarios of `Run_AbsoluteGlobPattern_MatchesConfiguredFiles`,
`Run_AbsoluteIncludeWithRelativeExclude_ExcludesMatchedFile`, and
`Run_AbsoluteIncludeWithAbsoluteExclude_ExcludesMatchedFile` are the evidence for `PatternForms`;
`Run_ResultOrder_IsOrdinalOnRelativePath` for `Ordering`; `Run_AbsoluteGlobUnderMissingFolder_ReportsNoFilesMatched`
for `MissingRoot`; and every other scenario of this section for `Enumeration`.

##### Run_PositionalGlobs_OverrideConfigInclude

**Scenario**: Positional globs are supplied instead of the include patterns of the configuration file.

**Expected**: FileScope selects the files of the positional globs only.

##### Run_RelativeGlobPattern_MatchesConfiguredFiles

**Scenario**: A relative glob selects files below the working directory.

**Expected**: FileScope returns the matching files.

##### Run_AbsoluteGlobPattern_MatchesConfiguredFiles

**Scenario**: An absolute glob selects files.

**Expected**: FileScope returns the same files as the relative form.

##### Run_AbsoluteIncludeWithRelativeExclude_ExcludesMatchedFile

**Scenario**: An absolute include and a relative exclude name the same file, with the absolute
spelling taken from the working directory.

**Expected**: FileScope excludes the file, because both patterns anchor at the same base.

##### Run_AbsoluteIncludeWithAbsoluteExclude_ExcludesMatchedFile

**Scenario**: An absolute include and an absolute exclude name the same file.

**Expected**: FileScope excludes the file.

##### Run_NegatedPositionalGlob_ExcludesMatchingFiles

**Scenario**: A positional include is followed by a `!` positional glob.

**Expected**: FileScope omits the files that the `!` glob matches.

##### Run_NegatedPositionalGlobs_AreOrdered_LaterIncludeRestoresFile

**Scenario**: A `!` glob is followed by an include glob that matches one of the excluded files.

**Expected**: FileScope selects the restored file, because the last matching pattern wins.

##### Run_ConfigExclude_RemovesFilesMatchedByEveryInclude

**Scenario**: The configuration file has two include patterns and one exclude pattern.

**Expected**: FileScope omits the files that the exclude pattern matches, for both includes.

##### Run_ConfigIncludeWithNegatedEntry_ExcludesMatchingFiles

**Scenario**: An include entry of the configuration file starts with `!`.

**Expected**: FileScope treats the entry as an exclusion in the order of the list.

##### Run_AbsoluteGlobUnderMissingFolder_ReportsNoFilesMatched

**Scenario**: An absolute glob has a root folder that does not exist.

**Expected**: FileScope returns no files and no error, and the run reports that no files matched.

##### Run_ResultOrder_IsOrdinalOnRelativePath

**Scenario**: A glob selects `a.md`, `a/b.md`, and `a0.md`.

**Expected**: FileScope returns them in ordinal order of the relative path.

##### Run_LinkedFolderBelowBase_IsNotEntered

**Scenario**: A `**` glob runs over a tree that contains a link to a folder.

**Expected**: FileScope does not enter the link, so the files appear once.

##### Run_LinkedFolderNamedInPattern_IsEntered

**Scenario**: A glob names the link to a folder.

**Expected**: FileScope enters the link and returns its files.

##### Load_GlobPattern_MergesAllMatches

**Scenario**: A glossary path is a glob that matches several files.

**Expected**: FileScope returns every match, and the glossary merges them.

##### Load_GlobWithQuestionMarkAndClass_MatchesFiles

**Scenario**: A glossary glob uses `?` and a `[...]` class.

**Expected**: FileScope matches the files that the wildcards describe.

#### GlobSyntax (`Ste100Mark-OTS-FileScope-GlobSyntax`)

##### Run_UppercaseGlobExtension_MatchesLowercaseFile

**Scenario**: The glob `**/*.MD` runs over a folder that has `a.md`.

**Expected**: FileScope selects `a.md`. The case rule applies from the first wildcard onward; the literal prefix
before the first wildcard follows the case rule of the operating system, as the design document states.

##### Run_QuestionMarkAndCharacterClassGlobs_SelectMatchingFiles

**Scenario**: Globs with `?`, `[12]`, and `[!1]` run over numbered files.

**Expected**: FileScope selects the files that each wildcard describes, with the expected counts.

##### Run_BracketedFileNameWrittenAsClassEscape_SelectsLiteralName

**Scenario**: A glob writes `[[]` for a literal bracket in the name of a file.

**Expected**: FileScope selects the file with the bracket in its name.

##### Run_DotFilesAndDotFolders_AreMatchedByWildcards

**Scenario**: A `**` glob runs over a tree with a dot file and a dot folder.

**Expected**: FileScope selects both.

##### Run_TrailingSlashGlob_SelectsNoFiles_FolderStarStarSelectsFiles

**Scenario**: One glob ends in `/` and another ends in `/**`.

**Expected**: The first selects no files, and the second selects the files below the folder.

##### ResolveMode_MatchingProfileGlob_ReturnsOverriddenMode

**Scenario**: The relative path of a file is matched in memory against a profile glob.

**Expected**: FileScope reports a match, and the overridden mode is used.

##### ResolveMode_MultipleProfiles_UsesFirstMatch

**Scenario**: A file matches several profile globs.

**Expected**: FileScope reports a match for each, and the first profile decides the mode.

##### ResolveMode_ProfileGlobDifferentCase_MatchesCaseInsensitively

**Scenario**: The profile glob and the file path differ in case.

**Expected**: FileScope reports a match.

##### ResolveMode_ProfileGlobWithCharacterClass_MatchesFile

**Scenario**: A profile glob uses a `[...]` class.

**Expected**: FileScope reports a match for a file that the class describes.

##### ResolveMode_ProfileGlobWithParentSegment_MatchesFileOutsideBase

**Scenario**: A profile glob starts with `../` and the file is outside the base folder.

**Expected**: FileScope reports a match.

##### Run_ProcedureModeOverride_AppliesStricterWordLimit

**Scenario**: A file matches a procedure-mode profile glob during a full run.

**Expected**: FileScope reports the match, and the stricter word limit applies to that file.

#### MalformedPattern (`Ste100Mark-OTS-FileScope-MalformedPattern`)

##### Run_MalformedGlob_ReportsErrorAndFails

**Scenario**: A positional glob writes `**` inside a segment.

**Expected**: FileScope refuses the pattern, and the run reports an error that names the pattern
and exits with a failure.

##### Run_RootRelativeGlob_ReportsConfigurationError

**Scenario**: On Windows, a glob starts with `/` and has no drive.

**Expected**: FileScope refuses the root-relative form, and the run reports a configuration error.

##### Run_UncGlobUnreachableHost_ReportsError

**Scenario**: On Windows, a UNC glob names a host that does not resolve.

**Expected**: FileScope reports the share as unreadable, and the run fails with an error.

##### Load_ProfileGlobMalformed_ThrowsLintConfigurationExceptionNamingGlobAndFile

**Scenario**: A configuration file has a profile glob that is malformed.

**Expected**: Loading the file fails with a `LintConfigurationException` that names the glob and the file.

##### Load_ProfileGlobRooted_ThrowsLintConfigurationException

**Scenario**: A configuration file has a profile glob with a drive or a root.

**Expected**: Loading the file fails, because the glob is not a relative path.

##### Load_MalformedGlob_ThrowsLintConfigurationException

**Scenario**: A glossary path is a malformed glob.

**Expected**: Loading the glossary fails with a `LintConfigurationException` that names the path.

##### ResolveMode_ProfileGlobMalformedWithoutLoad_ThrowsLintConfigurationException

**Scenario**: A configuration built in code has a malformed profile glob, and the mode is resolved.

**Expected**: The match fails with the same error as the load.

#### PathResolution (`Ste100Mark-OTS-FileScope-PathResolution`)

##### Load_RelativePath_ResolvesAgainstConfigDirectory

**Scenario**: A glossary path is relative, and the working directory differs from the
configuration folder.

**Expected**: FileScope resolves the path against the configuration folder.

##### Load_AbsolutePath_IsUsedAsIs

**Scenario**: A glossary path is absolute.

**Expected**: FileScope returns the path as written.

##### Load_UncStylePath_IsResolvedWithoutCombiningWithConfigDirectory

**Scenario**: On Windows, a glossary path is a UNC path.

**Expected**: FileScope returns the UNC path without the configuration folder in front of it.

##### Load_ProjectDictionaryFile_MergedOverEmbedded

**Scenario**: The project dictionary file is a relative path.

**Expected**: FileScope resolves the path against the configuration folder, and the dictionary
loads.

##### Load_AbsoluteDictionaryFilePath_UsedAsIs

**Scenario**: The project dictionary file is an absolute path.

**Expected**: FileScope returns the path as written, and the dictionary loads.

#### ScopeAccess (`Ste100Mark-OTS-FileScope-ScopeAccess`)

##### Linter_LintFiles_ContainedScope_LintsInsideAndRefusesOutside

**Scenario**: A caller creates a contained scope for a folder that holds one Markdown file, while a second
file lies in a sibling folder, and passes the scope to the `LintFiles` overload that takes a scope. The
caller lints the pattern `*.md`, and then lints the absolute path of the file outside the scope.

**Expected**: FileScope selects and reads only the file inside its base folder, so the result lists that file
and holds its finding, and the pattern outside the scope is refused and reported as a
`LintConfigurationException`.

##### Linter_LintConfiguredFiles_TrustedScope_GivesSameResultAsDefaultAccess

**Scenario**: A Markdown file has a byte order mark, CRLF line ends, and a finding. The caller lints the
configured files once with the default access and once with a trusted scope for the same folder, and
formats both results as JSON.

**Expected**: The two JSON reports are identical, which shows that `Scope.ReadAllText` returns the same text as the
default file read, and the result holds the one finding.
