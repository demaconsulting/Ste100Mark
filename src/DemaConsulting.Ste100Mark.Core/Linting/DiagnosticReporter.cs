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

using System.Text.Json;
using System.Text.Json.Serialization;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Formats a <see cref="LintResult"/> as human-readable text or as a stable JSON document, the
///     same report the command-line tool writes.
/// </summary>
/// <remarks>
///     <para>
///     <see cref="Format"/> returns the whole report as one string and <see cref="Write"/> writes
///     it, followed by a line break, to a <see cref="TextWriter"/>. The command-line tool uses these
///     same methods, so a host that formats a result with them gets exactly the text or JSON the tool
///     prints. The text report has one line per finding followed by a summary line; lines are joined
///     with <see cref="Environment.NewLine"/> and the string has no trailing line break. The JSON
///     report is one indented document with camel-case names; see the <c>output</c> help topic for
///     its schema.
///     </para>
///     <para>
///     The class is static, keeps no state, writes nothing but to the writer it is given, and is
///     thread-safe.
///     </para>
/// </remarks>
/// <example>
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     var linter = new Linter();
///     LintResult result = linter.Lint("Utilize the tool.", "docs/guide.md");
///     string json = DiagnosticReporter.Format(result, new ReportOptions { Format = OutputFormat.Json });
///     DiagnosticReporter.Write(Console.Out, result);
///     </code>
/// </example>
public static partial class DiagnosticReporter
{
    /// <summary>
    ///     Schema identifier written as the <c>schema</c> field of the detailed JSON document.
    /// </summary>
    public const string DetailedSchema = "ste100mark-detailed/1";

    /// <summary>
    ///     Formats a lint result as one string in the format selected by <paramref name="options"/>.
    /// </summary>
    /// <param name="result">The result to report. Must not be null.</param>
    /// <param name="options">The report options, or <see langword="null"/> for the text format with default wording.</param>
    /// <returns>
    ///     The report. In the text format the lines are joined with <see cref="Environment.NewLine"/>
    ///     and there is no trailing line break; in the JSON formats it is one JSON document.
    /// </returns>
    /// <remarks>
    ///     Pure: no I/O and no shared state. The <see cref="OutputFormat.JsonDetailed"/> report
    ///     contains the per-finding <c>detail</c> only for diagnostics that carry
    ///     <see cref="Diagnostic.Detail"/>, which needs <see cref="LinterOptions.DetailedFindings"/>.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    public static string Format(LintResult result, ReportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        options ??= new ReportOptions();

        return options.Format switch
        {
            OutputFormat.Json => FormatJson(result),
            OutputFormat.JsonDetailed => FormatJsonDetailed(result),
            _ => FormatText(result, options)
        };
    }

    /// <summary>
    ///     Writes the report of a lint result to a writer, followed by a line break.
    /// </summary>
    /// <param name="writer">The destination. Must not be null; it is not disposed or flushed.</param>
    /// <param name="result">The result to report. Must not be null.</param>
    /// <param name="options">The report options, or <see langword="null"/> for the text format with default wording.</param>
    /// <remarks>
    ///     Equivalent to <c>writer.WriteLine(Format(result, options))</c>: the whole report is built
    ///     first and written in a single call, so a JSON document is never interleaved with other
    ///     output on the same stream.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> or <paramref name="result"/> is <see langword="null"/>.</exception>
    public static void Write(TextWriter writer, LintResult result, ReportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteLine(Format(result, options));
    }

    /// <summary>
    ///     Formats one human-readable line per diagnostic, followed by a summary line.
    /// </summary>
    /// <param name="result">The result to report.</param>
    /// <param name="options">The report options.</param>
    /// <returns>The lines joined with <see cref="Environment.NewLine"/>.</returns>
    private static string FormatText(LintResult result, ReportOptions options)
    {
        var lines = new List<string>(result.Diagnostics.Count + 1);
        foreach (var diagnostic in result.Diagnostics)
        {
            var location = diagnostic.Column is { } column
                ? $"{diagnostic.File}:{diagnostic.Line}:{column}"
                : $"{diagnostic.File}:{diagnostic.Line}";

            var severityText = diagnostic.Severity.ToString().ToUpperInvariant();
            var suggestion = diagnostic.Suggestion is null ? string.Empty : $" (Suggestion: {diagnostic.Suggestion})";

            lines.Add($"{location}: [{severityText}] {diagnostic.RuleCode} \u2014 {diagnostic.Message}{suggestion}");
        }

        if (result.NoFilesMatched)
        {
            // Deliberately distinct wording from the ordinary summary line below: a bare
            // "Checked 0 file(s): 0 error(s), 0 warning(s)." reads as a clean pass to anyone
            // scanning the output, which is exactly the ambiguity this feature exists to remove.
            var advice = string.IsNullOrWhiteSpace(options.EmptySelectionAdvice)
                ? string.Empty
                : " " + options.EmptySelectionAdvice;
            lines.Add(
                "No files matched the configured file selection; 0 file(s) checked. This run is " +
                "treated as a failure to avoid silently passing on a misconfigured glob or " +
                "include/exclude pattern." + advice);
        }
        else
        {
            lines.Add($"Checked {result.Files.Count} file(s): {result.ErrorCount} error(s), {result.WarningCount} warning(s).");
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    ///     Formats the result as a single, stable-schema JSON document.
    /// </summary>
    /// <param name="result">The result to report.</param>
    /// <returns>The JSON text.</returns>
    private static string FormatJson(LintResult result)
    {
        var document = new JsonReport(
            result.Files.Count,
            result.NoFilesMatched,
            result.ErrorCount,
            result.WarningCount,
            result.Files.Select(f => new JsonFileEntry(f, "checked")).ToList(),
            result.Diagnostics
                .Select(d => new JsonDiagnostic(
                    d.File,
                    d.Line,
                    d.Column,
                    d.RuleCode,
                    d.Severity.ToString().ToLowerInvariant(),
                    d.Message,
                    d.Suggestion,
                    d.Citations?.Select(c => new JsonCitation(c.Term, c.Pos)).ToList()))
                .ToList());

        return JsonSerializer.Serialize(document, JsonReportContext.Default.JsonReport);
    }

    /// <summary>
    ///     Formats the result as a single JSON document of the detailed schema: every field of the
    ///     default document plus a schema identifier, the context line count and, for dictionary
    ///     findings that carry one, a <c>detail</c> object.
    /// </summary>
    /// <param name="result">The result to report.</param>
    /// <returns>The JSON text.</returns>
    private static string FormatJsonDetailed(LintResult result)
    {
        var document = new JsonDetailedReport(
            DetailedSchema,
            result.ContextLines,
            result.Files.Count,
            result.NoFilesMatched,
            result.ErrorCount,
            result.WarningCount,
            result.Files.Select(f => new JsonFileEntry(f, "checked")).ToList(),
            result.Diagnostics
                .Select(d => new JsonDetailedDiagnostic(
                    d.File,
                    d.Line,
                    d.Column,
                    d.RuleCode,
                    d.Severity.ToString().ToLowerInvariant(),
                    d.Message,
                    d.Suggestion,
                    d.Citations?.Select(c => new JsonCitation(c.Term, c.Pos)).ToList(),
                    d.Detail))
                .ToList());

        return JsonSerializer.Serialize(document, JsonDetailedReportContext.Default.JsonDetailedReport);
    }

    /// <summary>
    ///     Root of the detailed JSON document: the fields of <see cref="JsonReport"/> plus the schema
    ///     identifier and the context line count.
    /// </summary>
    /// <param name="Schema">Schema identifier, <see cref="DetailedSchema"/>.</param>
    /// <param name="ContextLines">Number of context lines requested with <c>--context-lines</c>.</param>
    /// <param name="FilesChecked">Number of files that were linted.</param>
    /// <param name="NoFilesMatched">Whether an empty file selection was treated as a failure.</param>
    /// <param name="ErrorCount">Number of error-severity diagnostics.</param>
    /// <param name="WarningCount">Number of warn-severity diagnostics.</param>
    /// <param name="Files">Every file the file selection resolved to.</param>
    /// <param name="Diagnostics">All diagnostics, in the order they were produced.</param>
    private sealed record JsonDetailedReport(
        string Schema,
        int ContextLines,
        int FilesChecked,
        bool NoFilesMatched,
        int ErrorCount,
        int WarningCount,
        IReadOnlyList<JsonFileEntry> Files,
        IReadOnlyList<JsonDetailedDiagnostic> Diagnostics);

    /// <summary>
    ///     A diagnostic of the detailed document: the eight fields of <see cref="JsonDiagnostic"/>
    ///     (written as <c>null</c> when empty, exactly as in the default document) plus an optional
    ///     <c>detail</c> that is omitted when absent.
    /// </summary>
    /// <param name="File">Path to the Markdown file.</param>
    /// <param name="Line">1-based source line number.</param>
    /// <param name="Column">1-based source column number, or <see langword="null"/>.</param>
    /// <param name="RuleCode">Stable rule identifier.</param>
    /// <param name="Severity">Lowercase severity string.</param>
    /// <param name="Message">Human-readable description.</param>
    /// <param name="Suggestion">Suggested fix, or <see langword="null"/>.</param>
    /// <param name="Citations">Structured approved-term citations, or <see langword="null"/>.</param>
    /// <param name="Detail">Evidence for a dictionary finding; omitted for other rules.</param>
    private sealed record JsonDetailedDiagnostic(
        string File,
        int Line,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] int? Column,
        string RuleCode,
        string Severity,
        string Message,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Suggestion,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] IReadOnlyList<JsonCitation>? Citations,
        FindingDetail? Detail);

    /// <summary>
    ///     Stable JSON schema root: overall summary counts plus the checked-file and diagnostic
    ///     lists.
    /// </summary>
    /// <param name="FilesChecked">Number of files that were linted.</param>
    /// <param name="NoFilesMatched">
    ///     <see langword="true"/> only when the file selection matched zero files and the run was
    ///     treated as a failure (that is, <c>--allow-empty</c> was not specified). This
    ///     disambiguates <paramref name="FilesChecked"/><c> == 0</c>, which by itself cannot
    ///     distinguish a misconfigured glob/include pattern from a genuine clean pass over zero
    ///     files.
    /// </param>
    /// <param name="ErrorCount">Number of <see cref="Severity.Error"/>-severity diagnostics.</param>
    /// <param name="WarningCount">Number of <see cref="Severity.Warn"/>-severity diagnostics.</param>
    /// <param name="Files">
    ///     Every file the effective file selection resolved to, in evaluated order. Lets a caller
    ///     learn exactly which files were in scope without independently reimplementing the tool's
    ///     glob/include/exclude resolution.
    /// </param>
    /// <param name="Diagnostics">All diagnostics, in the order they were produced.</param>
    private sealed record JsonReport(
        int FilesChecked,
        bool NoFilesMatched,
        int ErrorCount,
        int WarningCount,
        IReadOnlyList<JsonFileEntry> Files,
        IReadOnlyList<JsonDiagnostic> Diagnostics);

    /// <summary>
    ///     Stable JSON schema for a single entry in <see cref="JsonReport.Files"/>.
    /// </summary>
    /// <param name="Path">Relative path of the file, using forward slashes.</param>
    /// <param name="Status">
    ///     <c>"checked"</c> for every entry in the current schema. This field exists (rather than
    ///     <see cref="JsonReport.Files"/> being a bare list of path strings) so a future release
    ///     can add <c>"excluded"</c> entries - together with the exclusion reason - without a
    ///     breaking schema change; see the <c>Ste100Mark-Linting-ReportedFiles</c> requirement.
    /// </param>
    private sealed record JsonFileEntry(string Path, string Status);

    /// <summary>
    ///     Stable JSON schema for a single diagnostic entry.
    /// </summary>
    /// <param name="File">Path to the Markdown file the finding relates to.</param>
    /// <param name="Line">1-based source line number.</param>
    /// <param name="Column">1-based source column number, or <see langword="null"/>.</param>
    /// <param name="RuleCode">Stable rule identifier, for example <c>STE100-4.1</c>.</param>
    /// <param name="Severity">Lowercase severity string: <c>"error"</c>, <c>"warn"</c>, or <c>"off"</c>.</param>
    /// <param name="Message">Human-readable description of the violation.</param>
    /// <param name="Suggestion">Suggested fix, or <see langword="null"/>.</param>
    /// <param name="Citations">
    ///     Structured approved-term citations backing <paramref name="Suggestion"/>, or
    ///     <see langword="null"/> when the rule's suggestion is free-text advice rather than a
    ///     dictionary citation, or no approved alternative term exists to cite. Only
    ///     <c>STE100-DICT</c> findings (declared <c>"citationForm"</c> via <c>--list-rules</c>)
    ///     ever populate this; a consumer can use it instead of parsing <paramref name="Suggestion"/>
    ///     prose to recover the term/part-of-speech data. See <see cref="JsonCitation"/>.
    /// </param>
    private sealed record JsonDiagnostic(
        string File,
        int Line,
        int? Column,
        string RuleCode,
        string Severity,
        string Message,
        string? Suggestion,
        IReadOnlyList<JsonCitation>? Citations);

    /// <summary>
    ///     Stable JSON schema for a single entry in <see cref="JsonDiagnostic.Citations"/>: an
    ///     ASD-STE100-style approved term, paired with the grammatical role it is approved in.
    /// </summary>
    /// <param name="Term">The approved replacement term (for example <c>"GIVE"</c>).</param>
    /// <param name="Pos">
    ///     The grammatical role the term is approved in (for example <c>"noun"</c>, <c>"verb"</c>,
    ///     or <c>"general"</c> for a role-independent term), rendered the same way as the
    ///     diagnostic's <c>message</c> part-of-speech wording.
    /// </param>
    private sealed record JsonCitation(string Term, string Pos);

    /// <summary>
    ///     Source-generated JSON serialization context, required for reflection-free, trimming- and
    ///     AOT-safe <see cref="JsonSerializer"/> usage.
    /// </summary>
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
    [JsonSerializable(typeof(JsonReport))]
    private sealed partial class JsonReportContext : JsonSerializerContext;

    /// <summary>
    ///     Source-generated JSON serialization context for the detailed document; it omits null
    ///     properties (the detailed schema leaves out absent optional fields), and the DTO keeps the
    ///     eight default fields explicitly.
    /// </summary>
    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonSerializable(typeof(JsonDetailedReport))]
    private sealed partial class JsonDetailedReportContext : JsonSerializerContext;
}
