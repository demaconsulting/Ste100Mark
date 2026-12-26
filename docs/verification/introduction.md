# Introduction

This document provides the verification design for the Ste100Mark, a .NET command-line
application demonstrating best practices for DEMA Consulting DotNet Tools, and for the
Ste100MarkCore library that holds its lint engine.

## Purpose

The purpose of this document is to describe how each requirement for the Ste100Mark and the
Ste100MarkCore library is
verified. For every software item — system, subsystem, and unit — this document names the
verification approach, identifies the test scenarios (including boundary conditions and error
paths), describes what is mocked or stubbed, and maps each requirement to at least one named
test scenario. The document does not restate design; it explains how the design is proven correct.

## Scope

This document covers the verification design for the following software items:

**Local items:**

- **Ste100Mark** — system, subsystem, and unit verification of the command-line tool:
  - **Program** — entry point and execution orchestrator
  - **Cli** subsystem
    - **Context** — argument parser and I/O owner
    - **HelpCommand** — built-in help command
  - **SelfTest** subsystem
    - **Validation** — self-validation test runner
  - **Utilities** subsystem
    - **PathHelpers** — safe path combination utilities
- **Ste100MarkCore** — system and subsystem verification of the lint engine library:
  - **Linting** subsystem, with its units verified together in the subsystem verification
    - **PartOfSpeechResolver** — PartOfSpeech-based noun, verb, adjective, adverb, and resolver-only determiner
      resolution

**Runtime OTS items:**

- **HelpCards** — built-in help library
- **Microsoft.Extensions.FileSystemGlobbing** — glob pattern matching library
- **PartOfSpeech** — part-of-speech tagging library
- **TestResults** — test results library
- **YamlDotNet** — YAML parsing library

**OTS tools:**

- **BuildMark** — build-notes documentation tool
- **CanvasNet** — diagram rendering Pandoc filter and image tool
- **FileAssert** — document assertion tool
- **LintMark** — Markdown lint and auto-fix tool
- **Pandoc** — Markdown-to-HTML conversion tool
- **ReqStream** — requirements traceability tool
- **ReviewMark** — file review enforcement tool
- **SarifMark** — SARIF report conversion tool
- **SonarMark** — SonarCloud quality report tool
- **SonarScanner** — SonarCloud static analysis submission tool
- **SysML2Tools** — architecture model validation and diagram rendering tool
- **TextLint** — spell-checking tool
- **VersionMark** — tool-version documentation tool
- **WeasyPrint** — HTML-to-PDF conversion tool
- **xUnit** — unit-testing framework
- **YamlLint** — YAML lint and auto-fix tool

The following topics are out of scope:

- Verification documents are not produced for the test projects themselves — they are the
  means of verification, not subjects of it
- Build pipeline CI configuration is excluded
- The internal implementation of OTS software items is excluded; only integration and usage
  are verified

## Folder Layout

The test folder structure mirrors the source subsystem breakdown:

```text
test/
├── DemaConsulting.Ste100Mark.Tests/       — unit and integration tests of the command-line tool
└── DemaConsulting.Ste100Mark.Core.Tests/  — unit and system tests of the lint engine library
```

## Companion Artifact Structure

In-house items have corresponding artifacts in parallel directory trees. The tool system uses the
folder name `ste100-mark` (source project `DemaConsulting.Ste100Mark`), and the library system uses
`ste100-mark-core` (source project `DemaConsulting.Ste100Mark.Core`):

- Requirements: `docs/reqstream/{system-name}/.../{item}.yaml` for system artifacts and deeper
  descendants such as `docs/reqstream/{system-name}/{subsystem-name}.yaml` or
  `docs/reqstream/{system-name}/{subsystem-name}/{unit-name}.yaml` (kebab-case)
- Design docs: `docs/design/{system-name}.md` for the system document, with descendants under
  `docs/design/{system-name}/...` such as `docs/design/{system-name}/{subsystem-name}.md` or
  `docs/design/{system-name}/{subsystem-name}/{unit-name}.md` (kebab-case)
- Verification design: `docs/verification/{system-name}.md` for the system document, with
  descendants under `docs/verification/{system-name}/...` such as
  `docs/verification/{system-name}/{subsystem-name}.md` or
  `docs/verification/{system-name}/{subsystem-name}/{unit-name}.md` (kebab-case)
- Source code: `src/{System}/.../{Item}.cs` (PascalCase for C#)
- Tests: `test/{System}.Tests/.../{Item}Tests.cs` (PascalCase for C#)

Runtime OTS items have parallel artifacts in:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml` (kebab-case)
- Verification: `docs/verification/ots/{ots-name}.md` (kebab-case)

OTS tools have parallel artifacts in:

- Requirements: `docs/reqstream/ots/tools/{tool-name}.yaml` (kebab-case)
- Verification: `docs/verification/ots/tools/{tool-name}.md` (kebab-case)

Review-sets: defined in `.reviewmark.yaml`

## References

- Ste100Mark Software Design Document
- Ste100Mark releases (<https://github.com/demaconsulting/Ste100Mark/releases>)
