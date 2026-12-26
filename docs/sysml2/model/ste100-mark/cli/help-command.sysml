package Ste100Mark_HelpCommand {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;

    part def HelpCommand {
        doc /* Built-in help command: answers the help verb from the help cards of the tool and the help source of the Ste100MarkCore library, composed into one catalog. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark/Cli/HelpCommand.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Tests/Cli/HelpCommandTests.cs");
            designFiles = ("docs/design/ste100-mark/cli/help-command.md");
            verificationFiles = ("docs/verification/ste100-mark/cli/help-command.md");
            requirementFiles = ("docs/reqstream/ste100-mark/cli/help-command.yaml");
        }
    }

    // Serves the help command through HelpCards from the cards embedded in the assembly, and
    // imports the help source of the library, a unit of the Ste100MarkCore system, so it is qualified.
    dependency HelpCommand to OtsDependencies::HelpCards;
    dependency HelpCommand to Ste100MarkCore_Ste100MarkHelp::Ste100MarkHelp;
}
