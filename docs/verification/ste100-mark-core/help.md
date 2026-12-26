## Help

### Verification Approach

The `Help` subsystem is verified by unit tests of its one unit, `Ste100MarkHelp`, with `HelpTags`, in
`Ste100MarkHelpTests.cs` in the `DemaConsulting.Ste100Mark.Core.Tests` project. The tests use the real
embedded cards and the real HelpCards package: they have no mocks, because the cards, the validator, and
the catalog are the behavior under test. They build the catalog of the library alone, validate every card
with every warning treated as an error through the validator of HelpCards, render every card as text and as
JSON, and check the tokens against the constants of the code. A small host source in the tests, made of one
overlay card that extends a library card and one card of its own, imports the library source and shows that
the library cards can be layered, and that a defective host card fails the host catalog and not the library
catalog.

The composition with a real host is verified on the tool side. The tests of the `HelpCommand` unit in the
Ste100Mark tool project build the catalog that the tool ships from the library source and the overlays of the
tool. They check that the library topics are listed before the tool topics, that every topic that existed
before the cards moved to the library is still answered, that each moved topic prints the library text and the
command-line text of the tool, that the `library` topic is printed, that the catalog passes validation, and
that every card fits the line width of the terminal. The tool tests are
`HelpCommand_RootCardIds_AreTheLibraryRootsThenTheToolRoots`,
`HelpCommand_TryRun_MovedTopic_HasLibraryTextToolTextAndCommandExample`,
`HelpCommand_TryRun_LibraryTopic_PrintsTheLibraryCard`,
`HelpCommand_CreateOptions_ShippedCatalog_PassesValidation`, `HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth`, and
`HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth`. The command examples of the composed
catalog, which include the examples that the overlays add, run against the built tool in the integration
test `Ste100Mark_HelpExamples_AllCommandExamples_GiveStatedResults`. Those tests belong to the Ste100Mark
verification; they are named here because they are the evidence for the composition of the cards.

### Test Environment

N/A - standard test environment. The tests need no files, no network, and no working directory, because the
cards are embedded in the assembly and the catalog is built in memory.

### Acceptance Criteria

- All help tests pass with zero failures on all supported runtimes and platforms.
- The library source has the name `ste100mark-core`, loads the embedded cards and the example files that sit
  next to them, and the catalog that is built from it alone has the roots `rules`, `configuration`,
  `dictionaries`, `suppressions`, `output`, and `library`, in that order.
- Every card has a title, a summary, a body, and one purpose tag of the closed vocabulary, and the `rules`
  root has its four children.
- No card of the library has a command example or names an option of the command line, in any user-visible
  field of a card or in the metadata of its examples.
- Every card passes the validator of HelpCards with every warning treated as an error, and every card
  renders as text and as JSON with every token and every link resolved.
- Every token has the value of the constant or default of the code, formatted with the invariant culture.
- The catalog is built once, and every thread gets the same instance.
- `Configure` applies the tag vocabulary, so a card with a tag outside it, or without a purpose tag, fails
  the catalog, and a null builder is rejected.
- The `library` card names the public types that a caller needs, and every name in its code spans and C#
  examples is a public type or member of the library, or a known framework name.
- A host source that imports the library source layers its overlay and its own card on the library cards
  without changing the library catalog, and a host card with a broken link fails with the file of the link.

### Test Scenarios

**Ste100MarkCore-Help-LibraryTopics**: Two scenarios cover the topics of the library. The library source is
named and loads the embedded cards, and a catalog that is built from it alone has the library roots and a card
with its example file. This is tested by `Ste100MarkHelp_Source_LoadsTheEmbeddedCardsAndExamples`. The catalog
has the library roots in order and every card has a purpose tag, and every card has a title, a summary, and a
body. These are tested by `Ste100MarkHelp_Catalog_HasTheLibraryRootsTagsAndNoCommandLineText` and
`Ste100MarkHelp_Catalog_EveryCardHasTitleSummaryAndBody`.

**Ste100MarkCore-Help-NoCommandLineText**: Every card of the library has no command example. The text of every
user-visible field of a card (the identifier, title, summary, tags, aliases, links, extension values, and body)
and of every example (its name, kind, language, file name, description, content, and expected output) has no
command-line option. This is tested by `Ste100MarkHelp_Catalog_HasTheLibraryRootsTagsAndNoCommandLineText`. A
second test builds a card with a marker in each of those fields and checks that the scanned text holds every
marker, so the scan cannot silently skip a field. This is tested by
`Ste100MarkHelp_UserVisibleText_CoversEveryCardFieldAndExampleMetadata`.

**Ste100MarkCore-Help-StrictValidation**: Every card passes the validator of HelpCards with every warning
treated as an error. This is tested by `Ste100MarkHelp_LibraryCards_PassTheStrictValidation`.

**Ste100MarkCore-Help-Rendering**: Every card renders as text and as JSON with every token and every link
resolved, and the token values are the constants and defaults of the code. These are tested by
`Ste100MarkHelp_Catalog_EveryCardRendersAsTextAndJson` and `Ste100MarkHelp_Tokens_AreTheCodeDefaults`.

**Ste100MarkCore-Ste100MarkHelp-Catalog**: The catalog of the library is built on first use and shared. Many threads
that read it get the same instance. This is tested by
`Ste100MarkHelp_Catalog_IsThreadSafe_AndReturnsTheSameInstance`. The tag lists are the three purpose tags
in order, and the scope tags are the same tags. This is tested by `HelpTags_All_IsThePurposeTagsInOrder`.
The catalog with a filter that has a tag outside the vocabulary is refused, and a filter with a tag of
the vocabulary keeps the cards that carry it. This is tested by
`Ste100MarkHelp_Catalog_Filter_UnknownTagIsRefused_KnownTagKeepsItsCards`. The library topics, the validity of
the cards, and the shared instance together are also the evidence for the system scenario
`Ste100MarkCore_Help_LibraryCatalog_ListsTheLibraryTopicsAndRendersALibraryCard`.

**Ste100MarkCore-Ste100MarkHelp-Tokens**: The token table has the configuration file name, the default word limits and
the paragraph sentence limit of a new `RulesConfig`, the detailed schema identifier, and the default and the
maximum number of context lines. Each value equals the constant or default of the code, with the invariant
culture and without a thousands separator, and the table has no token of the tool. This scenario is tested by
`Ste100MarkHelp_Tokens_AreTheCodeDefaults`.

**Ste100MarkCore-Ste100MarkHelp-CardQuality**: The quality of every card is verified by the unit tests. Every
card has a title, a summary, and a body, and the `rules` root has its four children. Every card passes the
strict validation of HelpCards, which covers the roots, the tag vocabulary, the links, the tokens, and the
examples, and every card renders as text and as JSON with every token and link resolved. The `library` card
names the public types that a caller needs, and each of them is an exported type of the library, so the card
cannot describe a type that does not exist. The test lists the names in the inline code spans of the card body
and in the C# examples (without string literals), and requires every name to be an exported type, a member of an
exported type, or a known name from the base class library or a namespace; it then requires that the sixteen
types that a caller needs (`Linter`, `LintConfig`, `LinterOptions`, `LintResult`, `DiagnosticReporter`,
`ReportOptions`, `RuleCatalog`, `LintConfigurationException`, `Ste100MarkHelp`, `RulesConfig`, `Profile`,
`DictionaryConfig`, `LintMode`, `Severity`, `Diagnostic`, and `OutputFormat`) are named by the card and
exported. These are tested by
`Ste100MarkHelp_Catalog_EveryCardHasTitleSummaryAndBody`, `Ste100MarkHelp_LibraryCards_PassTheStrictValidation`,
`Ste100MarkHelp_Catalog_EveryCardRendersAsTextAndJson`, and `Ste100MarkHelp_LibraryCard_NamesOnlyExportedTypes`.

**Ste100MarkCore-Help-Composition** and **Ste100MarkCore-Ste100MarkHelp-Composition**: The configuration and the
composition with a host are verified in three scenarios. `Configure` applies the tag vocabulary: a host card with
a tag outside the vocabulary fails the catalog with the rule `tag-unknown`, and a host card without any purpose
tag fails it with the rule `tag-required`, both naming the file of the host card. This is tested by
`Ste100MarkHelp_Configure_AppliesTheTagVocabulary`, and a null builder is rejected, which is tested by
`Ste100MarkHelp_Configure_NullBuilder_ThrowsArgumentNullException`. A host source that imports the library
source and holds an overlay of the `rules` card and a new card has both layered on the library cards: the overlay
body and its links are on the `rules` card, the new card is a root, and the library catalog does not change.
This is tested by `Ste100MarkHelp_HostSource_IsLayeredOnTheLibraryCards`. A host card with a link to a card that
does not exist fails the catalog with the file of the link. This is tested by
`Ste100MarkHelp_HostSource_BrokenLink_FailsWithTheFile`. The composition with the real tool is verified by the
`HelpCommand` tests that the verification approach names.
