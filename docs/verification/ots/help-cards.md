## HelpCards Verification

This document provides the verification evidence for the HelpCards OTS software item.
Requirements for this OTS item are defined in the HelpCards OTS Software Requirements document.

### Required Functionality

HelpCards (`Ste100Mark-OTS-HelpCards-Cli`, `Ste100Mark-OTS-HelpCards-Testing`, and
`Ste100Mark-OTS-HelpCards-Composition`) shall answer the help command of the tool from the cards embedded in
the tool assembly, report card defects and example results to the tests of the tool and of the library, and
compose the help cards of the library with the overlay cards and the own cards of a host, so that the tool
serves the library topics and the tool topics as one catalog.

### Verification Approach

HelpCards is a runtime library with no self-validation mode, so it is verified by integration test
evidence from the tests of the tool and of the library, which use the real package, the cards embedded in the
tool assembly, and the cards embedded in the library assembly. The tests of the library validate the library
cards alone and layer a small host source on them; the tests of the tool validate and run the composed catalog
that the tool ships.

### Test Scenarios

**Help Command**: The help verb is answered from the embedded cards, in-process and by the built
tool. This scenario is tested by `HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero` and
`Ste100Mark_HelpTopics_HelpVerb_ListsTopics`.

**Test Helpers**: The validator accepts the shipped cards of the tool, composed with the library cards, and
the library cards alone, and the example runner runs every command example against the built tool. This
scenario is tested by `HelpCommand_CreateOptions_ShippedCatalog_PassesValidation`,
`Ste100MarkHelp_LibraryCards_PassTheStrictValidation`, and
`Ste100Mark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**Composition**: A host source that imports the library source layers its overlay on the library card, adds its
own card as a root after the library roots, and leaves the library catalog unchanged; a host card with a
link to a card that does not exist fails the catalog and names the file of the card. The composed catalog of the
tool lists the library roots and then the tool roots, and a topic that moved to the library prints the library
text, the overlay text, and the command example of the tool. This scenario is tested by
`Ste100MarkHelp_HostSource_IsLayeredOnTheLibraryCards`,
`Ste100MarkHelp_HostSource_BrokenLink_FailsWithTheFile`,
`HelpCommand_RootCardIds_AreTheLibraryRootsThenTheToolRoots`, and
`HelpCommand_TryRun_MovedTopic_HasLibraryTextToolTextAndCommandExample`.
