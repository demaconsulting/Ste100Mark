package Ste100MarkCore_Ste100MarkHelp {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;

    part def Ste100MarkHelp {
        doc /* Public entry point of the library help source: the source name and the root topics, the help source and the lazy catalog of the embedded cards, the tokens that fill the cards with live code values, and the method that adds the source and the tag vocabulary to the catalog builder of a host. The purpose tags of the cards are documented with it. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Help/Ste100MarkHelp.cs", "src/DemaConsulting.Ste100Mark.Core/Help/HelpTags.cs", "src/DemaConsulting.Ste100Mark.Core/Help/NamespaceDoc.cs", "src/DemaConsulting.Ste100Mark.Core/Help/Cards/_source.md");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Help/Ste100MarkHelpTests.cs");
            designFiles = ("docs/design/ste100-mark-core/help/ste100-mark-help.md");
            verificationFiles = ("docs/verification/ste100-mark-core/help.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/help/ste100-mark-help.yaml");
        }
    }

    // Ste100MarkHelp builds its source and catalog with HelpCards from the cards embedded in the
    // assembly. It reads the values of its tokens from units of the Linting subsystem, which is a
    // different subsystem, so those units are qualified: the configuration file name and the default
    // limits from LintConfig, the context-line limits from Linter, and the detailed schema name from
    // DiagnosticReporter.
    dependency Ste100MarkHelp to OtsDependencies::HelpCards;
    dependency Ste100MarkHelp to Ste100MarkCore_LintConfig::LintConfig;
    dependency Ste100MarkHelp to Ste100MarkCore_Linter::Linter;
    dependency Ste100MarkHelp to Ste100MarkCore_DiagnosticReporter::DiagnosticReporter;
}
