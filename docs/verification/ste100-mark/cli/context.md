### Context

#### Verification Approach

`Context` is verified with unit tests defined in `ContextTests.cs`. `Context` depends on .NET
BCL types (`Console`, `StreamWriter`) and on `PathHelpers` for creating the log folder; these
are used as they are, so no mocking or test doubles are required.
Tests call `Context.Create` with controlled argument arrays, inspect the resulting properties
and exit codes, and verify output written to captured streams.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- All flag properties are correctly set for each recognized argument.
- `ArgumentException` is thrown for all unknown or malformed arguments, including an option of
  the tool given in place of a required value, and its message has no parameter-name suffix.
- A missing folder of the log file is created; a folder that cannot be created is reported as an
  `InvalidOperationException`.
- `ExitCode` is 0 for a freshly created `Context` with no reported errors or empty-selection
  outcome. `ExitCode` is 1 after `WriteError` is called. `ExitCode` is
  `NoFilesMatchedExitCode` (2) after `WriteNoFilesMatchedError` or `MarkNoFilesMatched` is
  called (unless an error was also reported, which always takes precedence).
- Silent mode suppresses console output but does not affect the log file.

#### Test Scenarios

**Context_Create_NoArguments_ReturnsDefaultContext**: `Context.Create` is called with an empty
argument array; all boolean flags are false, `ResultsFile` is null, `HeadingDepth` is 1, and
exit code is 0. This scenario is tested by `Context_Create_NoArguments_ReturnsDefaultContext`.

**Context_Create_VersionFlag_SetsVersionTrue**: `Context.Create` is called with `["--version"]`;
the `Version` property is true. This scenario is tested by
`Context_Create_VersionFlag_SetsVersionTrue`.

**Context_Create_ShortVersionFlag_SetsVersionTrue**: `Context.Create` is called with `["-v"]`;
the `Version` property is true. This scenario is tested by
`Context_Create_ShortVersionFlag_SetsVersionTrue`.

**Context_Create_HelpFlag_SetsHelpTrue**: `Context.Create` is called with `["--help"]`; the
`Help` property is true. This scenario is tested by `Context_Create_HelpFlag_SetsHelpTrue`.

**Context_Create_ShortHelpFlag_H_SetsHelpTrue**: `Context.Create` is called with `["-h"]`; the
`Help` property is true. This scenario is tested by
`Context_Create_ShortHelpFlag_H_SetsHelpTrue`.

**Context_Create_ShortHelpFlag_Question_SetsHelpTrue**: `Context.Create` is called with `["-?"]`;
the `Help` property is true. This scenario is tested by
`Context_Create_ShortHelpFlag_Question_SetsHelpTrue`.

**Context_Create_SilentFlag_SetsSilentTrue**: `Context.Create` is called with `["--silent"]`;
the `Silent` property is true. This scenario is tested by
`Context_Create_SilentFlag_SetsSilentTrue`.

**Context_Create_ValidateFlag_SetsValidateTrue**: `Context.Create` is called with
`["--validate"]`; the `Validate` property is true. This scenario is tested by
`Context_Create_ValidateFlag_SetsValidateTrue`.

**Context_Create_ResultsFlag_SetsResultsFile**: `Context.Create` is called with
`["--results", "output.trx"]`; `ResultsFile` equals `"output.trx"`. This scenario is tested by
`Context_Create_ResultsFlag_SetsResultsFile`.

**Context_Create_LogFlag_OpensLogFile**: `Context.Create` is called with
`["--log", "<tmp>.log"]` and then `WriteLine` is called with a test message; the log file is
created and contains the test message. This scenario is tested by
`Context_Create_LogFlag_OpensLogFile`.

**Context_Create_UnknownArgument_ThrowsArgumentException**: `Context.Create` is called with
`["--unknown"]`; an `ArgumentException` containing "Unsupported argument" is thrown. This
scenario is tested by `Context_Create_UnknownArgument_ThrowsArgumentException`.

**Context_Create_UnknownArgument_MessageHasNoParameterName**: `Context.Create` is called with
`["--unknown"]`; the `ArgumentException` message is exactly `Unsupported argument '--unknown'`,
with no `(Parameter 'args')` suffix. This scenario is tested by
`Context_Create_UnknownArgument_MessageHasNoParameterName`.

**Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException**: `Context.Create` is called
with `["--log", "--silent"]`; the option `--silent` is not taken as the file name, and an
`ArgumentException` with the message `--log requires a filename argument` is thrown. This
scenario is tested by `Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException`.

**Context_Create_ResultsFlag_FollowedByOption_ThrowsArgumentException**: `Context.Create` is
called with `["--results", "--validate"]`; an `ArgumentException` with the message
`--results requires a results filename argument` is thrown. This scenario is tested by
`Context_Create_ResultsFlag_FollowedByOption_ThrowsArgumentException`.

**Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile**: `Context.Create` is called
with `["--results", "-results.trx"]`; a value that starts with `-` but is not an option of the
tool is accepted, and `ResultsFile` equals `"-results.trx"`. This scenario is tested by
`Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile`.

**Context_Create_LogFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is called
with `["--log"]` (value missing); an `ArgumentException` is thrown. This scenario is tested by
`Context_Create_LogFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is called
with `["--results"]` (value missing); an `ArgumentException` is thrown. This scenario is tested
by `Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_ResultAliasFlag_SetsResultsFile**: `Context.Create` is called with
`["--result", "output.trx"]` (legacy alias); `ResultsFile` equals `"output.trx"`, identical to
the `--results` flag behavior. This scenario is tested by
`Context_Create_ResultAliasFlag_SetsResultsFile`.

**Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is
called with `["--result"]` (value missing); an `ArgumentException` is thrown. This scenario is
tested by `Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_SetsHeadingDepth**: `Context.Create` is called with
`["--depth", "3"]`; `HeadingDepth` equals 3. This scenario is tested by
`Context_Create_DepthFlag_SetsHeadingDepth`.

**Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth**: `Context.Create` is called with an
empty argument array; `HeadingDepth` equals 1 (the default; valid range is 1–6). This scenario
is tested by `Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth`.

**Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException**: `Context.Create` is called
with `["--depth"]` (value missing); an `ArgumentException` is thrown. This scenario is tested
by `Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException**: `Context.Create` is
called with `["--depth", "abc"]`; an `ArgumentException` is thrown. This scenario is tested by
`Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException**: `Context.Create` is called with
`["--depth", "0"]` (below the minimum of 1); an `ArgumentException` is thrown. This scenario
is tested by `Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException**: `Context.Create` is
called with `["--depth", "7"]` (above the maximum of 6); an `ArgumentException` is thrown.
This scenario is tested by `Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException`.

**Context_Create_FormatFlagJsonDetailed_SetsDetailedFormatAndDefaultContext**:
`Context.Create` is called with `["--format", "json-detailed"]`; `Format` is the detailed JSON
format, `ContextLines` equals 2, and `IsJson()` is true for it and false for text. This scenario
is tested by `Context_Create_FormatFlagJsonDetailed_SetsDetailedFormatAndDefaultContext`.

**Context_Create_ContextLines_ValidValue_IsStored**: `--context-lines` with 0, 5 and 10 is
accepted with `--format json-detailed`, placed before or after `--format`, and the value is
stored. This scenario is tested by `Context_Create_ContextLines_ValidValue_IsStored`.

**Context_Create_ContextLines_InvalidValue_ThrowsArgumentException**: The values -1, 11 and
`abc`, and a missing value, each throw an `ArgumentException` that names `--context-lines`. This
scenario is tested by `Context_Create_ContextLines_InvalidValue_ThrowsArgumentException`.

**Context_Create_ContextLines_WithoutDetailedFormat_ThrowsArgumentException**:
`--context-lines` with `--format text`, `--format json`, or no format throws an
`ArgumentException` that mentions `json-detailed`. This scenario is tested by
`Context_Create_ContextLines_WithoutDetailedFormat_ThrowsArgumentException`.

**Context_WriteLine_NotSilent_WritesToConsole**: A non-silent `Context` calls `WriteLine` with
a test message; the message appears on standard output. This scenario is tested by
`Context_WriteLine_NotSilent_WritesToConsole`.

**Context_WriteLine_Silent_DoesNotWriteToConsole**: A silent `Context` (created with
`["--silent"]`) calls `WriteLine`; standard output receives nothing, confirming `--silent`
suppresses normal output. This scenario is tested by
`Context_WriteLine_Silent_DoesNotWriteToConsole`.

**Context_WriteError_Silent_DoesNotWriteToConsole**: A silent `Context` calls `WriteError`;
standard error receives nothing, confirming `--silent` also suppresses error output. This
scenario is tested by `Context_WriteError_Silent_DoesNotWriteToConsole`.

**Context_WriteError_SetsErrorExitCode**: A `Context` calls `WriteError`; `ExitCode` is 1
after the call. This scenario is tested by `Context_WriteError_SetsErrorExitCode`.

**Context_WriteError_NotSilent_WritesToConsole**: A non-silent `Context` calls `WriteError`
with a test message; the message appears on standard error. This scenario is tested by
`Context_WriteError_NotSilent_WritesToConsole`.

**Context_WriteError_WritesToLogFile**: A `Context` created with
`["--silent", "--log", "<tmp>.log"]` calls `WriteError` with a test message; the message appears
in the log file, confirming errors are always written to the log regardless of `--silent`. This
scenario is tested by `Context_WriteError_WritesToLogFile`.

**Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException**:
`Context.Create` is called with the temporary folder itself as the `--log` path; an
`InvalidOperationException` is thrown because a folder cannot be opened as a log file. This
scenario is tested by `Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException`.

**Context_Create_LogFlag_MissingFolder_CreatesLogFile**: `Context.Create` is called with a
`--log` path below a folder that does not exist, and `WriteLine` is called; the folder is
created and the log file contains the message. This scenario is tested by
`Context_Create_LogFlag_MissingFolder_CreatesLogFile`.

**Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException**:
`Context.Create` is called with a `--log` path whose folder name is taken by an existing file;
an `InvalidOperationException` whose message starts with `Failed to open log file` is thrown.
This scenario is tested by
`Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException`.

**Context_Create_ConfigFlag_FollowedByOption_ThrowsArgumentException**: `Context.Create` is
called with `["--config", "--strict"]`; the option `--strict` is not taken as the file name,
and an `ArgumentException` with the message `--config requires a lint configuration file
argument` is thrown. This scenario is tested by
`Context_Create_ConfigFlag_FollowedByOption_ThrowsArgumentException`.

**Context_Create_AllowEmptyFlag_SetsAllowEmptyTrue**: `Context.Create` is called with
`["--allow-empty"]`; the `AllowEmpty` property is true and `ExitCode` is 0. This scenario is
tested by `Context_Create_AllowEmptyFlag_SetsAllowEmptyTrue`.

**Context_Create_ListRulesFlag_SetsListRulesTrue**: `Context.Create` is called with
`["--list-rules"]`; the `ListRules` property is true and `ExitCode` is 0. This scenario is
tested by `Context_Create_ListRulesFlag_SetsListRulesTrue`.

**Context_WriteNoFilesMatchedError_SetsNoFilesMatchedExitCode**: A `Context` calls
`WriteNoFilesMatchedError` with a test message; `ExitCode` becomes `NoFilesMatchedExitCode` (2)
rather than 1, and the message appears on standard error. This scenario is tested by
`Context_WriteNoFilesMatchedError_SetsNoFilesMatchedExitCode`.

**Context_MarkNoFilesMatched_SetsExitCodeWithoutConsoleOutput**: A `Context` calls
`MarkNoFilesMatched` with both console streams redirected; `ExitCode` becomes 2 and no console
output is produced, mirroring `Context_MarkFailure_SetsExitCodeWithoutConsoleOutput` for the
zero-files-matched JSON-mode path. This scenario is tested by
`Context_MarkNoFilesMatched_SetsExitCodeWithoutConsoleOutput`.

**Context_WriteErrorThenMarkNoFilesMatched_ExitCodeRemainsOne**: A `Context` calls `WriteError`
followed by `MarkNoFilesMatched`; `ExitCode` remains 1, confirming a genuine reported error is
never masked by the zero-files-matched exit code. This scenario is tested by
`Context_WriteErrorThenMarkNoFilesMatched_ExitCodeRemainsOne`.

**Context_Create_NoFileAccessOptions_FollowsByDefault**: `Context.Create` is called with a glob and no
file-access option; the mode is `follow`, there are no roots, and the options are not contained, which is the
behavior of earlier versions. This scenario is tested by `Context_Create_NoFileAccessOptions_FollowsByDefault`.

**Context_Create_FileAccessValue_SetsMode**: `--file-access` is given with `follow`, `within`, `block`, and with
upper-case and padded values; the helper sets the mode, and the glob after the option is still a glob. This scenario is
tested by `Context_Create_FileAccessValue_SetsMode`.

**Context_Create_AllowRoot_ImpliesWithinAndRecordsRoots**: `--allow-root` is given twice; the mode is `within`, and the
roots are recorded in order as written. This scenario is tested by
`Context_Create_AllowRoot_ImpliesWithinAndRecordsRoots`.

**Context_Create_FileAccessLegacyValue_ThrowsPathExceptionWithReplacement**: `--file-access` is given with `any`,
`roots`, `no-symlinks`, `roots,no-symlinks`, and `no-symlinks,roots`; each is refused with a `PathException`, which is
an `ArgumentException`, and the exact message of the shared helper that names the value to write. This scenario is
tested by `Context_Create_FileAccessLegacyValue_ThrowsPathExceptionWithReplacement`.

**Context_Create_FileAccessInvalidOrMissingValue_ThrowsSharedMessages**: An invalid mode, a missing mode, and a missing
root are refused with the exact messages of the helper. This scenario is tested by
`Context_Create_FileAccessInvalidOrMissingValue_ThrowsSharedMessages`.

**Context_Create_LogFlag_FollowedByFileAccessOption_ReportsMissingLogValue**: `--log` is followed by `--file-access`;
the option is one of the known options of the tool, so the usual missing-value error of `--log` is reported. This
scenario is tested by `Context_Create_LogFlag_FollowedByFileAccessOption_ReportsMissingLogValue`.

**Context_Create_AllowRootWithFollow_FailsWhenScopeCreated**: `--allow-root` and `--file-access follow` are given in
both orders. `Context.Create` accepts both, and the helper refuses the conflict when the content scope is created, with
the shared message; when a later `--file-access within` follows, the last mode wins and the scope is contained. This
scenario is tested by `Context_Create_AllowRootWithFollow_FailsWhenScopeCreated`.
