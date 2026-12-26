package Ste100MarkCore_WordFormInflector {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;

    part def WordFormInflector {
        doc /* Generates the inflected spellings of a dictionary term and inflects replacement words to a given form. */

        // Verification: verified through verb, noun, phrasal-verb, and unsafe-case scenarios
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/WordFormInflector.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/WordFormInflectorTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/word-form-inflector.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }

    // The inflector confirms generated word forms against the OTS tagger lexicon.
    dependency WordFormInflector to OtsDependencies::PartOfSpeech;
}
