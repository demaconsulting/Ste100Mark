package Ste100MarkCore_LintConfig {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;
    private import Ste100MarkCore_Severity::*;

    part def LintConfig {
        doc /* YAML-backed lint configuration model; resolves per-file mode, rules, and dictionary allowances via profiles. */

        // Verification: verified through configuration scenarios
        // Requirements: configuration, profiles, and file selection requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/LintConfig.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintConfigTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/lint-config.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }

    // LintConfig binds YAML into configuration, resolves profile globs, and configures
    // advisory rule severity.
    dependency LintConfig to OtsDependencies::YamlDotNet;
    dependency LintConfig to OtsDependencies::FileSystemGlobbing;
    dependency LintConfig to Severity;
}
