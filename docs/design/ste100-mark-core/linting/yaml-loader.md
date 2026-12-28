### YamlLoader

![Linting Structure](LintingView.svg)

#### Purpose

The `YamlLoader` unit reads the YAML text of the lint configuration, the dictionary files, and the glossary files. It
is made of two internal classes in two source files: `YamlLoader` (and the node classes) reads the text into a tree,
and `YamlBinder` turns the nodes into the values that `LintConfig`, `LintDictionary`, and `LintGlossary` expect. It is
the only unit that calls the SharpYaml parser.

The unit reads the text as strict YAML 1.2 with the Core schema and accepts no relaxed input: no YAML 1.1
flag (`yes`, `no`, `on`, `off`, `y`, `n`), no octal with a leading zero, `0x` or `0b` number, or `_`
separator, no sexagesimal number, no merge key, no repeated key, no second document, and no tag that converts a value.
The typed deserializer of SharpYaml ignores a second document, accepts a repeated key, and does not check tags, so the
unit reads the parsing events and applies the checks itself (see *Strict YAML 1.2* and *Binding Rules*).

#### Data Model

**YamlNode**: the abstract node, with the zero-based start `Mark`, the explicit `Tag` (or `null`), and `Size`, the
number of nodes below and including it, which the alias limit uses. **YamlScalar** adds the raw `Value` and `IsPlain`
(written without quotes and not a block scalar). **YamlSequence** adds `Items`, and **YamlMapping** adds `Pairs`, a list
in document order. Both collections have `IsClosed` and `Failure` (see *Order of Failures*).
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
- *Documents*: only one document is allowed. The start of a second one is the failure `The YAML text holds more
  than one document`, at the position of that second start. A single `---` at the top and a closing `...` are
  one document.
- *Strict YAML 1.2*: the checks are made on the parsing events, in the order of the text, so they judge every part
  of the text, including a key or a value that nothing reads, and the first problem is the one reported.
  - *Repeated keys*: the tree builder keeps the texts of the keys of each open mapping. A key whose text is already
    there is the failure `Duplicate key`, at the position of the second key (of the alias, when the key is an alias,
    which stands for the scalar it names). The texts are compared as written, whatever the style or the tag.
  - *Collection keys*: a key that is a sequence or a mapping is the failure `Expected a scalar key but found a sequence`
    (or `a mapping`), at the key, because the readers use the text of a key and two equal collection keys could not be
    compared. An alias to a collection is refused the same way.
  - *Merge key*: a plain scalar key `<<` with no tag is the failure `The merge key '<<' is not supported`, at the key.
    A quoted `<<`, or one that is tagged `!!str`, is an ordinary text key.
  - *Tags*: `CheckTag` runs on every scalar, sequence, and mapping start that has a tag. A tag that is not one of the
    Core tags (`null`, `bool`, `int`, `float`, `str`, `seq`, `map` of `tag:yaml.org,2002:`) is the failure
    `Encountered an unresolved tag '...'`, so `!foo` and `!!timestamp` fail. A Core tag must fit the node: `!!null`,
    `!!bool`, `!!int`, and `!!float` only on a scalar whose text matches the Core schema pattern of that type (a
    null is empty, `~`, `null`, `Null`, or `NULL`; a bool is one of the six spellings; an int is a signed decimal
    number, `0o` and octal digits, or `0x` and hexadecimal digits; a float is the Core pattern, including `.inf` and
    `.nan`), `!!str` on any scalar, `!!seq` only on a sequence, and `!!map` only on a mapping; a tag on a node that it
    does not fit is the failure `The tag '...' does not match the value`. A tag never converts a value.
- *Nesting*: a text that is nested deeper than 64 levels fails inside the parser with a position. The limit is the
  constant `MaxNestingDepth`, not the default of the library.

**Read**: `Read<T>(string, Func<YamlNode, T?>)` loads the text, binds the root with the reader, and then raises the
failure of the document, if there is one. A failure of the strict checks stops the tree like a syntax error does, so a
value that cannot be bound and that comes before it is reported first. A text with no content, or a root that is a null,
gives `null`, and the caller uses the defaults.

**PositionOf**: SharpYaml counts lines and columns from zero. `PositionOf(Mark)` is the one place where they become the
one-based line and column of a diagnostic. **Describe** gives `reason (line L, column C)` for a failure, because the
message of a SharpYaml failure starts with its own zero-based position.

**YamlBinder**: `IsNull`, `ReadMapping`, `ReadObject` (a mapping of a fixed shape: the keys that the reader names are
bound and every other key is ignored), `ReadMap` (a dictionary), `ReadList`, `ReadString`, `ReadStringList`, `ReadInt`,
`ReadBool`, `ReadEnum` (with the nullable variants), and `ReadObjectValue` (a value of no known type). The YAML
shapes of the configuration (`LintConfigYaml` and the classes in the same file) and the glossary and dictionary readers
are built from them.

#### Binding Rules

- *Null*: a plain scalar that is empty, `~`, `null`, `Null`, or `NULL` is null, when it has no tag or the tag
  `!!null`; a quoted scalar, or one that is tagged `!!str`, is never null. A null is the default of a number, a flag,
  or a name, and `null` for a text, a list, a dictionary, or a section.
- *Flags*: one of the six Core spellings `true`, `True`, `TRUE`, `false`, `False`, and `FALSE`, written plain, with no
  tag or the tag `!!bool`. `yes`, `no`, `on`, `off`, `y`, `n`, `tRuE`, a quoted or padded flag, and a flag that is
  tagged `!!str` fail with `The value "..." is not a valid YAML Boolean` at the value. The `visible` flag of a glossary
  term is read with the same rule (`ReadTermEntry` reads the `visible` key of an entry through `ReadBool`, because
  `ReadObjectValue` keeps only the text of a scalar), not with `bool.TryParse`, so a quoted or text-tagged flag is
  refused.
- *Numbers*: an optional sign and decimal digits, written plain, with no tag or the tag `!!int` (a leading zero is
  decimal, as in YAML 1.2). `0x`, `0o`, `0b`, an underscore, a sexagesimal `1:30`, a float, a quoted or padded number,
  and a number tagged `!!str` fail with `The value "..." is not a valid YAML integer` at the value, and a number that
  does not fit in 32 bits is an overflow failure. The Core schema also allows `0o` and `0x` integers, but the
  configuration has no use for them, so a number of the configuration is decimal only.
- *Names*: an enumeration member is read without regard to case, and a number is a member. `off` is plain text in YAML
  1.2, so `passive-voice: off` and `ing-form: off` are the name `off`.
- *Text*: every scalar keeps its text, whatever it looks like (`123`, `true`) and whatever its tag.
- *Keys*: a key that no property has is ignored. The key of a dictionary keeps its text, so a word such as `yes` or
  `off` is a plain text key.
- *Shapes*: a mapping where a flag, a number, or a name belongs gives the default and its keys are ignored; a sequence
  there, a scalar where a mapping or a sequence belongs, and a sequence or a mapping where a text belongs are failures
  at the position of the value.
- *Tags*: the loader has already refused every tag that is outside the Core schema or does not fit its node, so the
  binders only honor the tag: a typed value is read when its tag is absent or its own, and a scalar that is tagged
  `!!str` is text.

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
