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
///     Formats aggregated <see cref="Diagnostic"/> results as either human-readable text or a
///     stable JSON document, and writes the result through the host's <see cref="ILintRunContext"/>
///     output channel.
/// </summary>
/// <remarks>
///     The JSON writer buffers the entire document and writes it in a single
///     <see cref="ILintRunContext.WriteLine"/> call so that stdout remains one parseable JSON value
///     even when the host is not silent; callers that also need to fail the build must
///     use <see cref="ILintRunContext.MarkFailure"/> rather than <see cref="ILintRunContext.WriteError"/>
///     in JSON mode, to avoid interleaving a stderr line with the JSON document when both streams are
///     captured together (for example, by CI log collectors).
/// </remarks>
internal static partial class DiagnosticReporter
{
    /// <summary>
    ///     Writes the diagnostic report for a lint run in the format selected by
    ///     <see cref="ILintRunContext.Format"/>.
    /// </summary>
    /// <param name="context">Output target and format selector.</param>
    /// <param name="diagnostics">Diagnostics collected across all linted files.</param>
    /// <param name="files">
    ///     Relative paths of every file that was actually linted, in the order they were
    ///     evaluated. Reported in full in the JSON schema's <c>files</c> array (see
    ///     <see cref="JsonFileEntry"/>) so a caller can learn exactly which files the effective
    ///     file selection resolved to, instead of only their count.
    /// </param>
    /// <param name="noFilesMatched">
    ///     <see langword="true"/> when the file selection matched zero files and the run is being
    ///     treated as a failure (that is, <c>--allow-empty</c> was not specified); <see langword="false"/>
    ///     otherwise, including when the selection matched zero files but was accepted via
    ///     <c>--allow-empty</c>.
    /// </param>
    /// <param name="details">
    ///     Per-diagnostic detail, parallel to <paramref name="diagnostics"/> (an entry is
    ///     <see langword="null"/> when a diagnostic has none), used only by
    ///     <see cref="OutputFormat.JsonDetailed"/>; <see langword="null"/> means no diagnostic has detail.
    /// </param>
    public static void Report(
        ILintRunContext context,
        IReadOnlyList<Diagnostic> diagnostics,
        IReadOnlyList<string> files,
        bool noFilesMatched,
        IReadOnlyList<FindingDetail?>? details = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(diagnostics);
        ArgumentNullException.ThrowIfNull(files);

        switch (context.Format)
        {
            case OutputFormat.Json:
                WriteJson(context, diagnostics, files, noFilesMatched);
                break;
            case OutputFormat.JsonDetailed:
                WriteJsonDetailed(context, diagnostics, files, noFilesMatched, details);
                break;
            default:
                WriteText(context, diagnostics, files.Count, noFilesMatched);
                break;
        }
    }

    /// <summary>
    ///     Writes one human-readable line per diagnostic, followed by a summary line.
    /// </summary>
    /// <param name="context">Output target.</param>
    /// <param name="diagnostics">Diagnostics to report.</param>
    /// <param name="filesChecked">Number of files that were linted.</param>
    /// <param name="noFilesMatched">
    ///     <see langword="true"/> when the file selection matched zero files and the run is being
    ///     treated as a failure; when <see langword="true"/>, the summary line is replaced with an
    ///     unambiguous failure statement instead of the ordinary zero-count summary.
    /// </param>
    private static void WriteText(ILintRunContext context, IReadOnlyList<Diagnostic> diagnostics, int filesChecked, bool noFilesMatched)
    {
        foreach (var diagnostic in diagnostics)
        {
            var location = diagnostic.Column is { } column
                ? $"{diagnostic.File}:{diagnostic.Line}:{column}"
                : $"{diagnostic.File}:{diagnostic.Line}";

            var severityText = diagnostic.Severity.ToString().ToUpperInvariant();
            var suggestion = diagnostic.Suggestion is null ? string.Empty : $" (Suggestion: {diagnostic.Suggestion})";

            context.WriteLine($"{location}: [{severityText}] {diagnostic.RuleCode} \u2014 {diagnostic.Message}{suggestion}");
        }

        if (noFilesMatched)
        {
            // Deliberately distinct wording from the ordinary summary line below: a bare
            // "Checked 0 file(s): 0 error(s), 0 warning(s)." reads as a clean pass to anyone
            // scanning the output, which is exactly the ambiguity this feature exists to remove.
            context.WriteLine(
                "No files matched the configured file selection; 0 file(s) checked. This run is " +
                "treated as a failure to avoid silently passing on a misconfigured glob or " +
                "include/exclude pattern. Use --allow-empty to accept an intentionally empty file " +
                "selection.");
            return;
        }

        var errorCount = diagnostics.Count(d => d.Severity == Severity.Error);
        var warningCount = diagnostics.Count(d => d.Severity == Severity.Warn);
        context.WriteLine($"Checked {filesChecked} file(s): {errorCount} error(s), {warningCount} warning(s).");
    }

    /// <summary>
    ///     Writes the diagnostics as a single, stable-schema JSON document.
    /// </summary>
    /// <param name="context">Output target.</param>
    /// <param name="diagnostics">Diagnostics to report.</param>
    /// <param name="files">Relative paths of every file that was linted, in evaluated order.</param>
    /// <param name="noFilesMatched">
    ///     <see langword="true"/> when the file selection matched zero files and the run is being
    ///     treated as a failure; threaded through to the <see cref="JsonReport.NoFilesMatched"/>
    ///     field so a JSON-consuming caller does not need to separately know whether
    ///     <c>--allow-empty</c> was specified to disambiguate <c>filesChecked: 0</c>.
    /// </param>
    private static void WriteJson(ILintRunContext context, IReadOnlyList<Diagnostic> diagnostics, IReadOnlyList<string> files, bool noFilesMatched)
    {
        var document = new JsonReport(
            files.Count,
            noFilesMatched,
            diagnostics.Count(d => d.Severity == Severity.Error),
            diagnostics.Count(d => d.Severity == Severity.Warn),
            files.Select(f => new JsonFileEntry(f, "checked")).ToList(),
            diagnostics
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

        var json = JsonSerializer.Serialize(document, JsonReportContext.Default.JsonReport);
        context.WriteLine(json);
    }

    /// <summary>
    ///     Writes the diagnostics as a single JSON document of the detailed schema: every field of
    ///     the default document plus a schema identifier, the context line count and, for dictionary
    ///     findings, a <c>detail</c> object.
    /// </summary>
    /// <param name="context">Output target; <see cref="ILintRunContext.ContextLines"/> is reported.</param>
    /// <param name="diagnostics">Diagnostics to report.</param>
    /// <param name="files">Relative paths of every file that was linted, in evaluated order.</param>
    /// <param name="noFilesMatched">Whether the empty file selection is being treated as a failure.</param>
    /// <param name="details">Per-diagnostic detail, parallel to <paramref name="diagnostics"/>, or <see langword="null"/>.</param>
    private static void WriteJsonDetailed(
        ILintRunContext context,
        IReadOnlyList<Diagnostic> diagnostics,
        IReadOnlyList<string> files,
        bool noFilesMatched,
        IReadOnlyList<FindingDetail?>? details)
    {
        var document = new JsonDetailedReport(
            DetailedSchema,
            context.ContextLines,
            files.Count,
            noFilesMatched,
            diagnostics.Count(d => d.Severity == Severity.Error),
            diagnostics.Count(d => d.Severity == Severity.Warn),
            files.Select(f => new JsonFileEntry(f, "checked")).ToList(),
            diagnostics
                .Select((d, i) => new JsonDetailedDiagnostic(
                    d.File,
                    d.Line,
                    d.Column,
                    d.RuleCode,
                    d.Severity.ToString().ToLowerInvariant(),
                    d.Message,
                    d.Suggestion,
                    d.Citations?.Select(c => new JsonCitation(c.Term, c.Pos)).ToList(),
                    details is not null && i < details.Count ? details[i] : null))
                .ToList());

        var json = JsonSerializer.Serialize(document, JsonDetailedReportContext.Default.JsonDetailedReport);
        context.WriteLine(json);
    }

    /// <summary>
    ///     Schema identifier written as the <c>schema</c> field of the detailed document.
    /// </summary>
    internal const string DetailedSchema = "ste100mark-detailed/1";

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
