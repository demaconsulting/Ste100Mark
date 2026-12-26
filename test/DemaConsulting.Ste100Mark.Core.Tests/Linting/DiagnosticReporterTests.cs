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

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

using PartOfSpeech = DemaConsulting.Ste100Mark.Core.Linting.PartOfSpeech;

/// <summary>
///     Unit tests for the DiagnosticReporter class.
/// </summary>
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
    ///     Creates a result for the reporter from its parts.
    /// </summary>
    /// <param name="diagnostics">The findings.</param>
    /// <param name="files">The checked files.</param>
    /// <param name="allowEmpty">Whether an empty selection is accepted.</param>
    /// <param name="contextLines">The context line count.</param>
    /// <returns>The result.</returns>
    private static LintResult CreateResult(
        IReadOnlyList<Diagnostic> diagnostics,
        IReadOnlyList<string> files,
        bool allowEmpty = false,
        int contextLines = 2) =>
        new(diagnostics, files, allowEmpty, false, contextLines);

    /// <summary>
    ///     Test that text-format reporting returns one line per diagnostic plus a summary line.
    /// </summary>
    [Fact]
    public void Report_TextFormat_WritesDiagnosticLinesAndSummary()
    {
        // Arrange: a result with an error and a warning
        var result = CreateResult(SampleDiagnostics, ["docs/sample.md"]);

        // Act: format as text (the default)
        var output = DiagnosticReporter.Format(result);

        // Assert: one line per finding and the summary, joined with the platform line break
        var lines = output.Split(Environment.NewLine);
        Assert.Equal(3, lines.Length);
        Assert.Equal(
            "docs/sample.md:3: [ERROR] STE100-8.1 \u2014 Semicolons are not permitted. (Suggestion: Split into two sentences.)",
            lines[0]);
        Assert.Equal("docs/sample.md:5: [WARN] STE100-ADV-PASSIVE \u2014 Possible passive voice.", lines[1]);
        Assert.Equal("Checked 1 file(s): 1 error(s), 1 warning(s).", lines[2]);
        Assert.False(output.EndsWith(Environment.NewLine, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that a finding with a column shows it in the location of the text line.
    /// </summary>
    [Fact]
    public void DiagnosticReporter_Format_DiagnosticWithColumn_WritesLineAndColumn()
    {
        // Arrange: a finding with a known column
        var result = CreateResult(
            [new Diagnostic("a.md", 4, 9, "STE100-4.2", Severity.Error, "Contractions are not permitted.", null)],
            ["a.md"]);

        // Act: format as text
        var output = DiagnosticReporter.Format(result);

        // Assert: the location carries line and column
        Assert.StartsWith("a.md:4:9: [ERROR] STE100-4.2", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that JSON-format reporting returns a single parseable JSON document with the expected
    ///     stable schema fields.
    /// </summary>
    [Fact]
    public void Report_JsonFormat_WritesSingleJsonDocumentWithExpectedSchema()
    {
        // Arrange: a result with an error and a warning
        var result = CreateResult(SampleDiagnostics, ["docs/sample.md"]);

        // Act: format as JSON
        var output = DiagnosticReporter.Format(result, new ReportOptions { Format = OutputFormat.Json });

        // Assert: the stable fields are present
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

    /// <summary>
    ///     Test that JSON-format reporting includes a structured <c>citations</c> array for a
    ///     dictionary diagnostic that has approved-term citations, and writes a JSON <c>null</c> for
    ///     a diagnostic with none.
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

        // Act: format as JSON
        var output = DiagnosticReporter.Format(
            CreateResult(diagnostics, ["docs/sample.md"]),
            new ReportOptions { Format = OutputFormat.Json });

        // Assert: citations are a list for the first finding and null for the second
        using var document = System.Text.Json.JsonDocument.Parse(output);
        var jsonDiagnostics = document.RootElement.GetProperty("diagnostics");
        var citations = jsonDiagnostics[0].GetProperty("citations");
        Assert.Equal(2, citations.GetArrayLength());
        Assert.Equal("effect", citations[0].GetProperty("term").GetString());
        Assert.Equal("noun", citations[0].GetProperty("pos").GetString());
        Assert.Equal("affect", citations[1].GetProperty("term").GetString());
        Assert.Equal("verb", citations[1].GetProperty("pos").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, jsonDiagnostics[1].GetProperty("citations").ValueKind);
    }

    /// <summary>
    ///     Test that reporting an empty diagnostic list still writes a valid zero-count summary.
    /// </summary>
    [Fact]
    public void Report_NoDiagnostics_WritesZeroCountSummary()
    {
        // Arrange: two files checked, no findings
        var result = CreateResult([], ["docs/a.md", "docs/b.md"]);

        // Act: format as text
        var output = DiagnosticReporter.Format(result);

        // Assert: the summary line is the whole report
        Assert.Equal("Checked 2 file(s): 0 error(s), 0 warning(s).", output);
    }

    /// <summary>
    ///     Test that an unaccepted empty selection writes the distinct failure wording with the
    ///     default advice, so a caller scanning only the text cannot mistake it for a clean pass.
    /// </summary>
    [Fact]
    public void Report_NoFilesMatchedTrue_WritesFailureSummaryLine()
    {
        // Arrange: nothing checked and an empty selection that is not accepted
        var result = CreateResult([], []);

        // Act: format as text with the default wording
        var output = DiagnosticReporter.Format(result);

        // Assert: distinct wording, library advice, no ambiguous summary
        Assert.True(result.NoFilesMatched);
        Assert.StartsWith("No files matched the configured file selection; 0 file(s) checked.", output, StringComparison.Ordinal);
        Assert.EndsWith(ReportOptions.DefaultEmptySelectionAdvice, output, StringComparison.Ordinal);
        Assert.DoesNotContain("Checked 0 file(s): 0 error(s), 0 warning(s).", output);
    }

    /// <summary>
    ///     Test that the host-supplied advice replaces the default closing sentence of the empty
    ///     selection line, as the command-line tool does with <c>--allow-empty</c>.
    /// </summary>
    [Fact]
    public void DiagnosticReporter_Format_NoFilesMatchedWithCustomAdvice_UsesTheAdvice()
    {
        // Arrange: an unaccepted empty selection and the command-line tool's advice
        var result = CreateResult([], []);
        var options = new ReportOptions { EmptySelectionAdvice = "Use --allow-empty to accept an intentionally empty file selection." };

        // Act: format as text
        var output = DiagnosticReporter.Format(result, options);

        // Assert: the exact wording the command-line tool writes
        Assert.Equal(
            "No files matched the configured file selection; 0 file(s) checked. This run is treated as a failure " +
            "to avoid silently passing on a misconfigured glob or include/exclude pattern. " +
            "Use --allow-empty to accept an intentionally empty file selection.",
            output);
    }

    /// <summary>
    ///     Test that an empty advice leaves the closing sentence out without a trailing space.
    /// </summary>
    [Fact]
    public void DiagnosticReporter_Format_NoFilesMatchedWithEmptyAdvice_OmitsTheAdvice()
    {
        // Arrange: an unaccepted empty selection with no advice wanted
        var result = CreateResult([], []);

        // Act: format as text with an empty advice
        var output = DiagnosticReporter.Format(result, new ReportOptions { EmptySelectionAdvice = string.Empty });

        // Assert: the sentence ends with the fixed text
        Assert.EndsWith("include/exclude pattern.", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an accepted empty selection keeps the ordinary zero-count summary wording, so
    ///     the accepted-empty scenario still reads as a normal clean pass.
    /// </summary>
    [Fact]
    public void Report_NoFilesMatchedFalseWithZeroFilesChecked_WritesZeroCountSummary()
    {
        // Arrange: nothing checked and the empty selection is accepted
        var result = CreateResult([], [], allowEmpty: true);

        // Act: format as text
        var output = DiagnosticReporter.Format(result);

        // Assert: the ordinary summary is used
        Assert.False(result.NoFilesMatched);
        Assert.Equal("Checked 0 file(s): 0 error(s), 0 warning(s).", output);
    }

    /// <summary>
    ///     Test that JSON-format reporting includes an explicit <c>noFilesMatched: true</c> field
    ///     when the selection matched zero files and was not accepted.
    /// </summary>
    [Fact]
    public void Report_JsonFormat_NoFilesMatchedTrue_IncludesNoFilesMatchedField()
    {
        // Arrange: nothing checked and an empty selection that is not accepted
        var result = CreateResult([], []);

        // Act: format as JSON
        var output = DiagnosticReporter.Format(result, new ReportOptions { Format = OutputFormat.Json });

        // Assert: the fields disambiguate a bare filesChecked of zero
        Assert.Contains("\"filesChecked\": 0", output);
        Assert.Contains("\"noFilesMatched\": true", output);
        Assert.Contains("\"files\": []", output);
    }

    /// <summary>
    ///     Test that Write adds exactly one line break after the formatted report.
    /// </summary>
    [Fact]
    public void DiagnosticReporter_Write_WritesFormattedReportAndOneLineBreak()
    {
        // Arrange: a writer and a result
        var result = CreateResult(SampleDiagnostics, ["docs/sample.md"]);
        using var writer = new StringWriter();

        // Act: write the report
        DiagnosticReporter.Write(writer, result);

        // Assert: the text equals Format plus the writer's line break
        Assert.Equal(DiagnosticReporter.Format(result) + writer.NewLine, writer.ToString());
    }

    /// <summary>
    ///     Test that a null result or writer is rejected.
    /// </summary>
    [Fact]
    public void DiagnosticReporter_FormatAndWrite_NullArguments_ThrowArgumentNullException()
    {
        // Arrange / Act / Assert: each null argument is refused
        Assert.Throws<ArgumentNullException>(() => DiagnosticReporter.Format(null!));
        Assert.Throws<ArgumentNullException>(() => DiagnosticReporter.Write(new StringWriter(), null!));
        Assert.Throws<ArgumentNullException>(() => DiagnosticReporter.Write(null!, CreateResult([], [])));
    }

    /// <summary>
    ///     Test that the detailed JSON report keeps every default field for each diagnostic, adds the
    ///     schema and context size, and attaches detail only to diagnostics that have one.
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
            [new DictionaryCitation("carry out", "verb")])
        {
            Evidence = evidence
        };
        var detail = FindingDetail.Build(dictionary, ["", "", "We perform it."], 2);
        var withDetail = dictionary with { Detail = detail, Evidence = null };

        // Act: write the detailed report
        var output = DiagnosticReporter.Format(
            CreateResult([structural, withDetail], ["doc.md"]),
            new ReportOptions { Format = OutputFormat.JsonDetailed });

        // Assert: schema first, existing fields kept (null column), detail only on the second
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

    /// <summary>
    ///     Test that the default JSON format never writes the detail of a diagnostic.
    /// </summary>
    [Fact]
    public void Report_JsonDefaultWithDetails_IgnoresDetail()
    {
        // Arrange: a diagnostic with and without a detail object
        var plain = new Diagnostic("doc.md", 1, null, "STE100-8.1", Severity.Error, "Semicolons are not permitted.", "Split.");
        var detail = new FindingDetail(
            new FindingSpan(1, 1, 1, 2, 0, 1, true),
            new FindingSentence("x", false),
            null,
            "paragraph",
            new FindingMatch("x", "x", "base", ["base"], "verb", []),
            new FindingTagger(null, null, null, null, 0.9, null, null, null, null, "inconclusive", "n", "n"),
            new FindingConfidence("certain", "role-confident"),
            [],
            new FindingSuppression("w", []));
        var options = new ReportOptions { Format = OutputFormat.Json };

        // Act: report both
        var withoutDetail = DiagnosticReporter.Format(CreateResult([plain], ["doc.md"]), options);
        var withDetail = DiagnosticReporter.Format(CreateResult([plain with { Detail = detail }], ["doc.md"]), options);

        // Assert: identical output
        Assert.Equal(withoutDetail, withDetail);
    }

    /// <summary>
    ///     Test that the default JSON output of a fixed scenario (a structural finding plus two
    ///     dictionary findings with citations) is byte-identical to a golden string, so the default
    ///     schema stays frozen.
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

        // Act: format as default JSON
        var output = DiagnosticReporter.Format(
            CreateResult(diagnostics, ["doc.md"]),
            new ReportOptions { Format = OutputFormat.Json });

        // Assert: the output equals the golden text (line endings normalized)
        Assert.Equal(golden.Replace("\r\n", "\n"), output.Replace("\r\n", "\n"));
    }
}
