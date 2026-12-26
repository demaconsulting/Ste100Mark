package Ste100MarkCore {
    public import Ste100MarkCore_LintingSubsystem::*;
    public import Ste100MarkCore_HelpSubsystem::*;
    private import OtsDependencies::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * Ste100MarkCore is the .NET library assembly that holds the Ste100Mark lint engine: it
     * lints Markdown prose against ASD-STE100-style Simplified Technical English rules and
     * builds the lint report. It is published as its own NuGet package with a public API, and the Ste100Mark command-line tool uses it.
     */

    part def Ste100MarkCoreSystem {
        doc /* The Ste100MarkCore system as a whole. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Ste100MarkCoreTests.cs");
            designFiles = ("docs/design/ste100-mark-core.md");
            verificationFiles = ("docs/verification/ste100-mark-core.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core.yaml");
        }

        part linting : LintingSubsystem;
        part help : HelpSubsystem;
        part yamlDotNet : YamlDotNet;
        part partOfSpeech : PartOfSpeech;
        part fileScope : FileScope;
        part helpCards : HelpCards;
    }
}
