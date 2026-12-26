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
///     The pass or fail outcome of a lint run. The numeric values equal the exit codes of the
///     command-line tool, so a host can reproduce them with a cast.
/// </summary>
public enum LintOutcome
{
    /// <summary>
    ///     The run passed (exit code 0): no error findings and, in strict mode, no warnings.
    /// </summary>
    Success = 0,

    /// <summary>
    ///     The run failed (exit code 1): at least one <see cref="Severity.Error"/> finding, or, in
    ///     strict mode, at least one <see cref="Severity.Warn"/> finding.
    /// </summary>
    Failed = 1,

    /// <summary>
    ///     The file selection matched no file and <see cref="LinterOptions.AllowEmptySelection"/>
    ///     was not set (exit code 2).
    /// </summary>
    NoFilesMatched = 2
}

/// <summary>
///     The result of one lint run: the findings, the files that were checked, and the pass or fail
///     decision.
/// </summary>
/// <remarks>
///     <para>
///     A result is created only by the <see cref="Linter"/> and is read-only: the lists must be
///     treated as read-only and the object is safe to share across threads. Pass it to
///     <see cref="DiagnosticReporter"/> to produce the text or JSON report, which is identical to the
///     one the command-line tool writes.
///     </para>
///     <para>
///     <see cref="Outcome"/> reproduces the pass or fail decision of the command-line tool, with
///     this precedence: <see cref="LintOutcome.NoFilesMatched"/> when nothing was checked and an
///     empty selection is not allowed; otherwise <see cref="LintOutcome.Failed"/> when
///     <see cref="ErrorCount"/> is above 0, or, in strict mode, when <see cref="WarningCount"/> is
///     above 0; otherwise <see cref="LintOutcome.Success"/>.
///     </para>
/// </remarks>
/// <example>
///     Check a result, list each finding, and reproduce the exit code of the tool:
///     <code language="csharp">
///     LintResult result = linter.Lint("Do not utilize the tool.", "docs/guide.md");
///     foreach (Diagnostic finding in result.Diagnostics)
///     {
///         Console.WriteLine($"{finding.File}({finding.Line}): {finding.Severity} {finding.RuleCode}: {finding.Message}");
///     }
///
///     Console.WriteLine($"{result.ErrorCount} errors, {result.WarningCount} warnings");
///     return (int)result.Outcome; // 0 = success, 1 = failed, 2 = no files matched
///     </code>
/// </example>
public sealed class LintResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="LintResult"/> class.
    /// </summary>
    /// <param name="diagnostics">All findings, in the order they were produced.</param>
    /// <param name="files">Display paths of the checked files, in evaluated order.</param>
    /// <param name="allowEmptySelection">Whether an empty selection is accepted.</param>
    /// <param name="strict">Whether warnings fail the run.</param>
    /// <param name="contextLines">The number of context lines the detailed findings carry.</param>
    internal LintResult(
        IReadOnlyList<Diagnostic> diagnostics,
        IReadOnlyList<string> files,
        bool allowEmptySelection,
        bool strict,
        int contextLines)
    {
        Diagnostics = diagnostics;
        Files = files;
        Strict = strict;
        ContextLines = contextLines;
        ErrorCount = diagnostics.Count(d => d.Severity == Severity.Error);
        WarningCount = diagnostics.Count(d => d.Severity == Severity.Warn);
        NoFilesMatched = files.Count == 0 && !allowEmptySelection;
    }

    /// <summary>
    ///     Gets the findings, in the order the files were checked and, within a file, the structural
    ///     findings followed by the dictionary findings. Never <see langword="null"/>; read-only.
    /// </summary>
    public IReadOnlyList<Diagnostic> Diagnostics { get; }

    /// <summary>
    ///     Gets the display paths of the files that were checked, with forward slashes, in evaluated
    ///     order. For a string it holds the one display path. Never <see langword="null"/>; read-only.
    /// </summary>
    public IReadOnlyList<string> Files { get; }

    /// <summary>
    ///     Gets the number of <see cref="Severity.Error"/> findings.
    /// </summary>
    public int ErrorCount { get; }

    /// <summary>
    ///     Gets the number of <see cref="Severity.Warn"/> findings.
    /// </summary>
    public int WarningCount { get; }

    /// <summary>
    ///     Gets a value indicating whether the file selection matched no file while
    ///     <see cref="LinterOptions.AllowEmptySelection"/> was not set. The JSON reports carry it as
    ///     <c>noFilesMatched</c>.
    /// </summary>
    public bool NoFilesMatched { get; }

    /// <summary>
    ///     Gets a value indicating whether warnings fail the run (<see cref="LinterOptions.Strict"/>).
    /// </summary>
    public bool Strict { get; }

    /// <summary>
    ///     Gets the number of context lines that <see cref="Diagnostic.Detail"/> carries; the
    ///     detailed JSON report writes it as <c>contextLines</c>.
    /// </summary>
    public int ContextLines { get; }

    /// <summary>
    ///     Gets the pass or fail outcome, which equals the exit code of the command-line tool for
    ///     the same inputs.
    /// </summary>
    public LintOutcome Outcome
    {
        get
        {
            if (NoFilesMatched)
            {
                return LintOutcome.NoFilesMatched;
            }

            // Exit-code semantics: any error-severity finding always fails the run; in strict mode,
            // warn-severity findings fail it too, while their reported severity stays untouched.
            return ErrorCount > 0 || (Strict && WarningCount > 0) ? LintOutcome.Failed : LintOutcome.Success;
        }
    }

    /// <summary>
    ///     Gets a value indicating whether the run passed (<see cref="Outcome"/> is
    ///     <see cref="LintOutcome.Success"/>).
    /// </summary>
    public bool IsSuccess => Outcome == LintOutcome.Success;
}
