package Ste100MarkCore_FindingDetail {
    private import SoftwareItemMetadata::*;
    private import Ste100MarkCore_Diagnostic::*;
    private import Ste100MarkCore_MarkdownProseExtractor::*;
    private import Ste100MarkCore_PartOfSpeechResolver::*;
    private import Ste100MarkCore_SentenceAnalyzer::*;

    part def FindingDetail {
        doc /* Builds the detail object of a dictionary finding for the detailed JSON format: location, sentence, context lines, match and tagger evidence, confidence class, and suppression hints. */

        // Verification: verified through detail-building, confidence-table, and suppression-hint scenarios
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/FindingDetail.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/FindingDetailTests.cs", "test/DemaConsulting.Ste100Mark.Core.Tests/Linting/DictionaryCheckerDetailTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/finding-detail.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting/finding-detail.yaml");
        }
    }

    // Detail is built from a Diagnostic and its prose segment, splits sentences with
    // SentenceAnalyzer, and uses the tagger confidence threshold of PartOfSpeechResolver.
    dependency FindingDetail to Diagnostic;
    dependency FindingDetail to MarkdownProseExtractor;
    dependency FindingDetail to PartOfSpeechResolver;
    dependency FindingDetail to SentenceAnalyzer;
}
