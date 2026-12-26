## ApiMark Verification

This document provides the verification evidence for the ApiMark OTS software item. Requirements for
this OTS item are defined in the ApiMark OTS Software Requirements document.

### Required Functionality

DemaConsulting.ApiMark.MSBuild generates the API reference of the Ste100MarkCore library as Markdown
pages from the assembly and its XML documentation comments during the build, places the pages under
`api/` in the NuGet package of the library, and fails the build when a public item has no
documentation. A package that holds the landing page, the namespace pages, the page of the main type, and a
large number of pages confirms that the package build ran ApiMark and packed its output.

### Verification Approach

ApiMark has no self-validation command and no results of its own, so it is verified by FileAssert, the
document assertion tool, which inspects the product of ApiMark. The `build` job of the CI pipeline packs
the library with `dotnet pack` and then runs `dotnet fileassert --results
artifacts/fileassert-package-<os>.trx package`. The `package` tag selects the three package tests for ApiMark
and the package contents test of `.fileassert.yaml`, which open the packed `DemaConsulting.Ste100Mark.Core` NuGet
package as a ZIP file (and, for the enforcement test, the project file of the library) and assert
its content. The results are written to a TRX file that ReqStream consumes when it enforces the requirement.
The assertion runs against the package that the build produced, so it runs on every operating system of the
build matrix, and it is not repeated by the unit tests of the projects.

The enforcement of the documentation is verified by the build itself: the project treats a compiler warning
for a missing documentation comment as an error and sets `ApiMarkEnforceDocs` to `Public` with the severity
`Error`, so a build with an undocumented public item fails and no package is produced for the assertion to
open. The failing build was also shown once, by removing one summary and building.

### Test Scenarios

#### ApiMark_NuGetPackageContainsDocs

**Scenario**: FileAssert opens the packed `DemaConsulting.Ste100Mark.Core` package, which the build job
produced after `dotnet pack`, and asserts that it holds exactly one `api/api.md` page that names the
`DemaConsulting.Ste100Mark.Core.Linting` namespace, and exactly one page for each of the namespaces
`DemaConsulting.Ste100Mark.Core.Linting` and `DemaConsulting.Ste100Mark.Core.Help`.

**Expected**: The package has the landing page and the namespace pages under `api/`. A package without the
generated reference fails the assertion, which makes the build job fail.

**Requirement coverage**: `Ste100Mark-OTS-ApiMark-Packaging`.

#### ApiMark_GeneratesTypeAndMemberPages

**Scenario**: FileAssert opens the same package and asserts that it holds exactly one page for the `Linter`
type, and exactly one page for its `LintFiles` member, that both pages name `LintFiles`, and that at least a
set minimum number of Markdown pages exist below `api/`.

**Expected**: ApiMark wrote the pages of the types and of their members, and not only the namespace pages.

**Requirement coverage**: `Ste100Mark-OTS-ApiMark`.

#### ApiMark_EnforcesDocsAndPackageBuilt

**Scenario**: FileAssert reads the project file of the library and asserts that it sets `ApiMarkEnforceDocs` to
`Public` and `ApiMarkEnforceDocsSeverity` to `Error`, and asserts that the packed library package exists. The
package is the product of the build job, which packs the library only after a build that passed. This is CI
evidence and not a test of ApiMark with an undocumented item: a build with an undocumented public item fails and
writes no package, so the assertion on the package cannot pass.

**Expected**: The enforcement is on for the public API and its severity is an error, and the build that passed
the enforcement produced the package.

**Requirement coverage**: `Ste100Mark-OTS-ApiMark-EnforceDocs`.
