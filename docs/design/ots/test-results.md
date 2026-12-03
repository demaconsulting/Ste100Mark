## TestResults

This document describes the integration and usage design for the `TestResults` OTS software item
(the `DemaConsulting.TestResults` NuGet package).

### Purpose

TestResults provides the data model and serializers for the self-validation results of the tool. It is
produced by another DEMA Consulting repository and is treated as an OTS item.

### Features Used

- **`TestResults`**, **`TestResult`**, and **`TestOutcome`** - collect the outcome of each self-validation
  test.
- **`TrxSerializer`** and **`JUnitSerializer`** (`DemaConsulting.TestResults.IO`) - write the results as a
  TRX or JUnit XML file.

### Integration Pattern

`Validation` is the only unit that uses the package. It creates a `TestResults` collection, adds one
`TestResult` per self-validation test, and, when `--results` is given, serializes the collection with the
serializer that matches the file extension (`.trx` or `.xml`). The package has no state beyond the
collection and needs no disposal.
