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
///     The options of a report written by <see cref="DiagnosticReporter"/>: the output format and
///     the wording of the empty-selection advice.
/// </summary>
/// <remarks>
///     All properties are init-only, so an instance is immutable and safe to share across threads.
/// </remarks>
/// <example>
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     var linter = new Linter(new LintConfig(), new LinterOptions { DetailedFindings = true });
///     LintResult result = linter.Lint("Utilize the tool.", "docs/guide.md");
///     var options = new ReportOptions { Format = OutputFormat.JsonDetailed };
///     string report = DiagnosticReporter.Format(result, options);
///     </code>
/// </example>
public sealed class ReportOptions
{
    /// <summary>
    ///     The default value of <see cref="EmptySelectionAdvice"/>.
    /// </summary>
    public const string DefaultEmptySelectionAdvice =
        "Set LinterOptions.AllowEmptySelection to accept an intentionally empty file selection.";

    /// <summary>
    ///     Gets the report format. Default <see cref="OutputFormat.Text"/>.
    /// </summary>
    public OutputFormat Format { get; init; } = OutputFormat.Text;

    /// <summary>
    ///     Gets the closing sentence of the text report line for an empty file selection, which names
    ///     how the host accepts an empty selection. Default <see cref="DefaultEmptySelectionAdvice"/>.
    /// </summary>
    /// <remarks>
    ///     The command-line tool sets <c>Use --allow-empty to accept an intentionally empty file
    ///     selection.</c>. Only the text report uses it. An empty or white-space value leaves the
    ///     sentence out.
    /// </remarks>
    public string EmptySelectionAdvice { get; init; } = DefaultEmptySelectionAdvice;
}
