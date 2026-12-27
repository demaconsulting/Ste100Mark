### YamlLoader

![Linting Structure](LintingView.svg)

#### Purpose

The `YamlLoader` unit reads the YAML text of the lint configuration, the dictionary files, and the glossary files. It
is made of two internal classes in two source files: `YamlLoader` (and the node classes) reads the text into a tree,
and `YamlBinder` turns the nodes into the values that `LintConfig`, `LintDictionary`, and `LintGlossary` expect. It is
the only unit that calls the SharpYaml parser.

The unit exists to keep the meaning of a file when the YAML library changes. The typed deserializer of SharpYaml
reads YAML 1.2, where `yes` is text and `010` is ten. The configuration files have always followed other rules (see
*Binding Rules*), and projects keep files that depend on them, so the unit reads the parsing events and applies the
rules itself.

#### Data Model

**YamlNode**: the abstract node, with the zero-based start `Mark`, the explicit `Tag` (or `null`), and `Size`, the
number of nodes below and including it, which the alias limit uses. **YamlScalar** adds the raw `Value` and `IsPlain`
(written without quotes and not a block scalar). **YamlSequence** adds `Items`, and **YamlMapping** adds `Pairs`, a list
in document order, so a repeated key stays. Both collections have `IsClosed` and `Failure` (see *Order of Failures*).
**YamlUnresolvedAlias** stands for an alias that cannot be resolved and carries the reason.

**YamlDocument**: the result of `Load`: the `Root` node and the `Failure` that stopped the reading, if any.
**YamlBindingException**: the `YamlException` that a binder raises for a value that cannot be bound, with the
position of the value as its start; its `Reason` is the reason of the failure, and the conversion failure is its inner
exception.

#### Key Methods

**Load**: `Load(string)` parses the text with `Parser.CreateParser(reader, 64)` and builds the tree of the first
document from the events with an explicit stack, so the unit does not recurse on the depth of the text. The text is
parsed as a string and never as a stream, because the stream overloads of SharpYaml decode strictly, while the callers
decode the bytes themselves.

- *Anchors and aliases*: an anchor names the node that carries it, and every alias attaches that same node, so no
  copy is made. `AnchorAlias` is not a `NodeEvent`, so it has its own case. The nodes that the aliases stand for are
  counted (`Size` of each target, added up), and the text fails with `The aliases of the YAML text expand to more than
  100,000 nodes` at the alias that crosses the limit. An alias whose anchor does not come before it, and an alias
  inside the collection that it names (which would never end when it is read), become a `YamlUnresolvedAlias` that
  fails when a reader uses it, so a part of a file that nothing reads is never judged.
- *Documents*: only the first document is read. The start of a second one is the failure `The YAML text holds more
  than one document`, at the position of that second start.
- *Nesting*: a text that is nested deeper than 64 levels fails inside the parser with a position. The limit is the
  constant `MaxNestingDepth`, not the default of the library.

**Read**: `Read<T>(string, Func<YamlNode, T?>)` loads the text, binds the root with the reader, and then raises the
failure of the document, if there is one. A text with no content, or a root that is a null, gives `null`, and the
caller uses the defaults.

**PositionOf**: SharpYaml counts lines and columns from zero. `PositionOf(Mark)` is the one place where they become the
one-based line and column of a diagnostic. **Describe** gives `reason (line L, column C)` for a failure, because the
message of a SharpYaml failure starts with its own zero-based position.

**YamlBinder**: `IsNull`, `ReadMapping`, `ReadObject` (a mapping of a fixed shape: the keys that the reader names are
bound and every other key is ignored), `ReadMap` (a dictionary), `ReadList`, `ReadString`, `ReadStringList`, `ReadInt`,
`ReadBool`, `ReadEnum` (with the nullable variants), and `ReadObjectValue` (a value of no known type). The YAML
shapes of the configuration (`LintConfigYaml` and the classes in the same file) and the glossary and dictionary readers
are built from them.

#### Binding Rules

- *Null*: a plain scalar that is empty, `~`, `null`, `Null`, or `NULL` is null. The tag does not matter, and a quoted
  scalar is never null. A null is the default of a number, a flag, or a name, and `null` for a text, a list, a
  dictionary, or a section.
- *Flags*: `true`, `false`, `yes`, `no`, `on`, `off`, `y`, and `n`, in any case, quoted or not. A flag that is tagged
  `!!str` is a flag only when it is `true` or `false`.
- *Numbers*: an optional sign, then decimal digits, or `0b` and binary digits, `0x` and hexadecimal digits, or a
  leading `0` and octal digits (`010` is eight); underscores are ignored, and `1:30` is sexagesimal (90). A text that is
  not a number is a failure with the message of the conversion (for example `The input string '1.5' was not in a
  correct format.`), and a number that does not fit in 32 bits is an overflow failure.
- *Names*: an enumeration member is read without regard to case, and a number is a member.
- *Text*: every scalar keeps its text, whatever it looks like (`123`, `true`).
- *Keys*: a key that no property has is ignored; a repeated key is bound again, so the last value wins; a merge key
  (`<<`) is an ordinary key that nothing reads. The key of a dictionary keeps its text, and a key that is a sequence or
  a mapping is a failure.
- *Shapes*: a mapping where a flag, a number, or a name belongs gives the default and its keys are ignored; a sequence
  there, a scalar where a mapping or a sequence belongs, and a sequence or a mapping where a text belongs are failures
  at the position of the value.
- *Tags*: `!!str`, `!!int`, `!!bool`, `!!float`, and `!!timestamp` are accepted on every value, and `!!map` on a mapping
  of no known type; any other tag is the failure `Encountered an unresolved tag '...'` at the value. A value of no
  known type (a glossary entry, a path or a list of paths) is the text of the scalar, unless its tag says that it is
  a number, a flag, or a time. The tag of the name of a property is not read; the tag of the key of a dictionary is.

#### Order of Failures

A reader that works on the parsing events meets the first problem of a text first. To keep that order, `Load` does
not throw when the parser fails: it keeps the tree as far as it was read, closes the collections that the failure cut
short, and returns the failure with the document. Every collection that was cut short has `Failure` set, and the
binders raise it when they have bound every item that was read. A value that cannot be bound, and that comes before
the failure in the text, is therefore reported first; `Read` raises the failure of the document when the binding is
done.

#### Error Handling

Every failure is a `YamlException` with a reason and a position: the syntax errors and the limits come from the parser
and the loader, and the values that cannot be bound are `YamlBindingException`. `LintConfig`, `LintDictionary`, and
`LintGlossary` catch them and raise `LintConfigurationException` with the file and the one-based line and column.

#### Dependencies

- **SharpYaml** (OTS) - the parser, its parsing events, and `YamlException`.

#### Callers

- **LintConfig** - reads the configuration through `LintConfigYaml`, and wraps the failures.
- **LintDictionary** - reads a dictionary file, and wraps the failures.
- **LintGlossary** - reads a glossary or deprecated-terms file, and wraps the failures.
