## TestResults Verification

This document provides the verification evidence for the TestResults OTS software item.
Requirements for this OTS item are defined in the TestResults OTS Software Requirements document.

### Required Functionality

TestResults (`Ste100Mark-OTS-TestResults`) shall write the self-validation results that the
`Validation` unit collects to a TRX file or a JUnit XML file.

### Verification Approach

TestResults is a runtime library with no self-validation mode, so it is verified by integration test
evidence from the tests of the tool, which run self-validation with the real package and check the
written results files.

### Test Scenarios

**TRX Results**: Self-validation with a `.trx` results path writes a TRX file. This scenario is tested by
`Validation_Run_WithTrxResultsFile_WritesTrxFile`.

**JUnit Results**: Self-validation with a `.xml` results path writes a JUnit XML file. This scenario is
tested by `Validation_Run_WithXmlResultsFile_WritesXmlFile`.
