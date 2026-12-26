package Ste100MarkCore_LintConfig {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;
    private import Ste100MarkCore_LintConfigurationException::*;
    private import Ste100MarkCore_Severity::*;

    part def LintConfig {
        doc /* Public lint configuration model that a caller builds in code or loads from a YAML file or YAML text; resolves per-file mode, rules, and dictionary allowances via profiles. The section types of the model are documented with it. */

        // Verification: verified through configuration scenarios
        // Requirements: configuration, profiles, and file selection requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/LintConfig.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/LintConfigSections.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/LintConfigYaml.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintConfigTests.cs", "test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintConfigApiTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/lint-config.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml", "docs/reqstream/ste100-mark-core/linting/lint-config.yaml");
        }
    }

    // LintConfig binds YAML into configuration, resolves profile globs, configures advisory rule
    // severity, and raises LintConfigurationException for an invalid file or glob.
    dependency LintConfig to OtsDependencies::YamlDotNet;
    dependency LintConfig to OtsDependencies::FileScope;
    dependency LintConfig to Severity;
    dependency LintConfig to LintConfigurationException;
}
