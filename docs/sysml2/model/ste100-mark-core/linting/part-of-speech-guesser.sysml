package Ste100MarkCore_PartOfSpeechGuesser {
    private import SoftwareItemMetadata::*;

    part def PartOfSpeechGuesser {
        doc /* Deterministic regex/rule-based heuristic deciding whether an -ing word is a verb or a gerund/adjective. */

        // Test: verified through -ing form scenarios
        // Verification: verified through -ing form scenarios
        // Requirements: -ing form requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/PartOfSpeechGuesser.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/StructuralRulesTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/part-of-speech-guesser.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }
}
