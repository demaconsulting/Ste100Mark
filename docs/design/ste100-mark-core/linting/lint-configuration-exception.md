### LintConfigurationException

![Linting Structure](LintingView.svg)

#### Purpose

`LintConfigurationException` is the one exception type that the library raises for a problem that the
caller or the user can correct in a configuration, a dictionary, a glossary, a deprecated-term file,
a profile glob, or a file pattern. Its single responsibility is to give a host one type to catch for
all of those failures, with a message that already names the offending file or key and, where the
position is known, the file, the line, and the column. It is a public, sealed class derived from
`Exception` and is part of the public API of the library. It is declared in
`LintConfigurationException.cs`.

#### Data Model

**FilePath**: `string?` - the path or source name of the configuration, dictionary, or glossary file
that holds the problem, or `null` when the problem is not tied to one file. A validation error of a
glossary, deprecated-terms, or dictionary file, and of an inline glossary entry, carries the path of the
file that holds the entry (for an inline entry, the configuration file).

**Line**: `int?` - the 1-based line of the problem within `FilePath`, or `null` when it is not
known. Only a YAML parse error carries a position; a validation error of an entry has none.

**Column**: `int?` - the 1-based column of the problem within `FilePath`, or `null` when it is not
known.

**Message** and **InnerException**: the inherited members. The message is a complete,
human-readable sentence that a host can show to the user unchanged; the command-line tool does exactly
that. The inner exception holds the lower-level cause, such as the YamlDotNet parse exception or the
FileScope `PathException`, when there is one.

All members are get-only, so an instance is immutable after construction and can be shared across
threads.

#### Key Methods

**LintConfigurationException(string message)**: Creates an exception with a message and no location.

**LintConfigurationException(string message, Exception? innerException)**: Creates an exception with
a message and the lower-level cause.

**LintConfigurationException(string message, string? filePath, int? line, int? column, Exception?
innerException)**: Creates an exception with a message, the location of the problem, and the cause.

- *Parameters*: the message; `filePath`, `line`, and `column`, each `null` when unknown;
  `innerException`, or `null`.
- *Postconditions*: `FilePath`, `Line`, and `Column` return the given values.

The class has no other behavior.

#### Error Handling

The class performs no validation and no I/O. The library raises it for these problems:

- a configuration file that does not exist, cannot be read, is not valid YAML, has a value of the
  wrong type, or has an invalid profile glob, from `LintConfig.FromFile`, `LintConfig.FromYaml`, and
  the `Linter` constructor;
- a dictionary file or a glossary or deprecated-term file that does not exist, is not valid, or
  conflicts with another entry, an undefined `${VAR}` reference in a glossary path, and a part of
  speech that is not valid in a configuration, from the `Linter` constructor;
- a malformed file pattern, a path that a contained scope refuses, a part of the tree that cannot be
  read, an `exclude` entry that starts with `!`, and a base directory that is not valid, from the
  file methods of `Linter`.

The wrapping of a YamlDotNet failure keeps that exception as the inner exception and copies its
position into `Line` and `Column`. The library does not use this type for other failures: a null
argument raises `ArgumentNullException`, an invalid argument raises `ArgumentException`, a canceled run
raises `OperationCanceledException`, and a linted file that cannot be read raises `IOException` or
`UnauthorizedAccessException`.

#### Dependencies

- **.NET BCL** - `Exception`.

#### Callers

- **Linter**, **LintConfig**, **LintDictionary**, and **LintGlossary** - raise it.
- **Program** (Ste100Mark) - catches it, writes its message as an error, and fails the run.
- **Library hosts** - catch it around the creation of a linter and around file runs.
