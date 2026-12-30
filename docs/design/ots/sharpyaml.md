## SharpYaml

This document describes the integration and usage design for the `SharpYaml` OTS software item.

### Purpose

SharpYaml is chosen as the YAML parsing library for the project. It parses `.ste100mark.yaml` lint configuration
files and project dictionary and glossary files, and the embedded default dictionary, for the `Linting` subsystem.

### Features Used

- `Parser.CreateParser(TextReader, int maxDepth)` - the parser of a YAML text, with the nesting limit given
  explicitly (the `YamlLoader` constant of 64 levels, not the default of the library)
- The parsing events `DocumentStart`, `Scalar` (text, style, tag, anchor), `SequenceStart`, `SequenceEnd`,
  `MappingStart`, `MappingEnd`, and `AnchorAlias`, each with a zero-based start `Mark`. `AnchorAlias` is not a
  `NodeEvent`, so the loader handles it on its own.
- `YamlException` and its subclasses, with `Reason`, `Start`, and `End`, for syntax errors and for the failures
  that the loader and the binders raise themselves

### Integration Pattern

SharpYaml is consumed as a NuGet package reference in the Ste100MarkCore library project, with a plain (minimum)
version, so it is also a dependency of the library package, although no SharpYaml type is part of the public API of
the library. The tool project reaches `YamlException` through the project reference to the library.

Only the `YamlLoader` unit calls the parser. It reads the events of the text into its own tree of scalar, sequence, and
mapping nodes, with the raw text of every scalar, and `YamlBinder` turns the nodes into the values of the configuration.
The input is strict YAML 1.2 with the Core schema: the loader refuses, on the events, a second document, a repeated key,
a merge key, a tag outside the Core schema, and a Core tag that does not match its value, and the binders read a flag or
a number only as a plain Core boolean or decimal integer. The typed deserializer of SharpYaml is not used, because it
ignores a second document, accepts a repeated key, and does not check tags. The library is used for one-shot parsing of
a string; no global initialization, shared state, or disposal is required. SharpYaml counts lines and columns from zero;
`YamlLoader.PositionOf` converts a position to the one-based line and column of a diagnostic in one place. Failures are
caught locally and wrapped in `LintConfigurationException`, with the file and the line and column when they are known,
so a host sees one documented exception type for configuration problems.

The reference is a plain version. SharpYaml 3.x changes behavior between minor releases (the nesting limit,
merge keys, flow indentation), so the behavior that the loader relies on is checked by the tests that the OTS
requirements name, and not by a check of the version. A release that changes the behavior fails those tests, and the
loader is then fixed in the same change as the update.
