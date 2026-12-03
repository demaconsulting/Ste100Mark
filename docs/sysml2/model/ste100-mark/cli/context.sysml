package Ste100Mark_Context {
    private import SoftwareItemMetadata::*;
    private import Ste100Mark_PathHelpers::*;

    part def Context {
        doc /* Command-line argument parser and I/O owner for one tool invocation. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark/Cli/Context.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Tests/Cli/ContextTests.cs");
            designFiles = ("docs/design/ste100-mark/cli/context.md");
            verificationFiles = ("docs/verification/ste100-mark/cli/context.md");
            requirementFiles = ("docs/reqstream/ste100-mark/cli/context.yaml");
        }
    }

    // Context creates the folder of the log file through PathHelpers before opening it.
    dependency Context to PathHelpers;
}
