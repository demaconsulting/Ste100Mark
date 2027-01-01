# OTS Software Integration Design

This document provides the integration and usage design for all Off-The-Shelf (OTS) software
items used by the Ste100Mark.

## Scope

OTS items are third-party libraries and tools consumed by the project. This document covers the
integration pattern and usage design for each item. The internal design of OTS items is out of
scope; only how this project integrates and uses each item is documented.

## Runtime OTS Items

Runtime OTS items are linked into the tool and the library and ship with them. They are parts of the system that
uses them in `docs/sysml2/model/ots.sysml`, and each unit that uses one declares a dependency on
it. HelpCards and TestResults belong to the Ste100Mark system, and HelpCards also belongs to the Ste100MarkCore
system, because the library embeds its own help cards; PartOfSpeech and SharpYaml belong to
the Ste100MarkCore system, and reach the tool through the Ste100MarkCore assembly. FileScope belongs to both
systems, because the tool uses it directly for the file-access options of the command line and the library
uses it for every file that it reads:

- FileScope (*file-scope.md*) — file selection, path resolution, and file access library, used by `Linter`,
  `LintConfig`, `LintGlossary`, and `LintDictionary` to read every file through a `Scope`, by `Context` and `Program`
  for the file-access options of the command line, and part of the public API of the library through the scope in the
  `LinterOptions` and the `Scope` overloads
- HelpCards (*help-cards.md*) — help library, used by `Ste100MarkHelp` and `HelpCommand`
- PartOfSpeech (*part-of-speech.md*) — part-of-speech tagging library, used by `LintGlossary`, `PartOfSpeechResolver`,
  and `WordFormInflector`
- TestResults (*test-results.md*) — test results library, used by `Validation`
- SharpYaml (*sharpyaml.md*) — YAML parsing library, used by `YamlLoader` for `LintConfig`, `LintDictionary`, and
  `LintGlossary`

## OTS Tools

OTS tools build, test, and document the tool but never ship. They are parts of the `Toolchain` in
`docs/sysml2/model/tools.sysml`, and their design documents are in `ots/tools/`:

![OTS Tools](ToolchainView.svg)

- ApiMark (*apimark.md*) — API reference generation and documentation enforcement tool
- BuildMark (*buildmark.md*) — build-notes documentation tool
- CanvasNet (*canvasnet.md*) — hero image rendering and comparison tool
- FileAssert (*fileassert.md*) — document assertion tool
- LintMark (*lintmark.md*) — Markdown lint and auto-fix tool
- PrintMark (*printmark.md*) — Markdown-to-PDF document compiler
- ReqStream (*reqstream.md*) — requirements traceability tool
- ReviewMark (*reviewmark.md*) — file review enforcement tool
- SarifMark (*sarifmark.md*) — SARIF report conversion tool
- SbomMark (*sbommark.md*) — package SBOM generation and checking tool
- SonarMark (*sonarmark.md*) — SonarCloud quality report tool
- SonarScanner (*sonarscanner.md*) — SonarCloud static analysis submission tool
- SysML2Tools (*sysml2tools.md*) — architecture model validation and diagram rendering tool
- TextLint (*textlint.md*) — spell-checking tool
- VersionMark (*versionmark.md*) — tool-version documentation tool
- xUnit (*xunit.md*) — unit-testing framework
- YamlLint (*yamllint.md*) — YAML lint and auto-fix tool

## References

N/A
