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
///     Identifies the report format <see cref="DiagnosticReporter"/> writes (the <c>--format</c> value
///     of the command-line tool).
/// </summary>
/// <remarks>
///     A small, closed set so that the reporter can switch on it exhaustively. An undefined value
///     is written as <see cref="Text"/>.
/// </remarks>
public enum OutputFormat
{
    /// <summary>
    ///     Human-readable, line-oriented diagnostic output (the default).
    /// </summary>
    Text,

    /// <summary>
    ///     Machine-readable, structured JSON diagnostic output for CI consumption.
    /// </summary>
    Json,

    /// <summary>
    ///     Machine-readable JSON diagnostic output that carries every field of <see cref="Json"/>
    ///     plus per-finding evidence (span, sentence, context lines, match and tagger evidence,
    ///     confidence class, and suppression hints) for agents and other tooling. The evidence is
    ///     present only when the <see cref="LintResult"/> was produced with
    ///     <see cref="LinterOptions.DetailedFindings"/> set.
    /// </summary>
    JsonDetailed
}

/// <summary>
///     Helpers for <see cref="OutputFormat"/>.
/// </summary>
public static class OutputFormatExtensions
{
    /// <summary>
    ///     Determines whether a format writes a JSON document (and so must keep the output channel
    ///     free of any other text).
    /// </summary>
    /// <param name="format">The output format.</param>
    /// <returns>
    ///     <see langword="true"/> for <see cref="OutputFormat.Json"/> and
    ///     <see cref="OutputFormat.JsonDetailed"/>; otherwise <see langword="false"/>.
    /// </returns>
    public static bool IsJson(this OutputFormat format)
    {
        return format is OutputFormat.Json or OutputFormat.JsonDetailed;
    }
}
