### HelpCommand

#### Verification Approach

`HelpCommand` is verified with unit tests defined in `HelpCommandTests.cs`. Each test creates a
help command with `HelpCommand.Create`, which writes to in-memory writers instead of the console.
No mocking is applied: the tests use the real help cards of the tool embedded in the tool assembly,
the real help cards of the library, which the tool imports, and the real HelpCards library, which are
documented dependencies of the unit.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The help verb prints the topic index: a header, then an id and description row for each topic.
- The root topics are the library roots followed by the tool roots, every topic id that the tool had before
  the library cards is still a root, and `library` is the one added root.
- Each topic that moved to the library prints the library text, the text that the tool overlay adds, and
  keeps the command examples of the tool, with no unresolved token.
- The `library` topic prints the card of the library.
- A topic that does not exist, and a malformed help option or option value, give exit code 2, an error message
  on the error stream, and no topic text on the output.
- Arguments that are not a help request are not answered: `TryRun` returns `false`, the exit code stays 0, and
  nothing is written.
- The shipped catalog passes validation with warnings treated as errors.
- Every card prints in lines of at most 120 characters.
- Every card printed at width 80 has no line outside a fenced code block longer than 80 characters.

#### Test Scenarios

**HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero**: `TryRun` is called with
`["help"]`; it answers with exit code 0 and the output has the `Help topics (ste100mark help <topic>):`
header followed by an id and description row for every root topic.
This scenario is tested by `HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero`.

**HelpCommand_RootCardIds_AreTheLibraryRootsThenTheToolRoots**: The catalog is built from the
configuration of `CreateOptions`; its roots equal `HelpCommand.RootCardIds`, the first roots are
`Ste100MarkHelp.RootIds` in order, the roots after them are `getting-started`, `command-line`, `ci`,
`self-validation`, and `troubleshooting`, each of the ten topic ids of the tool before the split is a
root, and `library` is a root. This scenario is tested by
`HelpCommand_RootCardIds_AreTheLibraryRootsThenTheToolRoots`.

**HelpCommand_TryRun_MovedTopic_HasLibraryTextToolTextAndCommandExample**: For each topic that moved to
the library (`rules`, its four child topics, `configuration`, `dictionaries`, `suppressions`, and `output`),
`TryRun` is called with the topic and then with the topic and `--examples`; both exit with code 0, the
text contains a sentence of the library card and a sentence that only the overlay of the tool adds, the example
list contains the named command example of the overlay, no `{{` token is left, and nothing is
written to the error writer. This scenario, one case for each of the nine topics, is tested by
`HelpCommand_TryRun_MovedTopic_HasLibraryTextToolTextAndCommandExample`.

**HelpCommand_TryRun_LibraryTopic_PrintsTheLibraryCard**: `TryRun` is called with `["help", "library"]`;
it exits with code 0 and the text names the `DemaConsulting.Ste100Mark.Core` package and
`LintConfigurationException`, with no unresolved token. This scenario is tested by
`HelpCommand_TryRun_LibraryTopic_PrintsTheLibraryCard`.

**HelpCommand_TryRun_UnknownTopic_ReturnsNonZeroAndWritesErrorToErrorStream**: `TryRun` is called with
`["help", "no-such-topic"]`; it answers (returns `true`) with exit code 2, the error writer holds a message
that names the topic, and the output writer is empty. This scenario is tested by
`HelpCommand_TryRun_UnknownTopic_ReturnsNonZeroAndWritesErrorToErrorStream`.

**HelpCommand_TryRun_MalformedHelpArguments_ReturnsNonZeroAndWritesErrorToErrorStream**: `TryRun` is called
with `["help", "rules", "--no-such-option"]` and with `["help", "rules", "--width", "not-a-number"]`; each
answers with exit code 2, the error writer holds an error message, and the output writer is empty. This
scenario, one case for each malformed argument, is tested by
`HelpCommand_TryRun_MalformedHelpArguments_ReturnsNonZeroAndWritesErrorToErrorStream`.

**HelpCommand_TryRun_NotAHelpRequest_ReturnsFalseAndWritesNothing**: `TryRun` is called with `["--version"]`,
with the glob `["docs/**/*.md"]`, and with `["--help"]`; each returns `false`, leaves the exit code at 0, and
writes nothing to either writer, so the caller continues with the option parser. This scenario, one case for
each argument, is tested by `HelpCommand_TryRun_NotAHelpRequest_ReturnsFalseAndWritesNothing`.

**HelpCommand_CreateOptions_ShippedCatalog_PassesValidation**: The catalog configuration from
`CreateOptions` is validated with warnings treated as errors; no defect is reported, which proves
that the root cards are exactly `RootCardIds`, that every card of the library and of the tool carries one purpose
tag, and that
every command example parses as a command line of the tool. This scenario is tested by
`HelpCommand_CreateOptions_ShippedCatalog_PassesValidation`.

**HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth**: Every card of the shipped catalog is
printed with its links and tokens expanded and a fixed, long prerelease version in place of the
build's version; each exits with code 0 and has no line longer than 120 characters. This scenario
is tested by `HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth`.

**HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth**: Every card of the shipped
catalog is printed in text format with `--width 80` and the same fixed version; each exits with code
0 and has no line outside a fenced code block longer than 80 characters. This scenario is tested by
`HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth`.
