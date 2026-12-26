// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.Ste100Mark.Core.Linting;

// The reporter tests drive it through a test host that behaves like the command-line host.
using Context = DemaConsulting.Ste100Mark.Core.Tests.Linting.FakeLintRunContext;

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

using PartOfSpeech = DemaConsulting.Ste100Mark.Core.Linting.PartOfSpeech;

/// <summary>
///     Unit tests for the DiagnosticReporter class.
/// </summary>
[Collection("Sequential")]
public class DiagnosticReporterTests
{
    /// <summary>
    ///     Sample diagnostic list reused across tests.
    /// </summary>
    private static readonly IReadOnlyList<Diagnostic> SampleDiagnostics =
    [
        new Diagnostic("docs/sample.md", 3, null, "STE100-8.1", Severity.Error, "Semicolons are not permitted.", "Split into two sentences."),
        new Diagnostic("docs/sample.md", 5, null, "STE100-ADV-PASSIVE", Severity.Warn, "Possible passive voice.", null)
    ];

    /// <summary>
    ///     Test that text-format reporting writes one line per diagnostic plus a summary line.
    /// </summary>
    [Fact]
    public void Report_TextFormat_WritesDiagnosticLinesAndSummary()
    {
        // Arrange: capture console output for a text-format context
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            DiagnosticReporter.Report(context, SampleDiagnostics, ["docs/sample.md"], false);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("docs/sample.md:3", output);
            Assert.Contains("[ERROR]", output);
            Assert.Contains("STE100-8.1", output);
            Assert.Contains("Split into two sentences.", output);
            Assert.Contains("[WARN]", output);
            Assert.Contains("Checked 1 file(s): 1 error(s), 1 warning(s).", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that JSON-format reporting writes a single parseable JSON document with the expected
    ///     stable schema fields.
    /// </summary>
    [Fact]
    public void Report_JsonFormat_WritesSingleJsonDocumentWithExpectedSchema()
    {
        // Arrange: capture console output for a JSON-format context
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--format", "json"]);

            // Act: execute the operation being tested
            DiagnosticReporter.Report(context, SampleDiagnostics, ["docs/sample.md"], false);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("\"filesChecked\": 1", output);
            Assert.Contains("\"noFilesMatched\": false", output);
            Assert.Contains("\"errorCount\": 1", output);
            Assert.Contains("\"warningCount\": 1", output);
            Assert.Contains("\"ruleCode\": \"STE100-8.1\"", output);
            Assert.Contains("\"severity\": \"error\"", output);
            Assert.Contains("\"severity\": \"warn\"", output);

            using var document = System.Text.Json.JsonDocument.Parse(output);
            var files = document.RootElement.GetProperty("files");
            Assert.Equal(1, files.GetArrayLength());
            Assert.Equal("docs/sample.md", files[0].GetProperty("path").GetString());
            Assert.Equal("checked", files[0].GetProperty("status").GetString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that JSON-format reporting includes a structured <c>citations</c> array for a
    ///     dictionary diagnostic that has approved-term citations, and omits it (writes a JSON
    ///     <c>null</c>) for a diagnostic with none - the field a consumer can use to recover
    ///     term/part-of-speech data without parsing the <c>suggestion</c> prose string.
    /// </summary>
    [Fact]
    public void Report_JsonFormat_WritesCitationsForDictionaryDiagnostic()
    {
        // Arrange: one dictionary diagnostic with structured citations, alongside a plain-advice
        // diagnostic that has none
        IReadOnlyList<Diagnostic> diagnostics =
        [
            new Diagnostic(
                "docs/sample.md",
                7,
                null,
                "STE100-DICT",
                Severity.Error,
                "Ambiguous part of speech for 'Impact' \u2014 possible corrections: as a noun, use 'effect'; as a verb, use 'affect'.",
                "effect (noun); affect (verb)",
                [new DictionaryCitation("effect", "noun"), new DictionaryCitation("affect", "verb")]),
            new Diagnostic("docs/sample.md", 5, null, "STE100-ADV-PASSIVE", Severity.Warn, "Possible passive voice.", null)
        ];
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--format", "json"]);

            // Act: execute the operation being tested
            DiagnosticReporter.Report(context, diagnostics, ["docs/sample.md"], false);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            using var document = System.Text.Json.JsonDocument.Parse(output);
            var jsonDiagnostics = document.RootElement.GetProperty("diagnostics");

            var dictionaryEntry = jsonDiagnostics[0];
            var citations = dictionaryEntry.GetProperty("citations");
            Assert.Equal(2, citations.GetArrayLength());
            Assert.Equal("effect", citations[0].GetProperty("term").GetString());
            Assert.Equal("noun", citations[0].GetProperty("pos").GetString());
            Assert.Equal("affect", citations[1].GetProperty("term").GetString());
            Assert.Equal("verb", citations[1].GetProperty("pos").GetString());

            var adviceEntry = jsonDiagnostics[1];
            Assert.Equal(System.Text.Json.JsonValueKind.Null, adviceEntry.GetProperty("citations").ValueKind);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that reporting an empty diagnostic list still writes a valid zero-count summary.
    /// </summary>
    [Fact]
    public void Report_NoDiagnostics_WritesZeroCountSummary()
    {
        // Arrange: capture console output for a text-format context with no diagnostics
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            DiagnosticReporter.Report(context, [], ["docs/a.md", "docs/b.md"], false);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Checked 2 file(s): 0 error(s), 0 warning(s).", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that reporting with <c>noFilesMatched: true</c> writes the distinct failure summary
    ///     wording instead of the ambiguous zero-count summary line, so a caller scanning only the
    ///     text output cannot mistake this for a clean pass.
    /// </summary>
    [Fact]
    public void Report_NoFilesMatchedTrue_WritesFailureSummaryLine()
    {
        // Arrange: capture console output for a text-format context with zero files checked
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested with noFilesMatched true
            DiagnosticReporter.Report(context, [], [], true);

            // Assert: verify the distinct failure wording is used and the ambiguous summary is not
            var output = outWriter.ToString();
            Assert.Contains("No files matched the configured file selection", output);
            Assert.Contains("--allow-empty", output);
            Assert.DoesNotContain("Checked 0 file(s): 0 error(s), 0 warning(s).", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that reporting with <c>noFilesMatched: false</c> and zero files checked (the
    ///     <c>--allow-empty</c> accepted case) preserves the existing zero-count summary wording, so
    ///     the accepted-empty scenario still reads as a normal, unambiguous clean pass.
    /// </summary>
    [Fact]
    public void Report_NoFilesMatchedFalseWithZeroFilesChecked_WritesZeroCountSummary()
    {
        // Arrange: capture console output for a text-format context with zero files checked and
        // an accepted (allow-empty) result
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested with noFilesMatched false
            DiagnosticReporter.Report(context, [], [], false);

            // Assert: verify the existing summary wording is preserved
            var output = outWriter.ToString();
            Assert.Contains("Checked 0 file(s): 0 error(s), 0 warning(s).", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that JSON-format reporting includes an explicit <c>noFilesMatched: true</c> field
    ///     when the file selection matched zero files and was not accepted via
    ///     <c>--allow-empty</c>, disambiguating a bare <c>filesChecked: 0</c> for JSON consumers.
    /// </summary>
    [Fact]
    public void Report_JsonFormat_NoFilesMatchedTrue_IncludesNoFilesMatchedField()
    {
        // Arrange: capture console output for a JSON-format context with zero files checked
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--format", "json"]);

            // Act: execute the operation being tested with noFilesMatched true
            DiagnosticReporter.Report(context, [], [], true);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("\"filesChecked\": 0", output);
            Assert.Contains("\"noFilesMatched\": true", output);
            Assert.Contains("\"files\": []", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that the detailed JSON report keeps every default field for each diagnostic, adds the
    ///     schema and context size, attaches detail only to diagnostics that have one, and leaves
    ///     the default JSON writer unchanged.
    /// </summary>
    [Fact]
    public void Report_JsonDetailed_KeepsDefaultFieldsAndAddsDetail()
    {
        // Arrange: a structural and a dictionary diagnostic with detail for the second
        var evidence = new DictionaryEvidence(
            new ProseSegment("We perform it.", 3, SegmentRole.Paragraph),
            3,
            7,
            "perform",
            "perform",
            ["base"],
            false,
            false,
            false,
            [new EvidenceSense("verb", ["carry out"])],
            "verb",
            1,
            [new EvidenceSuggestion("carry out", true, "verb")],
            new RoleEvidence(PartOfSpeech.Verb, "resolved", "verb", 0.97, 0.9, true, false, "noun", 0.07, true),
            FindingDetail.RuleNotApplicable,
            FindingDetail.RuleNotApplicable);
        var structural = new Diagnostic("doc.md", 3, null, "STE100-8.1", Severity.Error, "Semicolons are not permitted.", "Split.");
        var dictionary = new Diagnostic(
            "doc.md", 3, null, "STE100-DICT", Severity.Error, "Avoid 'perform'; use 'carry out' instead.", "carry out",
            [new DictionaryCitation("carry out", "verb")], evidence);
        var detail = FindingDetail.Build(dictionary, ["", "", "We perform it."], 2);
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--format", "json-detailed"]);

            // Act: write the detailed report
            DiagnosticReporter.Report(context, [structural, dictionary], ["doc.md"], false, [null, detail]);

            // Assert: schema first, existing fields kept (null column), detail only on the second
            var output = outWriter.ToString();
            using var document = System.Text.Json.JsonDocument.Parse(output);
            var root = document.RootElement;
            Assert.StartsWith("{\n  \"schema\": \"ste100mark-detailed/1\"", output.Replace("\r\n", "\n"), StringComparison.Ordinal);
            Assert.Equal(2, root.GetProperty("contextLines").GetInt32());
            Assert.Equal(2, root.GetProperty("errorCount").GetInt32());
            var first = root.GetProperty("diagnostics")[0];
            Assert.Equal(System.Text.Json.JsonValueKind.Null, first.GetProperty("column").ValueKind);
            Assert.Equal(System.Text.Json.JsonValueKind.Null, first.GetProperty("citations").ValueKind);
            Assert.False(first.TryGetProperty("detail", out _));
            var second = root.GetProperty("diagnostics")[1];
            Assert.Equal("carry out", second.GetProperty("suggestion").GetString());
            var detailElement = second.GetProperty("detail");
            Assert.Equal("perform", detailElement.GetProperty("match").GetProperty("surface").GetString());
            Assert.Equal("certain", detailElement.GetProperty("confidence").GetProperty("class").GetString());
            Assert.Equal("role-confident", detailElement.GetProperty("confidence").GetProperty("reason").GetString());
            Assert.Equal("allow", detailElement.GetProperty("suppression").GetProperty("options")[0].GetProperty("kind").GetString());
            Assert.True(detailElement.GetProperty("suppression").TryGetProperty("warning", out _));
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that the default JSON format ignores any detail that is passed in.
    /// </summary>
    [Fact]
    public void Report_JsonDefaultWithDetails_IgnoresDetail()
    {
        // Arrange: a diagnostic and a detail object
        var diagnostic = new Diagnostic("doc.md", 1, null, "STE100-8.1", Severity.Error, "Semicolons are not permitted.", "Split.");
        var originalOut = Console.Out;
        try
        {
            using var plainWriter = new StringWriter();
            using var withWriter = new StringWriter();
            using var context = Context.Create(["--format", "json"]);

            // Act: report with and without a details list
            Console.SetOut(plainWriter);
            DiagnosticReporter.Report(context, [diagnostic], ["doc.md"], false);
            Console.SetOut(withWriter);
            DiagnosticReporter.Report(context, [diagnostic], ["doc.md"], false, [null]);

            // Assert: identical output
            Assert.Equal(plainWriter.ToString(), withWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that the default JSON output of a fixed scenario (a structural finding plus two
    ///     dictionary findings with citations) is byte-identical to a golden string captured before
    ///     any later output-format work, so the default schema stays frozen.
    /// </summary>
    [Fact]
    public void Report_JsonDefault_ByteIdenticalToGolden()
    {
        // Arrange: the fixed scenario and the literal golden document
        const string golden = """
            {
              "filesChecked": 1,
              "noFilesMatched": false,
              "errorCount": 3,
              "warningCount": 0,
              "files": [
                {
                  "path": "doc.md",
                  "status": "checked"
                }
              ],
              "diagnostics": [
                {
                  "file": "doc.md",
                  "line": 3,
                  "column": null,
                  "ruleCode": "STE100-8.1",
                  "severity": "error",
                  "message": "Semicolons are not permitted in ASD-STE100 prose.",
                  "suggestion": "Split into two separate sentences.",
                  "citations": null
                },
                {
                  "file": "doc.md",
                  "line": 3,
                  "column": null,
                  "ruleCode": "STE100-DICT",
                  "severity": "error",
                  "message": "Avoid \u0027performed\u0027 (a form of \u0027perform\u0027); use \u0027started\u0027 instead.",
                  "suggestion": "started",
                  "citations": [
                    {
                      "term": "start",
                      "pos": "verb"
                    }
                  ]
                },
                {
                  "file": "doc.md",
                  "line": 7,
                  "column": null,
                  "ruleCode": "STE100-DICT",
                  "severity": "error",
                  "message": "Avoid \u0027performs\u0027 (a form of \u0027perform\u0027); use \u0027starts\u0027 instead.",
                  "suggestion": "starts",
                  "citations": [
                    {
                      "term": "start",
                      "pos": "verb"
                    }
                  ]
                }
              ]
            }
            """;
        IReadOnlyList<Diagnostic> diagnostics =
        [
            new Diagnostic("doc.md", 3, null, "STE100-8.1", Severity.Error, "Semicolons are not permitted in ASD-STE100 prose.", "Split into two separate sentences."),
            new Diagnostic("doc.md", 3, null, "STE100-DICT", Severity.Error, "Avoid 'performed' (a form of 'perform'); use 'started' instead.", "started", [new DictionaryCitation("start", "verb")]),
            new Diagnostic("doc.md", 7, null, "STE100-DICT", Severity.Error, "Avoid 'performs' (a form of 'perform'); use 'starts' instead.", "starts", [new DictionaryCitation("start", "verb")])
        ];
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--format", "json"]);

            // Act: execute the operation being tested
            DiagnosticReporter.Report(context, diagnostics, ["doc.md"], false);

            // Assert: the output equals the golden text (line endings normalized)
            var output = outWriter.ToString().Replace("\r\n", "\n").TrimEnd();
            Assert.Equal(golden.Replace("\r\n", "\n"), output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}
