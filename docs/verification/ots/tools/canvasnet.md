## CanvasNet Verification

This document provides the verification evidence for the CanvasNet OTS software item. Requirements
for this OTS item are defined in the CanvasNet OTS Software Requirements document.

### Required Functionality

DemaConsulting.CanvasNet.Tool renders the diagrams of the Markdown documents through its Pandoc filter,
and renders and compares the README hero image. Every document compiled in the build-docs job runs the
filter, so a successful pipeline run is evidence that the filter worked for each release document.

### Verification Approach

The build-docs job runs `dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`
before the first document is compiled, exercising the tool's built-in self-validation suite and recording
the results for ReqStream. FileAssert then checks each document that Pandoc compiles with the filter.

### Test Scenarios

#### CanvasNetTool_PandocFilter

**Scenario**: Self-validation runs the Pandoc filter on a document with a diagram block.

**Expected**: The diagram block is replaced by the rendered image.

**Requirement coverage**: `Ste100Mark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderSvg

**Scenario**: Self-validation renders an SVG drawing.

**Expected**: The drawing is rendered without error.

**Requirement coverage**: `Ste100Mark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderPng

**Scenario**: Self-validation renders a drawing to PNG.

**Expected**: A valid PNG image is written.

**Requirement coverage**: `Ste100Mark-OTS-CanvasNet-Render`.

#### CanvasNetTool_Compare

**Scenario**: Self-validation compares two images.

**Expected**: The comparison reports the difference metrics and the expected result.

**Requirement coverage**: `Ste100Mark-OTS-CanvasNet-Render`.
