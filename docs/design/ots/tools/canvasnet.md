## CanvasNet

This document describes the integration and usage design for the `CanvasNet` OTS software item.

### Purpose

CanvasNet (`DemaConsulting.CanvasNet.Tool`) is chosen to draw the diagrams of the Markdown documents while
Pandoc compiles them, and to draw and check the README hero image, without a browser or other external
rendering tools.

### Features Used

- Pandoc filter (`canvasnet pandoc-filter`), started by `docs/filters/canvasnet.lua`
- SVG-to-PNG rendering (`canvasnet render`) and image comparison (`canvasnet compare`)
- Built-in self-validation suite (`--validate`)

### Integration Pattern

CanvasNet is consumed as a dotnet tool restored from the tool manifest. Every document definition lists
`docs/filters/canvasnet.lua`, which runs the CanvasNet Pandoc filter for each document compiled in the
build-docs job. `docs/images/render-hero.ps1` renders the README hero image and compares the committed PNG
with a fresh drawing. Tool qualification evidence is produced in the build-docs job, before the first
document is compiled, by `dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`.
Each invocation is a single process call with no persistent state.
