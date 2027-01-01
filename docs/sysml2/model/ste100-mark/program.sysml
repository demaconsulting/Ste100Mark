package Ste100Mark_Program {
    private import SoftwareItemMetadata::*;
    private import Ste100Mark_Context::*;
    private import Ste100Mark_HelpCommand::*;
    private import Ste100Mark_Validation::*;

    part def Program {
        doc /* Entry point and execution orchestrator. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark/Program.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Tests/ProgramTests.cs");
            designFiles = ("docs/design/ste100-mark/program.md");
            verificationFiles = ("docs/verification/ste100-mark/program.md");
            requirementFiles = ("docs/reqstream/ste100-mark/program.yaml");
        }
    }

    // Program answers the help command through HelpCommand, reads parsed flags and writes output
    // through Context, prints the rule catalog, runs self-validation, and dispatches the default
    // path to the public API of the library: it creates a Linter from the options, writes the
    // report that the DiagnosticReporter formats, maps the outcome to the exit code, and treats a
    // LintConfigurationException as an expected error. It reads the configuration through a trusted scope of the
    // FileScope OTS library, creates the content scope of the file-access options, and prints their help lines.
    // The Linter, the DiagnosticReporter, the
    // LintConfigurationException and the RuleCatalog are units of the Ste100MarkCore system, so they
    // are qualified.
    dependency Program to HelpCommand;
    dependency Program to Context;
    dependency Program to Ste100MarkCore_Linter::Linter;
    dependency Program to Ste100MarkCore_DiagnosticReporter::DiagnosticReporter;
    dependency Program to Ste100MarkCore_LintConfigurationException::LintConfigurationException;
    dependency Program to Ste100MarkCore_RuleCatalog::RuleCatalog;
    dependency Program to Validation;
    dependency Program to OtsDependencies::FileScope;
}
