### Ste100MarkHelp

![Help Structure](HelpView.svg)

#### Purpose

`Ste100MarkHelp` is the entry point of the help source of the library, and `HelpTags` is its closed
vocabulary of tags. The two public static classes are one unit, because the tags are part of the
composition contract of the cards. The unit has a single responsibility: to say which help cards the
library has and what the tokens of the cards mean, so that a host can show the cards, or add them to
the help of its own. It is part of the public API of the library. It is declared in `Ste100MarkHelp.cs`
and `HelpTags.cs`, with the embedded cards in the folder `Help/Cards` and the namespace documentation in
`NamespaceDoc.cs`.

#### Data Model

**SourceName**: `const string` - `ste100mark-core`, the `name` of the `_source.md` file of the cards,
which external links and the `source` of each card carry.

**RootIds**: `IReadOnlyList<string>` - `rules`, `configuration`, `dictionaries`, `suppressions`,
`output`, and `library`, in the order they are listed. The catalog is built with exactly these roots
expected.

**Tokens**: `internal IReadOnlyDictionary<string, string>` - the values of the `{{name}}` tokens of the
cards, taken from the constants and defaults of the code and formatted with the invariant culture and
without thousands separators:

- `configFile` - the default configuration file name, `LintConfig.DefaultFileName`.
- `maxWordsDescriptive`, `maxWordsProcedure`, and `maxSentencesParagraph` - the defaults of a new
  `RulesConfig`.
- `detailedSchema` - `DiagnosticReporter.DetailedSchema`.
- `contextLinesDefault` and `contextLinesMax` - `LinterOptions.DefaultContextLines` and
  `LinterOptions.MaxContextLines`.

The table does not contain the `tool` token: the library cards use no command-line text, and a host
provides its own tokens.

**Source**: `HelpSource` - the HelpCards source of the cards embedded in the library assembly, with
`Tokens` attached.

**Catalog**: `HelpCatalog` - the catalog of the library cards alone. The unit keeps it in a `Lazy` value
with the thread-safe mode `ExecutionAndPublication`, so it is created once, on first use, and every
thread sees the same instance.

**HelpTags**: `Tutorial` (`tutorial`), `Reference` (`reference`), and `Troubleshooting`
(`troubleshooting`) are the constants; `All` is the list of the three in a fixed order, and `ScopeTags`
is the list of tags of which every card needs at least one, which for Ste100Mark is the same list.

**Embedded cards**: Markdown files with YAML front matter below `Help/Cards`, with the file
`_source.md` that names the source, the cards `rules`, `configuration`, `dictionaries`, `suppressions`,
`output`, and `library`, and the four child cards of `rules` in a `rules` folder (`dictionary`, `length`,
`punctuation`, and `verbs`). Each card has a title, a summary, aliases, one purpose tag from `HelpTags`,
and an order; some have links to related cards and source examples. The source examples are small files
that a card saves for its reader, such as a configuration file or a C# program, and are not run.

#### Key Methods

**Configure**: Adds the library cards to a catalog builder.

- *Parameters*: `HelpCatalogBuilder builder` - the builder to configure.
- *Returns*: `HelpCatalogBuilder` - the same builder, for chaining.
- *Preconditions*: `builder` is not null.
- *Postconditions*: The builder has the source `Source` and the tag vocabulary: the tags `HelpTags.All`
  as the allowed tags and `HelpTags.ScopeTags` as the tags of which every card needs one. The host adds
  its own source after this call.

**CreateTokens**: Builds the token table, private.

- *Returns*: `Dictionary<string, string>` - the tokens described in the data model. It reads a new
  `RulesConfig` for the rule defaults, so the values cannot differ from the code.

**Catalog creation**: The lazy value calls `HelpCatalog.Create` with `Configure` and the expected roots
`RootIds`. HelpCards validates the cards at that moment: the roots, the tag vocabulary, the links between
cards, the tokens, and the examples.

**Host composition**: Not a method of the unit, but its contract. A host creates its own `HelpSource`
that imports `Source`, adds overlay cards with `extends:` and its own cards, and builds one catalog with
`Configure(builder).AddSource(hostSource)`. The body and the examples of an overlay are appended to the
library card that it extends, and the links of the host cards can name library cards. The tool does this
in its `HelpCommand` unit.

#### Error Handling

`Configure` raises `ArgumentNullException` for a null builder. A defective embedded card (a missing
title, a broken link, a tag outside the vocabulary, a token without a value, or a root that does not match
`RootIds`) raises the HelpCards catalog exception when `Catalog` is first read, and the exception names
the file. It is a defect of the library and not of the user: the unit tests build the catalog and
validate every card with every warning treated as an error, so a defect fails the build of the library.
The lazy value keeps the first failure, and `Source`, `Tokens`, and `Configure` never fail. A host card
that is defective fails the catalog of the host with the file of the defect and leaves `Catalog`
unchanged.

#### Dependencies

- **HelpCards** (OTS) - `HelpSource`, `HelpCatalog`, and `HelpCatalogBuilder` read, validate, and render
  the cards, and its build targets embed them; see *HelpCards*.
- **LintConfig**, **RulesConfig**, **LinterOptions**, and **DiagnosticReporter** - the sources of the
  token values.
- **.NET BCL** - `Lazy<T>` and invariant-culture number formatting.

#### Callers

- **HelpCommand** (Ste100Mark) - imports `Source` into the source of the tool, calls `Configure`, and
  lists `RootIds` before the roots of the tool.
- **Library hosts** - render `Catalog`, filter it with `HelpTags`, or compose `Source` with their own
  cards.
