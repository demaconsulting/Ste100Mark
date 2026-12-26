package Ste100MarkCore_Linter {
    private import SoftwareItemMetadata::*;
    private import OtsDependencies::*;
    private import Ste100MarkCore_Diagnostic::*;
    private import Ste100MarkCore_DiagnosticReporter::*;
    private import Ste100MarkCore_DictionaryChecker::*;
    private import Ste100MarkCore_FindingDetail::*;
    private import Ste100MarkCore_LintConfig::*;
    private import Ste100MarkCore_LintDictionary::*;
    private import Ste100MarkCore_LintGlossary::*;
    private import Ste100MarkCore_MarkdownProseExtractor::*;
    private import Ste100MarkCore_PartOfSpeechResolver::*;
    private import Ste100MarkCore_PhraseIndex::*;
    private import Ste100MarkCore_Severity::*;
    private import Ste100MarkCore_StructuralRules::*;

    part def Linter {
        doc /* End-to-end lint orchestrator and the subsystem's single externally called entry point; it takes its run inputs and output channels from the host through the internal ILintRunContext interface. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/Linter.cs", "src/DemaConsulting.Ste100Mark.Core/Linting/ILintRunContext.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/LinterTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/linter.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }

    // The Linter orchestrates a run: it reads inputs from the host through ILintRunContext,
    // loads configuration, dictionary, and glossary, extracts prose, runs both rule engines,
    // and reports the results, using Severity to compute the exit code.
    dependency Linter to LintConfig;
    dependency Linter to LintDictionary;
    dependency Linter to LintGlossary;
    dependency Linter to PhraseIndex;
    dependency Linter to PartOfSpeechResolver;
    dependency Linter to MarkdownProseExtractor;
    dependency Linter to StructuralRules;
    dependency Linter to DictionaryChecker;
    dependency Linter to FindingDetail;
    dependency Linter to Diagnostic;
    dependency Linter to DiagnosticReporter;
    dependency Linter to Severity;
    dependency Linter to OtsDependencies::FileSystemGlobbing;
}
