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

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Represents a single lint finding produced by a structural rule or the dictionary check.
/// </summary>
/// <remarks>
///     A plain, immutable record: a diagnostic is created by the linter and never changes
///     afterwards, so it is safe to keep, compare (value equality), and share across threads. The
///     collections it exposes must be treated as read-only. Diagnostics are returned in the
///     <see cref="LintResult.Diagnostics"/> list in the order the files were linted and, within a
///     file, the structural findings followed by the dictionary findings.
/// </remarks>
/// <param name="File">
///     Display path of the Markdown file the finding relates to: the path relative to the base
///     directory of the run, with forward slashes, or the <c>displayPath</c> given to
///     <see cref="Linter.Lint"/>.
/// </param>
/// <param name="Line">1-based source line number where the finding begins.</param>
/// <param name="Column">
///     1-based source column number where the finding begins, or <see langword="null"/> when the
///     rule that produced the finding does not track column-level position.
/// </param>
/// <param name="RuleCode">
///     Stable identifier of the rule that produced the finding, for example <c>STE100-4.1</c> for
///     the sentence word-count rule or <c>STE100-DICT</c> for the dictionary check. See
///     <see cref="RuleCodes"/> and <see cref="RuleCatalog"/>.
/// </param>
/// <param name="Severity">
///     Effective severity of the finding as resolved from the configuration: <see cref="Severity.Warn"/>
///     or <see cref="Severity.Error"/>. Strict mode never changes it.
/// </param>
/// <param name="Message">Human-readable description of the violation.</param>
/// <param name="Suggestion">
///     Optional suggested fix (for example an approved alternative word), or <see langword="null"/>
///     when the rule has no specific suggestion to offer.
/// </param>
/// <param name="Citations">
///     Structured approved-term citations backing <paramref name="Suggestion"/>, or
///     <see langword="null"/> when the suggestion is free-text advice or no approved alternative
///     exists. Only <c>STE100-DICT</c> findings (declared <c>citationForm</c> in
///     <see cref="RuleCatalog"/>) can carry citations; they let a consumer use the term and part of
///     speech without parsing the prose of <paramref name="Suggestion"/>.
/// </param>
/// <example>
///     Read the fields of a finding, and the approved terms that back its suggestion:
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     LintResult result = new Linter().Lint("Utilize the tool.", "docs/guide.md");
///     foreach (Diagnostic finding in result.Diagnostics)
///     {
///         string where = finding.Column is int column ? $"{finding.Line}:{column}" : $"{finding.Line}";
///         Console.WriteLine($"{finding.File}:{where} {finding.RuleCode} {finding.Message}");
///         foreach (DictionaryCitation citation in finding.Citations ?? [])
///         {
///             Console.WriteLine($"  use {citation.Term} ({citation.Pos})");
///         }
///     }
///     </code>
/// </example>
public sealed record Diagnostic(
    string File,
    int Line,
    int? Column,
    string RuleCode,
    Severity Severity,
    string Message,
    string? Suggestion,
    IReadOnlyList<DictionaryCitation>? Citations = null)
{
    /// <summary>The read-only snapshot of the citations that were supplied.</summary>
    private readonly IReadOnlyList<DictionaryCitation>? _citations = Snapshot(Citations);

    /// <summary>
    ///     Gets the structured approved-term citations backing <see cref="Suggestion"/>, or
    ///     <see langword="null"/> when the suggestion is free-text advice or no approved alternative
    ///     exists. The list is a read-only snapshot taken when the diagnostic is created, so changing
    ///     the list that was passed in does not change the diagnostic.
    /// </summary>
    public IReadOnlyList<DictionaryCitation>? Citations
    {
        get => _citations;
        init => _citations = Snapshot(value);
    }
    /// <summary>
    ///     Gets the detailed evidence for a dictionary finding (location, sentence, context lines,
    ///     match and tagger evidence, confidence class, and suppression hints), or
    ///     <see langword="null"/>.
    /// </summary>
    /// <remarks>
    ///     Filled only for dictionary findings, and only when the run was created with
    ///     <see cref="LinterOptions.DetailedFindings"/> set to <see langword="true"/>. It is written
    ///     to the report only by <see cref="OutputFormat.JsonDetailed"/>.
    /// </remarks>
    public FindingDetail? Detail { get; init; }

    /// <summary>
    ///     Gets the raw match and tagger evidence the dictionary check collected; the linter turns it
    ///     into <see cref="Detail"/> and then clears it so a result does not keep prose segments alive.
    /// </summary>
    internal DictionaryEvidence? Evidence { get; init; }

    /// <summary>
    ///     Copies a citation list into a read-only snapshot that the caller cannot change.
    /// </summary>
    /// <param name="citations">The list to copy, or <see langword="null"/>.</param>
    /// <returns>The snapshot, or <see langword="null"/> when <paramref name="citations"/> is <see langword="null"/>.</returns>
    private static IReadOnlyList<DictionaryCitation>? Snapshot(IReadOnlyList<DictionaryCitation>? citations) =>
        citations is null ? null : Array.AsReadOnly(citations.ToArray());
}

/// <summary>
///     One structured approved-term citation backing a <see cref="Diagnostic.Citations"/> list:
///     an ASD-STE100 style approved term, paired with the grammatical role it is approved in.
/// </summary>
/// <param name="Term">The approved replacement term (for example <c>"GIVE"</c>).</param>
/// <param name="Pos">
///     The grammatical role the term is approved in, rendered as in the diagnostic message (for
///     example <c>"noun"</c>, <c>"verb"</c>, or <c>"general"</c> for a role-independent term).
/// </param>
public sealed record DictionaryCitation(string Term, string Pos);
