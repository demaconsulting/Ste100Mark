package Ste100MarkCore_YamlLoader {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;

    part def YamlLoader {
        doc /* Reads YAML text with the SharpYaml parser into a tree of scalar, sequence, and mapping nodes under fixed limits, and binds the nodes to the values of the configuration, dictionary, and glossary files with the rules that those files have always followed. */

        // Verification: verified through reading, binding, limit, and failure-order scenarios
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/YamlLoader.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/YamlBinder.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/YamlLoaderTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/yaml-loader.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting/yaml-loader.yaml");
        }
    }

    // YamlLoader is the only unit that calls the SharpYaml parser. Its failures are YamlException objects that
    // LintConfig, LintDictionary, and LintGlossary wrap in LintConfigurationException.
    dependency YamlLoader to OtsDependencies::SharpYaml;
}
