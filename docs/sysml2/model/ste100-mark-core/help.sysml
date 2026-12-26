package Ste100MarkCore_HelpSubsystem {
    public import Ste100MarkCore_Ste100MarkHelp::*;
    private import SoftwareItemMetadata::*;

    part def HelpSubsystem {
        doc /* Help source of the library: the help cards for the linting concepts, embedded in the library assembly, as a catalog and as a source that a host adds to its own help. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Help/Ste100MarkHelpTests.cs");
            designFiles = ("docs/design/ste100-mark-core/help.md");
            verificationFiles = ("docs/verification/ste100-mark-core/help.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/help.yaml");
        }

        part ste100MarkHelp : Ste100MarkHelp;
    }
}
