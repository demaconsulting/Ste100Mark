package Ste100Mark_PathHelpers {
    private import SoftwareItemMetadata::*;

    part def PathHelpers {
        doc /* Path utility: safe path combination guarding against path traversal, and creation of the folder of an output file. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark/Utilities/PathHelpers.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Tests/Utilities/PathHelpersTests.cs");
            designFiles = ("docs/design/ste100-mark/utilities/path-helpers.md");
            verificationFiles = ("docs/verification/ste100-mark/utilities/path-helpers.md");
            requirementFiles = ("docs/reqstream/ste100-mark/utilities/path-helpers.yaml");
        }
    }
}
