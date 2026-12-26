package Ste100MarkCore_DiagnosticReporter {
    private import SoftwareItemMetadata::*;
    private import Ste100MarkCore_Diagnostic::*;
    private import Ste100MarkCore_FindingDetail::*;
    private import Ste100MarkCore_Severity::*;

    part def DiagnosticReporter {
        doc /* Public report writer: formats a lint result as text lines, a single JSON document, or a single detailed JSON document from the OutputFormat and the other options of the caller, and is the only place where the reports are formatted, for the tool and for library hosts. */

        // Verification: verified through output-format scenarios
        // Requirements: output-format requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/DiagnosticReporter.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/OutputFormat.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/ReportOptions.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/DiagnosticReporterTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/diagnostic-reporter.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting/diagnostic-reporter.yaml");
        }
    }

    // The reporter formats the Diagnostic payloads, the severity counts, and the FindingDetail
    // objects of the detailed format that a result carries, and returns or writes the report.
    dependency DiagnosticReporter to Diagnostic;
    dependency DiagnosticReporter to FindingDetail;
    dependency DiagnosticReporter to Severity;
}
