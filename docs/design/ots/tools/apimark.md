## ApiMark

This document describes the integration and usage design for the `ApiMark` OTS software item (the
`DemaConsulting.ApiMark.MSBuild` NuGet package).

### Purpose

ApiMark is chosen to generate the API reference of the Ste100MarkCore library. It reads the assembly and
its XML documentation comments at build time and writes one Markdown page for each namespace, type, and
member of the public API. The pages let a library consumer, and an AI agent that works for one, find the
contract of each public item without reading the source. ApiMark also fails the build when a public item has
no documentation, so the reference cannot fall behind the code.

### Features Used

- **`ApiMarkPackDocs`** - places the generated pages under `api/` in the NuGet package of the library.
- **`ApiMarkVisibility`** - set to `Public`, so only the public API is documented.
- **`ApiMarkEnforceDocs`** and **`ApiMarkEnforceDocsSeverity`** - set to `Public` and `Error`, so a public item
  without a documentation comment fails the build.
- **`ApiMarkLibraryDescriptionFile`** - the file `src/DemaConsulting.Ste100Mark.Core/ApiMark/LibraryDescription.md`
  supplies the text of the landing page (`api/api.md`).
- **`NamespaceDoc` classes** - one internal static class in each namespace (`Linting/NamespaceDoc.cs` and
  `Help/NamespaceDoc.cs`) carries the documentation comment that becomes the text of the namespace page,
  so the text stays next to the code.

### Integration Pattern

ApiMark is consumed as a `PackageReference` of the Ste100MarkCore library project with `PrivateAssets` set to
`All`, so it is a build-time dependency only and is not a dependency of the library package. The properties
above are set in the project file of the library. On every build the package generates the reference into the
`api/` folder of the library project, and `dotnet pack` places the pages in the package. The `api/` folder is
generated output: it is ignored by git and by the Markdown and spelling linters, no review-set lists it, and
nobody edits it by hand.

Together with the compiler warning for a missing summary, which the project treats as an error, the enforcement
setting means that every public item has a documentation comment before the package can be built. The tool
project does not use ApiMark. The package has a plain version in the project file; an update is checked against this
document and the verification evidence.

The CI `build` job asserts the packed library with FileAssert after `dotnet pack`: the package contains the
landing page, the page of each namespace, the page of the `Linter` type, and a minimum number of pages. That
assertion is the verification evidence for this item (see the ApiMark verification document).
