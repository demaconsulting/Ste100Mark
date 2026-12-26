package Ste100MarkCore_SentenceAnalyzer {
    private import SoftwareItemMetadata::*;
    private import Ste100MarkCore_MarkdownProseExtractor::*;

    part def SentenceAnalyzer {
        doc /* Splits prose into sentences and counts words using the implemented STE100 counting rules. */

        // Verification: verified through sentence-analysis scenarios
        // Requirements: word-limit requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/SentenceAnalyzer.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/SentenceAnalyzerTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/sentence-analyzer.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }

    // Word counting masks inline code with the shared regex of MarkdownProseExtractor.
    dependency SentenceAnalyzer to MarkdownProseExtractor;
}
