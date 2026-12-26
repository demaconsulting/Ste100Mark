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
///     The run inputs and output channels that <see cref="Linter"/> and
///     <see cref="DiagnosticReporter"/> need from their host, so that the linting code does not
///     depend on the host's command-line parsing.
/// </summary>
/// <remarks>
///     This is an internal seam that lets the command-line tool, which implements it, call the
///     linting code across the assembly boundary. It is not a public API.
/// </remarks>
internal interface ILintRunContext
{
    /// <summary>
    ///     Gets the file glob patterns that select the files to lint; empty when the configured
    ///     <c>include</c> list or the default pattern applies.
    /// </summary>
    IReadOnlyList<string> Globs { get; }

    /// <summary>
    ///     Gets the explicit configuration file path, or <see langword="null"/> to search for the
    ///     default configuration file.
    /// </summary>
    string? ConfigFile { get; }

    /// <summary>
    ///     Gets the diagnostic output format.
    /// </summary>
    OutputFormat Format { get; }

    /// <summary>
    ///     Gets the number of source lines reported before and after a finding in the
    ///     <see cref="OutputFormat.JsonDetailed"/> format.
    /// </summary>
    int ContextLines { get; }

    /// <summary>
    ///     Gets a value indicating whether warn-severity findings count as failures for the
    ///     exit code.
    /// </summary>
    bool Strict { get; }

    /// <summary>
    ///     Gets a value indicating whether a file selection that matches zero files is accepted
    ///     instead of treated as a failure.
    /// </summary>
    bool AllowEmpty { get; }

    /// <summary>
    ///     Writes a line of normal output.
    /// </summary>
    /// <param name="message">The message to write.</param>
    void WriteLine(string message);

    /// <summary>
    ///     Writes an error message and records that the run failed.
    /// </summary>
    /// <param name="message">The error message to write.</param>
    void WriteError(string message);

    /// <summary>
    ///     Writes an error message and records that the file selection matched zero files.
    /// </summary>
    /// <param name="message">The error message to write.</param>
    void WriteNoFilesMatchedError(string message);

    /// <summary>
    ///     Records that the run failed, without writing any output.
    /// </summary>
    void MarkFailure();

    /// <summary>
    ///     Records that the file selection matched zero files, without writing any output.
    /// </summary>
    void MarkNoFilesMatched();
}
