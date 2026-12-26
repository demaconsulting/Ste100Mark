package Ste100MarkCore_MarkdownProseExtractor {
    private import SoftwareItemMetadata::*;

    part def MarkdownProseExtractor {
        doc /* Extracts lintable prose segments from Markdown while skipping code and link targets. */

        // Verification: verified through extraction scenarios
        // Requirements: word-limit and extraction-related requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/MarkdownProseExtractor.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/MarkdownProseExtractorTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/markdown-prose-extractor.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }
}
