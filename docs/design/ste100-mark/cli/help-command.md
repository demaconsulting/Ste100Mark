### HelpCommand

![Cli Structure](CliView.svg)

#### Purpose

`HelpCommand` answers the `ste100mark help` command from the help cards of the Ste100MarkCore
library, which it composes with the help cards that are embedded in the tool assembly. It is the
only unit of the tool that references the HelpCards library and the only one that uses the
`Ste100MarkHelp` unit of the library.

#### Data Model

**ToolName**: `string` constant — `ste100mark`, the name of the tool as the user types it. The
usage lines, the index preamble, and the `{{tool}}` token of the cards are derived from it.

**RootCardIds**: `string[]` — the ids of the root cards, which are the topics that
`ste100mark help` lists. It is the one list of topics, and it is the `Ste100MarkHelp.RootIds` of
the library (`rules`, `configuration`, `dictionaries`, `suppressions`, `output`, `library`)
followed by the roots of the tool (`getting-started`, `command-line`, `ci`, `self-validation`,
`troubleshooting`). The library roots come first because HelpCards orders the roots of each source
separately, and a source that is imported is registered before the source that imports it. A
missing or extra root card fails the catalog. The ten topic ids that existed before the library
published its cards are unchanged and all appear in the list; `library` is the one new topic.

**Cards**: `HelpSource` (private, static) — the cards embedded in the tool assembly, created with
`HelpSource.FromAssembly(...).Imports(Ste100MarkHelp.Source)`, so that it imports the library
source. Creating the source reads nothing.

**Default**: `HelpCommand` (static) — the instance used by the tool; it writes to the console.

**_cli**: `HelpCli` — the command-line helper of HelpCards, created from `CreateOptions`. It is
immutable and keeps no state between calls.

**Help cards**: the Markdown files under `src/DemaConsulting.Ste100Mark/Help/`, embedded by
the HelpCards build targets. They are of two kinds. The cards of the tool, `getting-started`,
`command-line`, `ci`, `self-validation`, and `troubleshooting`, are complete topics. The other
files are overlays: a card that declares `extends:` with the id of a library card, such as
`rules`, `configuration`, `dictionaries`, `suppressions`, `output`, and the child cards under
`Help/rules/`. HelpCards appends the body of an overlay to the body of the library card with the
same id and merges its examples, so each of these topics reads as the library text followed by a
`Command line` section. The overlays carry the options (`--list-rules`, `--strict`, `--format`,
`--context-lines`, `--log`, `--config`) and the examples of kind `command`; the library cards,
which also serve code consumers, hold neither. The rules for writing them are in the *Help Cards*
section of `CONTRIBUTING.md`.

#### Key Methods

**TryRun**: Runs the help command when the arguments start with the `help` verb.

- *Parameters*: `string[] args` — the command-line arguments of the tool; `out int exitCode` —
  receives the exit code when the command was answered.
- *Returns*: `bool` — `true` when the command was answered; `false` when the tool should continue
  with its own option parser.
- *Preconditions*: None.
- *Postconditions*: When `false` is returned, nothing was written.

Delegates to `HelpCli.TryRun`, which builds the catalog only after the verb was recognized.

**Footer**: Gets the one-line pointer to the help command that ends the usage text, without
building the catalog.

**CreateOptions**: Creates the options of the command-line helper.

- *Parameters*: optional `TextWriter` output and error writers (`null` for the console).
- *Returns*: `HelpCliOptions` — the tool name, the version from `Program.Version`, the catalog
  configuration (`Ste100MarkHelp.Configure`, which adds the library source and owns the closed
  tag vocabulary, then the source of the tool and the expected `RootCardIds`), the usage lines, the
  index preamble, and the writers.
- *Preconditions*: None.
- *Postconditions*: `GetCatalogConfiguration` of the options gives the tests the composition that
  the tool ships.

**Create**: Creates a help command that writes to the given writers; used by tests.

#### Error Handling

`TryRun` does not throw for user input; the library writes errors to the error writer and sets the
exit code (see *Help Command* in the system design). The validation test reports every card defect
at build time, in the library cards, the tool cards, and the overlays alike, so a defective
catalog is not shipped. A link or an `extends:` that names a card which does not exist fails the
catalog in the same way.

The command is answered before the options are parsed, so no `Context` exists and the output and
error providers of HelpCards are not used: routing the answers through a `Context` would mean
parsing the options a second time just for help.

The example runner of the tests sees the `save-as` source examples of the library card from the
command examples of the overlay with the same id, because the two are merged into one card. A
command example in an overlay can therefore run on a file that the library card writes, and the
overlays need no copy of those files.

#### Dependencies

- **HelpCards** (OTS) — `HelpCli`, `HelpCliOptions`, `HelpSource`, and `HelpCatalogBuilder`; see
  *HelpCards*, the OTS integration design.
- **Ste100MarkHelp** (Ste100MarkCore, Help subsystem) — the library help source (`Source`), its
  `Configure` method, and its `RootIds`; see the *Help* subsystem design of Ste100MarkCore.
- **Program** — `Program.Version` supplies the version shown in the index and the `{{version}}`
  token.

#### Callers

- **Program** — `Program.Main` calls `HelpCommand.Default.TryRun` before `Context.Create`, and
  `Program.PrintHelp` ends the usage text with `HelpCommand.Default.Footer`.
