package Ste100MarkCore_LintConfigurationException {
    private import SoftwareItemMetadata::*;

    part def LintConfigurationException {
        doc /* Public exception type that the library raises for a problem in a configuration, a dictionary, a glossary, or a file pattern, with the file, the line, and the column where they are known. */

        // Verification: verified through the configuration-error scenarios of the Linting subsystem
        // Requirements: configuration-error requirements of the Linting subsystem
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/LintConfigurationException.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LinterLibraryTests.cs", "test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintConfigTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/lint-configuration-exception.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting/lint-configuration-exception.yaml");
        }

        attribute filePath : ScalarValues::String;
        attribute line : ScalarValues::Integer;
        attribute column : ScalarValues::Integer;
    }
}
