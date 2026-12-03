## SonarScanner Verification

This document provides the verification evidence for the SonarScanner OTS software item. Requirements
for this OTS item are defined in the SonarScanner OTS Software Requirements document.

### Required Functionality

dotnet-sonarscanner submits the static analysis and coverage of each CI build to SonarCloud. The build
job wraps the build and test run in its `begin` and `end` steps.

### Verification Approach

SonarScanner has no self-validation mode. After the `end` step, the build job runs
`dotnet fileassert --results artifacts/fileassert-sonarscanner-{os}.trx sonarscanner`, which checks that
the scanner wrote `.sonarqube/**/report-task.txt` with the identifier of the submitted analysis task. The
SonarMark report in the Code Quality document then shows the analysis that SonarCloud received.

### Test Scenarios

#### SonarScanner_AnalysisSubmitted

**Scenario**: FileAssert checks the report-task file that the scanner writes after the `end` step.

**Expected**: Exactly one report-task file exists and it contains a `ceTaskId=` entry.

**Requirement coverage**: `Ste100Mark-OTS-SonarScanner-Analysis`.
