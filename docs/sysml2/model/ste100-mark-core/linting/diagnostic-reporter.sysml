package Ste100MarkCore_DiagnosticReporter {
    private import SoftwareItemMetadata::*;
    private import Ste100MarkCore_Diagnostic::*;
    private import Ste100MarkCore_FindingDetail::*;
    private import Ste100MarkCore_Severity::*;

    part def DiagnosticReporter {
        doc /* Formats aggregated lint diagnostics as text lines, a single JSON document, or a single detailed JSON document, and selects the format from the OutputFormat of the host. */

        // Verification: verified through output-format scenarios
        // Requirements: output-format requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/DiagnosticReporter.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/OutputFormat.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/DiagnosticReporterTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/diagnostic-reporter.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }

    // The reporter writes through the host's ILintRunContext and formats Diagnostic payloads,
    // severity counts, and the FindingDetail objects of the detailed format.
    dependency DiagnosticReporter to Diagnostic;
    dependency DiagnosticReporter to FindingDetail;
    dependency DiagnosticReporter to Severity;
}
