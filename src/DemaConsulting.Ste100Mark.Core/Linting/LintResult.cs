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
/// <remarks>
///     <para>
///     The mapping to the exit code of the <c>ste100mark</c> tool is exact: <see cref="Success"/> is
///     0, <see cref="Failed"/> is 1, and <see cref="NoFilesMatched"/> is 2. The tool also exits with 1
///     for an invalid argument and for a <see cref="LintConfigurationException"/>, which the library
///     throws and does not return as an outcome. The tool makes one lint run, so it never combines
///     outcomes; see <see cref="LintResult"/> for the rule that gives the same decision for several
///     results.
///     </para>
/// </remarks>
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
///     <para>
///     <b>Combining results.</b> Each call of the <see cref="Linter"/> returns its own result. There is no
///     method that merges results, and a result cannot be created outside the <see cref="Linter"/>.
///     The <c>ste100mark</c> tool does not combine anything: it makes one run (<c>LintFiles</c> when
///     the command line has globs, else <c>LintConfiguredFiles</c>) and maps the
///     <see cref="Outcome"/> of that run to its exit code. To get the decision that one run over all
///     the documents of several calls would give (the calls must use the same
///     <see cref="LinterOptions"/>), apply this rule to the results:
///     <see cref="LintOutcome.Failed"/> when any result is <see cref="LintOutcome.Failed"/> (the error
///     counts and, in strict mode, the warning counts add up, so this is the same as testing the
///     sums); otherwise <see cref="LintOutcome.NoFilesMatched"/> when every result is
///     <see cref="LintOutcome.NoFilesMatched"/>, which means that nothing at all was checked; otherwise
///     <see cref="LintOutcome.Success"/>. "The worst outcome wins" is therefore not the exact rule: a
///     <see cref="LintOutcome.NoFilesMatched"/> result next to a result that checked a file does not
///     fail the combined run, just as one run over both selections would not. If an empty selection
///     must still fail, test <see cref="NoFilesMatched"/> on each result yourself. In the tool,
///     <see cref="LintOutcome.Failed"/> (exit code 1) also takes precedence over
///     <see cref="LintOutcome.NoFilesMatched"/> (exit code 2).
///     </para>
///     <para>
///     For one report, note that <see cref="DiagnosticReporter"/> formats one result. Use one report for each
///     result (each is complete, and each text report ends with its own summary line), or lint all the files
///     in one <c>LintFiles</c> call: a configured run plus an explicit run is the list of the include
///     patterns, then the exclude patterns with a <c>!</c>, then the explicit patterns, because the last
///     matching pattern wins. Several strings cannot be put into one result; the pass or fail rule above
///     still applies to them, and the second example shows the reports.
///     </para>
/// </remarks>
/// <example>
///     Check a result, list each finding, and reproduce the exit code of the tool:
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     var linter = new Linter();
///     LintResult result = linter.Lint("Do not utilize the tool.", "docs/guide.md");
///     foreach (Diagnostic finding in result.Diagnostics)
///     {
///         Console.WriteLine($"{finding.File}({finding.Line}): {finding.Severity} {finding.RuleCode}: {finding.Message}");
///     }
///
///     Console.WriteLine($"{result.ErrorCount} errors, {result.WarningCount} warnings");
///     return (int)result.Outcome; // 0 = success, 1 = failed, 2 = no files matched
///     </code>
///     Combine several results into one decision. Each result has its own report, and the exit code is the
///     one that a single run over all the documents would give:
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     string root = "C:/work/project";
///     Linter linter = Linter.FromDirectory(root, new LinterOptions { Strict = true });
///
///     // Several calls, one result each: the configured files, some explicit files, and one string.
///     var results = new List&lt;LintResult&gt;
///     {
///         linter.LintConfiguredFiles(root),
///         linter.LintFiles(["generated/**/*.md"], root),
///         linter.Lint("Close the valve.", "release-notes.md")
///     };
///
///     // Failed if any result failed; NoFilesMatched only when nothing at all was checked; else Success.
///     LintOutcome outcome =
///         results.Any(r => r.Outcome == LintOutcome.Failed) ? LintOutcome.Failed
///         : results.All(r => r.Outcome == LintOutcome.NoFilesMatched) ? LintOutcome.NoFilesMatched
///         : LintOutcome.Success;
///
///     foreach (LintResult result in results)
///     {
///         Console.WriteLine(DiagnosticReporter.Format(result));
///     }
///
///     return (int)outcome;
///     </code>
///     Get one report and one outcome for the configured files plus explicit files by linting them in one call:
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     string root = "C:/work/project";
///     LintConfig config = LintConfig.FromFile(Path.Combine(root, LintConfig.DefaultFileName));
///     var linter = new Linter(config, new LinterOptions { ConfigDirectory = root, Strict = true });
///
///     // The include patterns (or every Markdown file), the excludes with a "!", then the explicit patterns:
///     // the last matching pattern wins, so an explicit file stays selected even when an exclude names it.
///     var patterns = new List&lt;string&gt;(config.Include.Count > 0 ? config.Include : ["**/*.md"]);
///     patterns.AddRange(config.Exclude.Select(pattern => "!" + pattern));
///     patterns.Add("generated/**/*.md");
///
///     LintResult result = linter.LintFiles(patterns, root);
///     Console.WriteLine(DiagnosticReporter.Format(result, new ReportOptions { Format = OutputFormat.Json }));
///     return (int)result.Outcome;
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
        // Snapshot the lists so a caller that kept or cast the argument cannot change the result.
        Diagnostics = Array.AsReadOnly(diagnostics.ToArray());
        Files = Array.AsReadOnly(files.ToArray());
        Strict = strict;
        ContextLines = contextLines;
        ErrorCount = Diagnostics.Count(d => d.Severity == Severity.Error);
        WarningCount = Diagnostics.Count(d => d.Severity == Severity.Warn);
        NoFilesMatched = Files.Count == 0 && !allowEmptySelection;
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
