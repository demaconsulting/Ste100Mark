## HelpCards

This document describes the integration and usage design for the `HelpCards` OTS software item
(the `DemaConsulting.HelpCards` NuGet package).

### Purpose

HelpCards provides the help of the tool and of the library. It turns Markdown help cards embedded in an
assembly into a validated catalog, serves `ste100mark help` from that catalog for people and AI agents,
and supplies the test helpers that prove the cards are valid and that their examples work. The
Ste100MarkCore library embeds its own cards (the rules, the configuration, the dictionaries, the
suppressions, the reports, and the use of the library) and exposes them as a help source, so a program that uses
the library can show them in its own help. The tool composes that source with its own cards. Like the other
DEMA Consulting tools that this repository uses, it is produced by another repository and is treated as an
OTS item.

### Features Used

- **`HelpSource.FromAssembly`** - exposes the `Help` folder that the package build targets embed in an
  assembly. The library and the tool each create a source from their own assembly.
- **`HelpSource.WithTokens`** - gives the library cards the live defaults of the code (the configuration file
  name, the word and sentence limits, the detailed report schema, and the context line limits), so the
  numbers in the cards cannot drift from the code.
- **`HelpSource.Imports`** - lets the source of the tool import the source of the library, so that the cards of
  the tool can extend and link to the cards of the library.
- **`extends:` overlay cards** - a card of the tool with the same id as a library card adds its body, and its
  examples, after the body of the library card. The tool uses this for the option text and the command
  examples.
- **`HelpCli`** and **`HelpCliOptions`** - the command-line helper that answers the `help` command,
  and the pointer sentence (`Footer`) for the usage text. `GetCatalogConfiguration` gives the tests
  the composition that the tool ships.
- **`HelpCatalogBuilder`** - `AddSource`, `TagVocabulary`, and `ExpectedRoots` fix the cards, the
  allowed tags, and the set of topics. `HelpCatalog.Create`, `Filter`, `Find`, and `Render` serve the
  library catalog (`Ste100MarkHelp.Catalog`) to a program that uses the library.
- **`HelpCardValidator`** and **`HelpExampleRunner`** - test helpers that validate the cards and
  run every command example against the built tool.
- **MSBuild targets** shipped in the package - embed the cards as resources of the assembly: `Help/**`
  for the tool, and the folder that `HelpCardsDirectory` names (`Help\Cards`) for the library.

### Integration Pattern

The package is used in two projects, and each has its own direct package reference, because only a project
with its own package reference embeds cards. The library project references it as a normal dependency,
because `Ste100MarkHelp` exposes `HelpSource` and `HelpCatalog` in its public API, so the library package
depends on it. `Ste100MarkHelp` is the only unit of the library that uses the package: it creates the
library source with the tokens, adds it to a catalog builder with the closed tag vocabulary in `Configure`,
and builds the library catalog lazily and once. Creating a source performs no I/O.

`HelpCommand` is the only unit of the tool that uses the package; creating its `HelpSource`
and `HelpCli` performs no I/O and needs no disposal. Its source imports `Ste100MarkHelp.Source`, and its catalog
configuration calls `Ste100MarkHelp.Configure`, then adds its own source, and expects the library roots
followed by the tool roots, because HelpCards lists the roots of each source in the order in which the
sources were added. `Program.Main` calls `HelpCommand.Default.TryRun` before `Context.Create`, and the
package builds the catalog only when the first argument is `help`.

The test projects receive the test helpers through their project references to the tool and to the library. The
package has a plain version in both project files; an update re-runs the help tests, and a change of behavior is
reflected in this design.
