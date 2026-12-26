---
extends: configuration
examples:
  - name: procedure
    kind: command
    language: shell
    description: A profile puts a file in procedure mode. Exits 1.
    content: '{{tool}} --config ste100mark.yaml procedure.md'
    exit: 1
    expect: '20-word limit for procedure mode'
  - name: profile-rules
    kind: command
    language: shell
    description: A profile turns off the paragraph warning for one file.
    content: '{{tool}} --config ste100mark.yaml paragraph.md'
    expect: '0 warning(s)'
  - name: missing
    kind: command
    language: shell
    description: A missing configuration file is an error. Exits 1.
    content: '{{tool}} --config missing.yaml fixed.md'
    exit: 1
    expect: "Lint configuration file 'missing.yaml' not found."
---

## Command line

The tool reads .ste100mark.yaml from the current folder only, or the file
that --config names. Without one, it checks `**/*.md` with the defaults.

```shell
{{tool}} --config ste100mark.yaml procedure.md
```

The globs of `include`, `exclude`, and `profiles` are relative to the
current folder, so run the tool from the repository root. Globs on the
command line replace `include`, and `exclude` is then not applied. The syntax
of the globs is the same on the command line (more in [[command-line]]).

A profile puts a file in procedure mode (example: [[#procedure]]), and the
`rules` of a profile apply in order (example: [[#profile-rules]]). A missing
file named by --config is an error (example: [[#missing]]).
