package Ste100MarkCore_RuleCatalog {
    private import SoftwareItemMetadata::*;
    private import Ste100MarkCore_RuleCodes::*;

    part def RuleCatalog {
        doc /* Static, hand-authored source of truth for every rule code the Linting subsystem can emit, exposed as machine-readable metadata (title, official/mechanical/advisory classification, suggestion kind, applicable mode(s)) and serialized as JSON for the --list-rules CLI dispatch path. */

        // Verification: verified through rule-catalog scenarios
        // Requirements: rule catalog requirements
        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Ste100Mark.Core/Linting/RuleCatalog.cs");
            testFiles = ("test/DemaConsulting.Ste100Mark.Core.Tests/Linting/RuleCatalogTests.cs");
            designFiles = ("docs/design/ste100-mark-core/linting/rule-catalog.md");
            verificationFiles = ("docs/verification/ste100-mark-core/linting.md");
            requirementFiles = ("docs/reqstream/ste100-mark-core/linting.yaml");
        }
    }

    // The catalog publishes one entry per rule code constant.
    dependency RuleCatalog to RuleCodes;
}
