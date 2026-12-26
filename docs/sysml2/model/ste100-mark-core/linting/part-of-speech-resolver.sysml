package Ste100MarkCore_PartOfSpeechResolver {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;
    private import Ste100MarkCore_SentenceAnalyzer::*;

    part def PartOfSpeechResolver {
        doc /* Resolves noun/verb/adjective/adverb usage and preserves confident determiner evidence for a dictionary term match by classifying its sentence with the PartOfSpeech tagger. */

        // Verification: verified through part-of-speech resolution scenarios
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/PartOfSpeechResolver.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/IPartOfSpeechResolver.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/PartOfSpeechResolverTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/part-of-speech-resolver.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting/part-of-speech-resolver.yaml");
        }
    }

    // The resolver tags sentences with the OTS tagger and reuses the sentence split pattern
    // of SentenceAnalyzer to find sentence boundaries.
    dependency PartOfSpeechResolver to OtsDependencies::PartOfSpeech;
    dependency PartOfSpeechResolver to SentenceAnalyzer;
}
