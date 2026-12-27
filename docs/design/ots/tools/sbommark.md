## SbomMark

### Purpose

SbomMark (`DemaConsulting.SbomMark.MSBuild` and `DemaConsulting.SbomMark.Tool`) is chosen to give the two
packages of the repository, the tool package and the Core library package, their software bill of materials
(SBOM): a CycloneDX 1.6 and an SPDX 2.3 document that describe the package, the components it contains, and the
files it ships. Consumers of a package can use them to inventory its dependencies and match them against
vulnerability data. The library package ships the packages it references (FileScope, HelpCards, PartOfSpeech with
its embedded data sets, and YamlDotNet); the tool package ships the same through its project reference to the
library, plus TestResults. The build-time packages are listed only as components that do not ship.

### Features Used

- Generation of the SBOMs during `dotnet pack`, embedded in each package at
  `_manifest/cyclonedx_1.6/manifest.cdx.json` and `_manifest/spdx_2.3/manifest.spdx.json`
- Package verification (`sbommark verify`), which compares every file of the package with the files
  that the SBOM lists
- Conformance checking (`sbommark check --profile ntia-2021`), which evaluates the SBOM against the
  NTIA 2021 minimum elements
- Extraction (`sbommark extract`), which writes the embedded SBOMs as standalone files that carry the
  SHA-512 of the package, for the release assets
- The dependency report (`sbommark report`), which lists the shipped and the build-time components for
  the Build Notes
- Built-in self-validation suite (`--validate`)

### Integration Pattern

The MSBuild extension is a build-time package reference of both packable projects
(`PrivateAssets="all"`), so it never becomes a dependency of a package. The identity of each package in the SBOM
comes from the nuspec of the package, and its supplier defaults to the package authors. The settings that both
packages share are in `src/Directory.Build.props`: it sets `SbomMarkConformance` to `ntia-2021`, so that
`dotnet pack` evaluates the same conformance profile as the CI gate, and it sets `SbomMarkRandomIdentity` to `true`
and `SbomMarkNamespaceBaseUri` to `https://github.com/demaconsulting/Ste100Mark/sbom`, so that every pack gives its
SBOMs a random SPDX document namespace and CycloneDX serial number under a namespace base that the repository
owns: the default identity, derived from the package name and version, would be shared by the different packages
of the three CI operating systems and by every rebuild of a version. It also lists `SBM3046` and `SBM3049` in
`WarningsNotAsErrors`, so that a stale license review stays a visible warning and does not fail a dependency bump.
None of the shipped dependencies needs a reviewed license conclusion for the NTIA 2021 gate, so the repository
declares no `SbomMarkConclude` item; the informational BSI TR-03183-2 status lists the components that have no
concluded license.

The `sbommark` command is also consumed as a dotnet tool restored from the tool manifest. The CI
build job runs `dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`
before the build. After `dotnet pack` it takes the package of each project in
`src/DemaConsulting.Ste100Mark/bin/Release` and `src/DemaConsulting.Ste100Mark.Core/bin/Release` and, for each
one, runs `dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`, which
fail the build on any finding. It then runs `dotnet sbommark extract <package> --output <folder>` into the same
folder and checks each extracted SPDX SBOM against the NTIA 2021 profile too. A further informational step runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package and never fails the job.
The build job then runs `dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`, which
asserts that each package contains both SBOMs and that the extraction wrote one
`DemaConsulting.Ste100Mark[.Core].<version>.cdx.json` and one `.spdx.json` for each package, and stores the
results as OTS evidence. The job uploads the extracted files with the packages, so that the release attaches
them as assets. The documentation job runs `dotnet sbommark report <package> --build-dependencies` on the
tool package of the Windows build, which ships the Core library and its dependencies, and includes the result in
the Build Notes; its FileAssert `build-notes` assertions check that the report lists the build-time components.
Each invocation is a single process call with no persistent state.
