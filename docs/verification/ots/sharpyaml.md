## SharpYaml Verification

This document provides the verification evidence for the SharpYaml OTS software item.
Requirements for this OTS item are defined in the SharpYaml OTS Software Requirements document.

### Required Functionality

SharpYaml is the YAML parsing library used by the Linting subsystem. It parses `.ste100mark.yaml` lint
configuration files and project dictionary and glossary files into parsing events with text, style, tags, anchors,
aliases, and positions, reports malformed text with a reason and a position, and refuses a text that is nested
deeper than a given limit. The `YamlLoader` and `YamlBinder` units turn the events into the strongly typed local
models of the configuration. Correct parsing, error reporting, positions, and limits confirm that the library is
functioning correctly for the project's usage.

### Verification Approach

SharpYaml has no dedicated self-validation CLI of its own, so it is verified by transitive evidence from the
Linting subsystem's own passing tests. Each scenario names a specific test method that exercises
`LintConfig.Load`, `LintDictionary.ParseDictionaryYaml`, or the `YamlLoader` unit, all of which depend directly on
SharpYaml to parse YAML content. A passing test run for all scenarios constitutes evidence that SharpYaml correctly
parses valid YAML, rejects malformed YAML, reports the positions that the diagnostics use, and refuses a text that
is nested too deeply or whose aliases expand too far, as the subsystem relies on. The package is verified by a
test that checks the name of the loaded assembly; no version is named, so a newer release is accepted when the
behavior tests pass.

### Test Scenarios

#### YamlLoader_SharpYamlAssembly_IsTheExpectedPackage

**Scenario**: The SharpYaml assembly that the tests load is inspected.

**Expected**: The assembly is named `SharpYaml` and carries a version. The test does not name a version, so a package
update does not fail it; the behavior that the requirement describes is confirmed by the other scenarios.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_FullConfigurationFile_ParsesAllSections

**Scenario**: A full `.ste100mark.yaml` configuration file with every supported section is parsed by SharpYaml and
bound by the `YamlLoader` and `YamlBinder` units.

**Expected**: SharpYaml parses every section into events that the binders turn into the strongly typed
`LintConfig` model without error.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_MalformedYaml_ThrowsLintConfigurationException

**Scenario**: A configuration file containing malformed YAML is parsed by SharpYaml.

**Expected**: SharpYaml raises a parse error that the caller wraps in `LintConfigurationException`, with the path of
the file, the line, and the column of the error.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_NullPath_ReturnsDefaultConfiguration

**Scenario**: No configuration path is supplied, so no SharpYaml parsing is attempted.

**Expected**: The default configuration model is returned without invoking the parser.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_NonExistentPath_ThrowsLintConfigurationException

**Scenario**: A configuration path that does not exist on disk is supplied.

**Expected**: The caller raises a `LintConfigurationException` that carries the path, before any SharpYaml parsing
is attempted.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_DefaultConfig_IncludesEmbeddedEntries

**Scenario**: The embedded illustrative dictionary is parsed by SharpYaml into the in-memory dictionary model.

**Expected**: SharpYaml parses the embedded YAML into events that give entries that are present in the merged
dictionary.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_ProjectDictionaryFile_MergedOverEmbedded

**Scenario**: A project-supplied dictionary file is parsed by SharpYaml and merged over the embedded dictionary.

**Expected**: SharpYaml parses the project file's entries, and they take precedence over embedded entries with the
same term.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_MissingProjectDictionaryFile_ThrowsLintConfigurationException

**Scenario**: A configured project dictionary file path does not exist on disk.

**Expected**: The caller raises a `LintConfigurationException` that carries the path, before any SharpYaml parsing
is attempted.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_InlineDisallowEntry_AddedToMergedDictionary

**Scenario**: An inline disallow entry defined directly in the YAML configuration is parsed by SharpYaml.

**Expected**: SharpYaml parses the inline entry into events that give the configuration model, and it is added to
the merged dictionary.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_Mapping_KeepsPairsInOrderWithMarks

**Scenario**: A two-line mapping is parsed by SharpYaml and read into the tree of the `YamlLoader` unit.

**Expected**: SharpYaml gives the scalars of the mapping in order, with the zero-based start position of each, which
the loader keeps and `YamlLoader.PositionOf` turns into the one-based position of a diagnostic.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_SyntaxError_FailureCarriesPosition

**Scenario**: A text with an unterminated flow sequence is parsed by SharpYaml.

**Expected**: SharpYaml raises an exception with a reason and a position, which the loader keeps as the failure of
the document.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_NestingBeyondSixtyFourLevels_FailsWithPosition

**Scenario**: A text nested one hundred thousand levels deep is parsed by SharpYaml with the nesting limit of the
loader.

**Expected**: SharpYaml refuses the text with a positioned exception instead of overflowing the stack of the process.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_AliasExpansionBeyondTheLimit_FailsWithPosition

**Scenario**: A text whose aliases expand to millions of nodes is parsed by SharpYaml and read by the loader.

**Expected**: SharpYaml reports every alias as an event without expanding it, and the loader counts the nodes that
the aliases stand for and refuses the text with a positioned failure at the limit.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_SecondDocument_FailsWhereItStarts

**Scenario**: A text with a second document is parsed by SharpYaml and read by the loader.

**Expected**: SharpYaml reports the start of every document as an event with its position, and the loader refuses the
text at the start of the second one, because the typed deserializer of the library ignores it.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_TagOutsideCoreSchema_FailsAtTheNode

**Scenario**: Values with a local tag (`!foo`) and with a tag outside the Core schema (`!!timestamp`) are parsed by
SharpYaml and read by the loader.

**Expected**: SharpYaml reports the resolved tag of each node, and the loader refuses a tag that is not in the Core
schema with the position of the node, because the typed deserializer of the library does not check tags.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.

#### Load_CoreTagNotMatchingValue_FailsAtTheValue

**Scenario**: Values with a Core tag that does not match them (`!!int abc`, `!!bool yes`, `!!seq` on a mapping) are
parsed by SharpYaml and read by the loader.

**Expected**: SharpYaml reports the Core tag and the text of the scalar, and the loader refuses the node with its
position, so a tag never converts a value.

**Requirement coverage**: `Ste100Mark-OTS-SharpYaml`.
