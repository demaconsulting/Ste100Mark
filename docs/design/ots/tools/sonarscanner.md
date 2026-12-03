## SonarScanner

This document describes the integration and usage design for the `SonarScanner` OTS software item.

### Purpose

SonarScanner for .NET (`dotnet-sonarscanner`) is chosen to submit the static analysis and code coverage
of each CI build to SonarCloud, whose quality gate SonarMark reports in the Code Quality document.

### Features Used

- Analysis begin and end steps around the build and test run (`begin`, `end`)
- OpenCover coverage import (`sonar.cs.opencover.reportsPaths`)
- Report-task file with the identifier of the submitted analysis (`.sonarqube/**/report-task.txt`)

### Integration Pattern

SonarScanner is consumed as a dotnet tool restored from the tool manifest. The build job runs
`dotnet dotnet-sonarscanner begin` before the build, and `dotnet dotnet-sonarscanner end` after the tests.
The tool has no self-validation, so FileAssert checks after the `end` step that the scanner wrote its
report-task file with a `ceTaskId=` entry, and records the result in
`artifacts/fileassert-sonarscanner-{os}.trx`.
