# Introduction

This document provides the detailed design for the Ste100Mark, a .NET command-line
application demonstrating best practices for DEMA Consulting DotNet Tools, and for the
Ste100MarkCore library that holds its lint engine. It covers local software items (systems,
subsystems, and units) and the OTS software items they consume.

## Purpose

The purpose of this document is to describe the internal design of each software unit that
comprises the Ste100Mark and the Ste100MarkCore library. It captures data models, algorithms,
key methods, and inter-unit interactions at a level of detail sufficient for formal code review,
compliance verification, and future maintenance. A reviewer should be able to understand how
each item satisfies its requirements without reading source code. The document does not restate
requirements; it explains how they are realized.

## Scope

Local items:

- **Ste100Mark**: system, subsystem, and unit design for the command-line tool: the Program entry
  point, the Cli, SelfTest, and Utilities subsystems, and the built-in help.
- **Ste100MarkCore**: system, subsystem, and unit design for the library that holds the lint
  engine, the Linting subsystem. The library is an internal part of the tool package and is not
  yet published on its own.

Runtime OTS items (integration and usage design):

- **HelpCards**, **Microsoft.Extensions.FileSystemGlobbing**, **PartOfSpeech**, **TestResults**, and
  **YamlDotNet**.

OTS tools (integration and usage design):

- **BuildMark**, **CanvasNet**, **FileAssert**, **LintMark**, **Pandoc**, **ReqStream**, **ReviewMark**,
  **SarifMark**, **SonarMark**, **SonarScanner**, **SysML2Tools**, **TextLint**, **VersionMark**,
  **WeasyPrint**, **xUnit**, and **YamlLint**.

The following topics are out of scope:

- Design documents are not produced for the test projects or build pipeline CI configuration
- The internal design of OTS software items is excluded; only integration and usage design is documented

## Software Structure

The software structure is modeled in SysML2 under `docs/sysml2/` and rendered to the diagram
below by SysML2Tools as part of the build pipeline. The SysML2 model is the authoritative source
for the system, subsystem, and unit hierarchy. AI agents should query the SysML2 model directly
(see the `sysml2tools-query` skill) rather than parsing this diagram or the prose elsewhere in
this document. Any hand-maintained prose in this introduction that describes structure or item
relationships is illustrative and explanatory only; if it differs from the model, the model takes
precedence. The model has two systems: Ste100Mark, the command-line tool, and Ste100MarkCore, the
lint engine library that the tool uses in process. The model captures the shipped runtime
composition, including the runtime OTS items, which are modeled as parts of the system that uses
them in `docs/sysml2/model/ots.sysml`: YamlDotNet, PartOfSpeech, and FileSystemGlobbing are parts of
Ste100MarkCore, and HelpCards and TestResults are parts of Ste100Mark. The OTS tools that build,
test, and document the tool never ship; they are parts of the `Toolchain` in
`docs/sysml2/model/tools.sysml`, shown by the `ToolchainView` diagram in `docs/design/ots.md`.

![Software Structure](SoftwareStructureView.svg)

The diagram below complements the structure view by showing how data flows at run time: the
Cli subsystem parses the arguments, the Linting subsystem of the Ste100MarkCore library loads the
configuration and dictionary, extracts the prose, applies the rules, and formats the findings, and
the tool writes the text or JSON findings and returns the exit code; SelfTest runs the built-in
validation and Utilities provides safe path handling.

![Ste100Mark architecture: the ste100mark Program entry point runs the Cli subsystem, the Linting
subsystem (configuration, prose extraction, rules, and reporting) turns Markdown files and an optional
.ste100mark.yaml into text or JSON findings, an exit code, and the rule catalog, SelfTest writes TRX or
JUnit results, and Utilities supports them, built on YamlDotNet, PartOfSpeech, and
FileSystemGlobbing](architecture.svg)

## Folder Layout

- **src/** - source files and projects
  - **DemaConsulting.Ste100Mark/** - the command-line tool (system Ste100Mark)
    - **Cli/** - command-line interface subsystem, including `HelpCommand.cs` for the built-in help
    - **Help/** - built-in help cards (Markdown with front matter), embedded in the assembly
    - **SelfTest/** - self-validation subsystem
    - **Utilities/** - shared utilities subsystem
  - **DemaConsulting.Ste100Mark.Core/** - the lint engine library (system Ste100MarkCore)
    - **Linting/** - Markdown linting subsystem, with the embedded default dictionary
- **test/** - test projects
  - **DemaConsulting.Ste100Mark.Tests/** - tests of the command-line tool
  - **DemaConsulting.Ste100Mark.Core.Tests/** - tests of the library

## Document Conventions

Throughout this document:

- Class names, method names, property names, and file names appear in `monospace` font.
- The word **shall** denotes a design constraint that the implementation must satisfy.
- Section headings within each unit chapter follow a consistent structure: overview, data model,
  methods/algorithms, and interactions with other units.
- Text tables are used in preference to diagrams, which may not render in all PDF viewers.

## Companion Artifact Structure

Local software items have corresponding artifacts in parallel directory trees. The tool system
uses the folder name `ste100-mark` (source project `DemaConsulting.Ste100Mark`), and the library
system uses `ste100-mark-core` (source project `DemaConsulting.Ste100Mark.Core`):

- Requirements: `docs/reqstream/{system-name}/.../{item}.yaml` for system artifacts and deeper
  descendants such as `docs/reqstream/{system-name}/{subsystem-name}.yaml` or
  `docs/reqstream/{system-name}/{subsystem-name}/{unit-name}.yaml` (kebab-case)
- Design docs: `docs/design/{system-name}.md` for the system document, with descendants under
  `docs/design/{system-name}/...` such as `docs/design/{system-name}/{subsystem-name}.md` or
  `docs/design/{system-name}/{subsystem-name}/{unit-name}.md` (kebab-case)
- Verification design: `docs/verification/{system-name}.md` for the system document, with
  descendants under `docs/verification/{system-name}/...` using the same pattern (kebab-case)
- Source code: `src/{System}/.../{Item}.cs` (PascalCase for C#)
- Tests: `test/{System}.Tests/.../{Item}Tests.cs` (PascalCase for C#)

Runtime OTS items have integration/usage design documentation parallel to system folders:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`
- Design: `docs/design/ots/{ots-name}.md`
- Verification: `docs/verification/ots/{ots-name}.md`

OTS tools have the same artifacts under `ots/tools/`:

- Requirements: `docs/reqstream/ots/tools/{tool-name}.yaml`
- Design: `docs/design/ots/tools/{tool-name}.md`
- Verification: `docs/verification/ots/tools/{tool-name}.md`

Review-sets: defined in `.reviewmark.yaml`

## References

- Ste100Mark User Guide
- Ste100Mark Repository (<https://github.com/demaconsulting/Ste100Mark>)
