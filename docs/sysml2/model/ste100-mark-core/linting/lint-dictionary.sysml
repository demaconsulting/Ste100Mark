package Ste100MarkCore_LintDictionary {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;
    private import Ste100MarkCore_LintConfig::*;
    private import Ste100MarkCore_LintConfigurationException::*;

    part def LintDictionary {
        doc /* Effective merged dictionary built from embedded, project, and inline vocabulary sources. */

        // Verification: verified through dictionary scenarios
        // Requirements: dictionary requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/LintDictionary.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/DefaultDictionary.yaml");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintDictionaryTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/lint-dictionary.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }

    // LintDictionary merges the dictionary configuration from LintConfig with the
    // YAML dictionary files it deserializes, and resolves the dictionary file path with FileScope.
    dependency LintDictionary to LintConfig;
    dependency LintDictionary to LintConfigurationException;
    dependency LintDictionary to OtsDependencies::YamlDotNet;
    dependency LintDictionary to OtsDependencies::FileScope;
}
