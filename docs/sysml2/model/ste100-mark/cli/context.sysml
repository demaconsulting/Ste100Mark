package Ste100Mark_Context {
    private import SoftwareItemMetadata::*;
    private import Ste100Mark_PathHelpers::*;

    part def Context {
        doc /* Command-line argument parser and I/O owner for one tool invocation; it hosts the lint run for the Ste100MarkCore library. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark/Cli/Context.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Tests/Cli/ContextTests.cs");
            designFiles = ("docs/design/ste100-mark/cli/context.md");
            verificationFiles = ("docs/verification/ste100-mark/cli/context.md");
            requirementFiles = ("docs/reqstream/ste100-mark/cli/context.yaml");
        }
    }

    // Context creates the folder of the log file through PathHelpers before opening it. It
    // implements the ILintRunContext interface of the Linter unit and selects the OutputFormat
    // of the DiagnosticReporter unit, both in the Ste100MarkCore system, so those are qualified.
    dependency Context to PathHelpers;
    dependency Context to Ste100MarkCore_Linter::Linter;
    dependency Context to Ste100MarkCore_DiagnosticReporter::DiagnosticReporter;
}
