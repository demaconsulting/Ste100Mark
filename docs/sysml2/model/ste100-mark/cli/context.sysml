package Ste100Mark_Context {
    private import SoftwareItemMetadata::*;
    private import Ste100Mark_PathHelpers::*;

    part def Context {
        doc /* Command-line argument parser and I/O owner for one tool invocation; it supplies the options of the lint run to the public API of the Ste100MarkCore library and owns the output channels. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark/Cli/Context.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Tests/Cli/ContextTests.cs");
            designFiles = ("docs/design/ste100-mark/cli/context.md");
            verificationFiles = ("docs/verification/ste100-mark/cli/context.md");
            requirementFiles = ("docs/reqstream/ste100-mark/cli/context.yaml");
        }
    }

    // Context creates the folder of the log file through PathHelpers before opening it. It
    // reads the context-line limits of the LinterOptions of the Linter unit and selects the
    // OutputFormat declared with the DiagnosticReporter unit, both in the Ste100MarkCore system,
    // so those are qualified. It implements no interface of the library. It parses the file-access
    // options with the FileAccessCommandLine helper of the FileScope OTS library.
    dependency Context to PathHelpers;
    dependency Context to Ste100MarkCore_Linter::Linter;
    dependency Context to Ste100MarkCore_DiagnosticReporter::DiagnosticReporter;
    dependency Context to OtsDependencies::FileScope;
}
