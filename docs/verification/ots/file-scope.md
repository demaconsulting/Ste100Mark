## FileScope Verification

This document provides the verification evidence for the FileScope OTS software item (package
`DemaConsulting.FileScope`). Requirements for this OTS item are defined in the FileScope OTS
Software Requirements document.

### Required Functionality

FileScope is the file selection, path resolution, and file access library used by the Linting subsystem and, for the
file-access options of the command line, by the Cli subsystem and the Program unit of the tool, and its `Scope`
is part of the public API of the library through the scope in the options of the `Linter` and the file methods that take
a scope. It selects the files of a lint run from an ordered list of include and `!` exclude globs, matches the profile
globs against relative paths in memory, refuses malformed patterns, resolves configuration-relative paths, and gives a
trusted or a contained scope through which every file of the run is read. A contained scope refuses an absolute path, a
parent segment, a link, and a hard link outside its roots. Correct selection, ordering, matching, refusal, resolution,
and scoped access confirm that the library works for the project's usage.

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

##### Linter_LintConfiguredFiles_ScopeBaseNotConfigDirectory_AnchorsPatternsAtConfigDirectory

**Scenario**: A configuration folder is beside the base folder of the scope, and its include and exclude patterns are
relative. The files are selected with a trusted scope, with a contained scope whose roots are both folders, with the
scope passed to the call, and with a contained scope whose only root is the base folder.

**Expected**: The library resolves the patterns against the configuration folder with `FsPath.Resolve` before the
scope judges them, so the files of the configuration folder are selected, and the contained scope with one root
refuses them. A base directory that the caller gives anchors the patterns instead; the tests
`Linter_LintConfiguredFiles_BaseDirectoryEqualToScopeBase_AnchorsPatternsAtBaseDirectory` and
`Linter_LintConfiguredFiles_BaseDirectoryDifferentFromScopeBase_ThrowsOnlyWithScopeInOptions` cover that rule.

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

#### ContainedAccess (`Ste100Mark-OTS-FileScope-ContainedAccess`)

The scenarios of this section use a contained scope for a `root` folder beside an `outside` folder. The links are made
with the `ScratchDirectory` type of FileScope: a junction on Windows and a symbolic link elsewhere for a folder, and
a hard link for a file. A scenario that needs a kind of link that the machine cannot create is skipped, and the skip
is reported, not hidden.

##### Linter_FromYaml_ContainedScopeFileOutsideRoots_ThrowsNamingPath

**Scenario**: A configuration names a dictionary, a glossary, or a deprecated-terms file outside the root, by an
absolute path or with `..`, and the linter is created with the contained scope in its options, and again without it.

**Expected**: FileScope refuses the path with the scope, the error names the path, and the linter without a scope reads
the file.

##### Linter_FromYaml_ContainedScopeGlobOutsideRoots_ThrowsNamingFolder

**Scenario**: The same, with a glob for a glossary or a deprecated-terms file.

**Expected**: FileScope reports the glob as refused, and the library turns it into an error that names the folder.

##### Linter_FromYaml_ContainedScopeFileThroughFolderLink_ThrowsNamingPath

**Scenario**: A link inside the root points to the `outside` folder, and the configuration names a file through it,
with a scope in the `Within` mode and one in the `Block` mode.

**Expected**: FileScope refuses the path in both modes, the error names it, and a trusted access follows the link.

##### Linter_FromYaml_ContainedScopeFileHardLinkedOutside_ThrowsNamingPath

**Scenario**: A file inside the root is a second name for a file outside it, and the configuration names it.

**Expected**: FileScope refuses the hard-linked file, and the error names it.

##### Linter_FromYaml_ContainedScopeGlobSelectsHardLinkedFile_ThrowsNamingPath

**Scenario**: A file inside the root is a second name for a file outside it, and the glossary-file or the
deprecated-file glob `hard*.yaml` selects it, with a scope in the `Within` mode and one in the `Block` mode.

**Expected**: FileScope refuses the selected hard-linked file in both modes, the error names it, and a trusted access
reads it.

##### Linter_LintConfiguredFiles_ContainedOptionsScopeIncludeOutside_ThrowsNamingFolder

**Scenario**: An include pattern names a document outside the root, by an absolute path or with `..`.

**Expected**: FileScope refuses the pattern, and the library reports a `LintConfigurationException` that names the
folder; the same linter without a scope selects the file.

##### Linter_LintConfiguredFiles_ContainedOptionsScopeIncludeThroughLinks_Throws

**Scenario**: An include pattern selects files through a folder link, and another one selects a hard-linked document,
with both contained modes.

**Expected**: FileScope refuses both, and the library reports a `LintConfigurationException`.

##### Linter_FromDirectory_ContainedScope_ConfinesDiscoveryAndLoad

**Scenario**: A linter is created from the folders inside and outside the root with the contained scope, and from a
configuration file outside the root.

**Expected**: The configuration file inside is found and loaded, with its dictionary, and the folder and the file
outside are refused.

##### Linter_FromDirectory_ContainedScopeConfigHardLinked_Throws

**Scenario**: The `.ste100mark.yaml` of the root is a second name for a file outside the root.

**Expected**: FileScope refuses the hard link, and the error names the file.

##### LintConfig_FromFile_ContainedScope_RefusesOutsideAndReportsMissingInside

**Scenario**: `LintConfig.FromFile` loads through a contained scope a file inside the root, a missing file, and files
outside the root by an absolute path and with `..`.

**Expected**: The file inside loads, the missing file is reported as not found, and the others are refused with the path
named.

##### LintConfig_FromFile_ContainedScopeHardLinked_Throws

**Scenario**: `LintConfig.FromFile` loads a hard-linked file through a contained scope.

**Expected**: FileScope refuses it, and the error names the file.

##### Load_ContainedScopeFileOutsideRoots_ThrowsNamingPath

**Scenario**: `LintGlossary.Load` reads a glossary or a deprecated-terms file by an absolute path, with `..`, by a glob,
or with a `${VAR}` reference, through a contained scope.

**Expected**: FileScope refuses each one, and the error names the path or the variable.

##### Load_ContainedScopeFileThroughLink_ThrowsAndTrustedScopeReads

**Scenario**: `LintGlossary.Load` reads a file through a folder link and a hard link, with a contained and with a
trusted scope.

**Expected**: The contained scope refuses both with the path named, and the trusted scope reads them.

##### Load_ContainedScopeDictionaryOutsideRoots_ThrowsAndTrustedScopeLoads

**Scenario**: `LintDictionary.Load` reads a dictionary file outside the root by an absolute path and with `..`, through
a contained and a trusted scope.

**Expected**: The contained scope refuses it with the path named, and the trusted scope loads it.

##### Load_ContainedScopeDictionaryThroughLink_Throws

**Scenario**: `LintDictionary.Load` reads a dictionary file through a folder link and as a hard link, through a
contained scope.

**Expected**: FileScope refuses both, and the error names the path.

##### Load_OverlongNameSegment_ThrowsLintConfigurationException

**Scenario**: A glossary path has a name of 300 characters, and the file is read through a trusted scope.

**Expected**: FileScope refuses the name as too long, which is a behavior of FileScope 0.4.0, and the library reports a
`LintConfigurationException`.

#### CommandLine (`Ste100Mark-OTS-FileScope-CommandLine`)

The scenarios of this section use the `FileAccessCommandLine` helper through the `Context` and `Program` units of the
tool, so they verify the shared options where the tool uses them.

##### Context_Create_FileAccessValue_SetsMode

**Scenario**: `--file-access` is given with each mode, in upper case, and with white space, and with a glob after it.

**Expected**: FileScope sets the mode, and the glob stays a glob. With no option the mode is `follow`, as
`Context_Create_NoFileAccessOptions_FollowsByDefault` shows.

##### Context_Create_AllowRoot_ImpliesWithinAndRecordsRoots

**Scenario**: `--allow-root` is given twice.

**Expected**: FileScope records the roots in order and sets the mode `within`.

##### Context_Create_FileAccessLegacyValue_ThrowsPathExceptionWithReplacement

**Scenario**: `--file-access` is given with each legacy value.

**Expected**: FileScope refuses it with a `PathException` whose message says which value to write.

##### Context_Create_FileAccessInvalidOrMissingValue_ThrowsSharedMessages

**Scenario**: `--file-access` has an invalid or no value, and `--allow-root` has no value.

**Expected**: FileScope refuses each with its message.

##### Context_Create_AllowRootWithFollow_FailsWhenScopeCreated

**Scenario**: `--allow-root` and `--file-access follow` are given in both orders, and then a later
`--file-access within`.

**Expected**: FileScope raises the conflict when the content scope is created, and the last mode wins.

##### Program_Run_Help_ListsFileAccessHelpLines

**Scenario**: The tool prints its usage.

**Expected**: Each help line of FileScope is in the usage, word for word.

##### Program_Main_ContainedModeConfigNamesFileOutside_ReportsRefusalNamingPath

**Scenario**: A configuration names files outside the allowed roots, and the tool runs with `within` and `block`.

**Expected**: The content scope that FileScope creates refuses each one, the tool reports the path, and without the
options the files are read.

##### Program_Main_ContainedModeConfigNamesAbsolutePathOutside_ReportsRefusalNamingPath

**Scenario**: A configuration names a dictionary, a glossary, or a deprecated-terms file by a full path outside the
allowed roots, and the tool runs with `within` and `block`.

**Expected**: The content scope that FileScope creates refuses each one, the run exits with 1, the output names the full
path, and without the options the file is read.

##### Program_Main_WithinAllowRootCoversDictionary_Succeeds

**Scenario**: `--allow-root` names the folders of the working folder and of the sibling folder, and then only the
working folder.

**Expected**: FileScope allows the dictionary in the first case and refuses it in the second.

##### Program_Main_AllowRootMissing_ReportsErrorAndReturnsOne

**Scenario**: `--allow-root` names a folder that does not exist.

**Expected**: FileScope refuses it when it creates the content scope, with its message.

##### CliSubsystem_FileAccessFlow_ContextAndProgram_ConfinesConfiguredFiles

**Scenario**: The options are parsed by `Context.Create` and the run is made by `Program.Run` in a project whose
configuration names a dictionary outside the working folder.

**Expected**: The mode is `within` and the run fails with the name of the refused dictionary in the log.
