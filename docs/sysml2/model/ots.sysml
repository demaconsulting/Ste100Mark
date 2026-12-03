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

    part def FileSystemGlobbing {
        doc /* Glob matching library used to resolve include/exclude and mode-override patterns. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/file-system-globbing.md");
            verificationFiles = ("docs/verification/ots/file-system-globbing.md");
            requirementFiles = ("docs/reqstream/ots/file-system-globbing.yaml");
        }
    }

    part def HelpCards {
        doc /* Built-in help library (DemaConsulting.HelpCards) used to serve the help command from embedded help cards. */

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
