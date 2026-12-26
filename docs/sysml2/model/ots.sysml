package OtsDependencies {
    private import SoftwareItemMetadata::*;

    doc /* Off-the-shelf (OTS) runtime dependencies that ship with Ste100Mark. */

    part def YamlDotNet {
        doc /* YAML deserialization library used to parse lint configuration and dictionary files. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/yamldotnet.md");
            verificationFiles = ("docs/verification/ots/yamldotnet.md");
            requirementFiles = ("docs/reqstream/ots/yamldotnet.yaml");
        }
    }

    part def PartOfSpeech {
        doc /* Statistical part-of-speech tagger (DemaConsulting.PartOfSpeech) used to resolve the part of speech of dictionary term matches. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/part-of-speech.md");
            verificationFiles = ("docs/verification/ots/part-of-speech.md");
            requirementFiles = ("docs/reqstream/ots/part-of-speech.yaml");
        }
    }

    part def FileScope {
        doc /* File selection and path resolution library (DemaConsulting.FileScope) used to select files from ordered glob patterns, to match profile globs, to resolve paths against a base folder, and, through its public Scope type, to read the files of a lint run. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/file-scope.md");
            verificationFiles = ("docs/verification/ots/file-scope.md");
            requirementFiles = ("docs/reqstream/ots/file-scope.yaml");
        }
    }

    part def HelpCards {
        doc /* Built-in help library (DemaConsulting.HelpCards) used to serve the help command of the tool and the help source of the Ste100MarkCore library from embedded help cards. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/help-cards.md");
            verificationFiles = ("docs/verification/ots/help-cards.md");
            requirementFiles = ("docs/reqstream/ots/help-cards.yaml");
        }
    }

    part def TestResults {
        doc /* Test results library (DemaConsulting.TestResults) used to collect self-validation results and write them as TRX or JUnit XML. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/test-results.md");
            verificationFiles = ("docs/verification/ots/test-results.md");
            requirementFiles = ("docs/reqstream/ots/test-results.yaml");
        }
    }
}
