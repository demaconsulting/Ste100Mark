# OTS Software Verification

This section provides verification evidence for all Off-The-Shelf (OTS) software items
used by the Ste100Mark.

## Scope

Each OTS item is verified according to its category:

- **Runtime OTS items** ship with the tool and the library and are verified by their tests, which use the real
  packages (none of them has a self-validation suite of its own)
- **OTS tools** never ship and are verified by the evidence they produce in CI: their own
  self-validation results (where the tool supports `--validate`), FileAssert assertions on the
  files they produce, or, for a test framework such as xUnit, the test run itself

Internal OTS design is out of scope; only integration and usage evidence is documented.

## Runtime OTS Items

- FileScope (*file-scope.md*) — file selection and path resolution library
- HelpCards (*help-cards.md*) — help library for the tool and the library
- PartOfSpeech (*part-of-speech.md*) — part-of-speech tagging library
- TestResults (*test-results.md*) — test results library
- YamlDotNet (*yamldotnet.md*) — YAML parsing library

## OTS Tools

The verification evidence of the OTS tools is in `ots/tools/`:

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
