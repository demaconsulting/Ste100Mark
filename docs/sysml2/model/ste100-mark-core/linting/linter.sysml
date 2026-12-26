package Ste100MarkCore_Linter {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;
    private import Ste100MarkCore_Diagnostic::*;
    private import Ste100MarkCore_DiagnosticReporter::*;
    private import Ste100MarkCore_DictionaryChecker::*;
    private import Ste100MarkCore_FindingDetail::*;
    private import Ste100MarkCore_LintConfig::*;
    private import Ste100MarkCore_LintConfigurationException::*;
    private import Ste100MarkCore_LintDictionary::*;
    private import Ste100MarkCore_LintGlossary::*;
    private import Ste100MarkCore_MarkdownProseExtractor::*;
    private import Ste100MarkCore_PartOfSpeechResolver::*;
    private import Ste100MarkCore_PhraseIndex::*;
    private import Ste100MarkCore_Severity::*;
    private import Ste100MarkCore_StructuralRules::*;

    part def Linter {
        doc /* Public entry point of the library: an immutable, thread-safe linter that is created from a configuration (in code, from a file, or from YAML text) and options, lints Markdown strings and files, and returns a result with the diagnostics, the counts, and the outcome. The result and option types are documented with it. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/Linter.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/LinterOptions.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/LintResult.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LinterTests.cs", "test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LinterLibraryTests.cs", "test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintResultTests.cs", "test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintRunHost.cs", "test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LintConfigApiTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/linter.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting/linter.yaml");
        }
    }

    // The Linter is created once: it copies the LintConfig, loads the glossary and the dictionary, and
    // builds the part-of-speech resolver. Each lint call selects or receives the documents, extracts
    // prose, runs both rule engines, and returns the diagnostics with the outcome computed from the
    // Severity of each finding. Problems in the inputs are raised as LintConfigurationException.
    // DiagnosticReporter is not a dependency: a host formats the result with it.
    dependency Linter to LintConfig;
    dependency Linter to LintConfigurationException;
    dependency Linter to LintDictionary;
    dependency Linter to LintGlossary;
    dependency Linter to PhraseIndex;
    dependency Linter to PartOfSpeechResolver;
    dependency Linter to MarkdownProseExtractor;
    dependency Linter to StructuralRules;
    dependency Linter to DictionaryChecker;
    dependency Linter to FindingDetail;
    dependency Linter to Diagnostic;
    dependency Linter to Severity;
    dependency Linter to OtsDependencies::FileScope;
}
