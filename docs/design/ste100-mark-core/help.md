## Help

![Help Structure](HelpView.svg)

### Overview

The `Help` subsystem is the help source of the library. It carries the help cards that explain the
linting concepts of Ste100Mark, and it gives a host the cards in two forms: a ready catalog, and a
source that the host adds to its own help. Its responsibility is to say which cards there are and what
the `{{name}}` tokens of the cards mean. Reading, validating, linking, filtering, searching, and
rendering the cards is the work of the HelpCards OTS package (see *HelpCards*); the subsystem does not
repeat any of it. The subsystem does not run the linter and shows no help on its own.

The subsystem contains one unit, `Ste100MarkHelp`, which also holds the `HelpTags` class and the
embedded cards. The unit design details are in *Ste100MarkHelp Design*.

The cards are Markdown files with YAML front matter. They live below `Help/Cards` in the source of the
library, in folders that mirror the help tree, with the small example files next to their cards, and
the build targets of HelpCards embed them in the library assembly. The library source is named
`ste100mark-core`. It lists six root topics: `rules`, `configuration`, `dictionaries`, `suppressions`,
`output`, and `library`. The `rules` topic has four child topics: `rules/dictionary`, `rules/length`,
`rules/punctuation`, and `rules/verbs`.

The cards describe the library and its configuration files. They use no command-line text: no
`{{tool}}` token, no command example, and no option of the tool. A host that has a command line adds
that text with overlay cards of its own, which extend the library cards. The topics are:

- `rules` - the rule codes, their severities, what each rule checks, and how to turn each rule off.
- `configuration` - the keys of the configuration file, the paths and globs, the profiles, and the
  usual mistakes.
- `dictionaries` - the dictionary file, the glossary, the deprecated terms, and the errors that their
  files can have.
- `suppressions` - how to accept a false positive in the narrowest scope.
- `output` - the text report, the JSON report, the detailed JSON evidence, the rule catalog as data,
  and how a library host formats a result.
- `library` - how to use the library from a .NET program: install, configure, lint a string, lint
  files, report, reproduce the exit status, handle the exceptions, and share and reuse a linter.

### Interfaces

**Ste100MarkHelp.Source**: The source of the library cards.

- *Type*: In-process .NET static property (a HelpCards `HelpSource`).
- *Role*: Provider.
- *Contract*: The cards embedded in the library assembly, with the tokens of the code. A host imports
  the source into its own source, so that its overlay cards can extend library cards with `extends:` and
  its links can name them. Creating the source reads nothing.
- *Constraints*: None.

**Ste100MarkHelp.Configure**: Adds the library to a catalog builder.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Adds the source and the closed tag vocabulary of `HelpTags` to a HelpCards
  `HelpCatalogBuilder` and returns the builder. A host calls it first and adds its own source after it,
  and lists `Ste100MarkHelp.RootIds` before its own roots when it sets the expected roots.
- *Constraints*: A null builder is rejected with `ArgumentNullException`.

**Ste100MarkHelp.Catalog**: The catalog of the library cards alone.

- *Type*: In-process .NET static property (a HelpCards `HelpCatalog`).
- *Role*: Provider.
- *Contract*: A validated, read-only catalog, built once on first use and shared by every thread, that a
  host can filter, search, find a card in by path, and render as text, Markdown, or JSON.
- *Constraints*: A defective embedded card raises the HelpCards catalog exception; the tests of the
  library build the catalog, so such a defect fails the build and not a user.

**Ste100MarkHelp.RootIds and SourceName**: The identifiers of the root topics, in listed order, and
the name of the source (`ste100mark-core`).

**HelpTags**: The closed tag vocabulary: the constants `Tutorial`, `Reference`, and `Troubleshooting`,
the list `All`, and the list `ScopeTags`.

**Embedded cards**: Consumed by the unit as assembly resources through HelpCards.

### Design

`Ste100MarkHelp` builds three things from the cards and the constants of the library.

1. The tokens. The unit makes a table of the `{{name}}` values that the cards use, taken from live
   constants and defaults of the code: the configuration file name, the default word limits, the paragraph
   sentence limit, the detailed schema identifier, and the default and maximum context lines. A limit
   that a card states is therefore always the limit of this build, and the cards cannot drift from the
   code.
2. The source. `Ste100MarkHelp.Source` is the source that HelpCards creates from the library assembly,
   with the token table attached.
3. The catalog. `Ste100MarkHelp.Catalog` is created once, on first use, with `Configure` and the expected
   root topics `Ste100MarkHelp.RootIds`. Creating it validates the cards, so a root cannot be added or
   removed without the list, and the tests that go with it, being updated.

`Configure` is the one place that says how the library cards are composed. The library catalog, the
catalog of a host, and the validation tests all use it, so all three compose the cards in the same way.
It adds the tag vocabulary, which belongs to the library: every card must have at least one purpose tag
and only tags of `HelpTags.All`, so a host does not repeat the vocabulary.

The composition with a host works in layers. A host creates its own source that imports
`Ste100MarkHelp.Source`, and builds one catalog with `Configure` and its own source. The host cards can
be new cards, which become roots of the combined catalog, or overlay cards. An overlay is a card with an
`extends:` line that names a library card, and HelpCards appends its body and its examples to the library
card. The `ste100mark` tool uses overlays for the command-line text, such as the options and the command
examples of the rules, the configuration, the dictionaries, the suppressions, and the output topics, and
it adds its own five topics. HelpCards lists the roots of each source in the order in which the sources
were added, so the combined index shows the library topics first, and a host lists `RootIds` before its
own roots.

The subsystem is read-only. The token table, the source, and the catalog are never changed after they
are created, so they are safe to use from several threads. The library has two other kinds of
verification that bear on the cards: a test checks that the library card names only types that the
library exports, so a card cannot describe a type that does not exist, and a test checks that the
cards contain no command-line option.
