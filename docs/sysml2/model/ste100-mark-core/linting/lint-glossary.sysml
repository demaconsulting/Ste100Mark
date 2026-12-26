package Ste100MarkCore_LintGlossary {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;
    private import Ste100MarkCore_LintConfig::*;
    private import Ste100MarkCore_LintConfigurationException::*;
    private import Ste100MarkCore_LintDictionary::*;

    part def LintGlossary {
        doc /* Loads, merges, and validates the project glossary and deprecated terms, and builds the part-of-speech tagger glossary. */

        // Verification: verified through glossary loading, conflict, and path-resolution scenarios
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/LintGlossary.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintGlossaryTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/lint-glossary.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting/lint-glossary.yaml");
        }
    }

    // LintGlossary reads glossary settings from LintConfig, checks conflicts against the
    // effective LintDictionary, parses YAML, builds the tagger glossary, and resolves glob
    // patterns through Linter.ResolvePatterns and literal paths through FileScope. Linter imports
    // LintGlossary, so Linter is qualified.
    dependency LintGlossary to LintConfig;
    dependency LintGlossary to LintDictionary;
    dependency LintGlossary to LintConfigurationException;
    dependency LintGlossary to OtsDependencies::YamlDotNet;
    dependency LintGlossary to OtsDependencies::PartOfSpeech;
    dependency LintGlossary to OtsDependencies::FileScope;
    dependency LintGlossary to Ste100MarkCore_Linter::Linter;
}
