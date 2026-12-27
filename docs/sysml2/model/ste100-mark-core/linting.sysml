package Ste100MarkCore_LintingSubsystem {
    public import Ste100MarkCore_Severity::*;
    public import Ste100MarkCore_Diagnostic::*;
    public import Ste100MarkCore_LintConfig::*;
    public import Ste100MarkCore_LintDictionary::*;
    public import Ste100MarkCore_LintGlossary::*;
    public import Ste100MarkCore_YamlLoader::*;
    public import Ste100MarkCore_PhraseIndex::*;
    public import Ste100MarkCore_WordFormInflector::*;
    public import Ste100MarkCore_PartOfSpeechResolver::*;
    public import Ste100MarkCore_PartOfSpeechGuesser::*;
    public import Ste100MarkCore_MarkdownProseExtractor::*;
    public import Ste100MarkCore_SentenceAnalyzer::*;
    public import Ste100MarkCore_StructuralRules::*;
    public import Ste100MarkCore_DictionaryChecker::*;
    public import Ste100MarkCore_FindingDetail::*;
    public import Ste100MarkCore_DiagnosticReporter::*;
    public import Ste100MarkCore_RuleCodes::*;
    public import Ste100MarkCore_RuleCatalog::*;
    public import Ste100MarkCore_LintConfigurationException::*;
    public import Ste100MarkCore_Linter::*;
    private import SoftwareItemMetadata::*;

    part def LintingSubsystem {
        doc /* Markdown linting through the public Linter API: configuration in code or from YAML, dictionary merge, results with an outcome, and diagnostic reporting. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ste100-mark-core/linting.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }

        part severity : Severity;
        part diagnostic : Diagnostic;
        part lintConfig : LintConfig;
        part lintDictionary : LintDictionary;
        part lintGlossary : LintGlossary;
        part yamlLoader : YamlLoader;
        part phraseIndex : PhraseIndex;
        part wordFormInflector : WordFormInflector;
        part partOfSpeechResolver : PartOfSpeechResolver;
        part partOfSpeechGuesser : PartOfSpeechGuesser;
        part markdownProseExtractor : MarkdownProseExtractor;
        part sentenceAnalyzer : SentenceAnalyzer;
        part structuralRules : StructuralRules;
        part dictionaryChecker : DictionaryChecker;
        part findingDetail : FindingDetail;
        part diagnosticReporter : DiagnosticReporter;
        part ruleCodes : RuleCodes;
        part ruleCatalog : RuleCatalog;
        part lintConfigurationException : LintConfigurationException;
        part linter : Linter;
    }
}
