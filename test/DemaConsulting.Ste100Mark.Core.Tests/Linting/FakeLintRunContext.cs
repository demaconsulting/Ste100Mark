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

/// <summary>
///     Test host for the linting code: an <see cref="ILintRunContext"/> that reads the same
///     options as the command-line tool and writes to the console, so the linting tests can run
///     without the command-line tool.
/// </summary>
/// <remarks>
///     It mirrors the command-line tool's host behavior for the options that the linting code
///     uses: positional arguments are globs, <c>--silent</c> suppresses the console output, and
///     the exit code is 1 after a reported failure, 2 after a zero-file selection, and 0 otherwise.
///     The command-line tool tests cover the real host.
/// </remarks>
internal sealed class FakeLintRunContext : ILintRunContext, IDisposable
{
    /// <summary>
    ///     Exit code after a file selection that matched zero files.
    /// </summary>
    internal const int NoFilesMatchedExitCode = 2;

    /// <summary>
    ///     Number of context lines when <c>--context-lines</c> is not given.
    /// </summary>
    private const int DefaultContextLines = 2;

    private bool _silent;
    private bool _hasErrors;
    private bool _noFilesMatched;

    /// <inheritdoc />
    public IReadOnlyList<string> Globs { get; private init; } = [];

    /// <inheritdoc />
    public string? ConfigFile { get; private init; }

    /// <inheritdoc />
    public OutputFormat Format { get; private init; } = OutputFormat.Text;

    /// <inheritdoc />
    public int ContextLines { get; private init; } = DefaultContextLines;

    /// <inheritdoc />
    public bool Strict { get; private init; }

    /// <inheritdoc />
    public bool AllowEmpty { get; private init; }

    /// <summary>
    ///     Gets the exit code: 1 after a reported failure, 2 after a zero-file selection, else 0.
    /// </summary>
    public int ExitCode
    {
        get
        {
            if (_hasErrors)
            {
                return 1;
            }

            return _noFilesMatched ? NoFilesMatchedExitCode : 0;
        }
    }

    /// <summary>
    ///     Creates a host from command-line style arguments.
    /// </summary>
    /// <param name="args">
    ///     Positional globs plus <c>--silent</c>, <c>--strict</c>, <c>--allow-empty</c>,
    ///     <c>--config</c>, <c>--format</c>, and <c>--context-lines</c>.
    /// </param>
    /// <returns>The host.</returns>
    public static FakeLintRunContext Create(string[] args)
    {
        var globs = new List<string>();
        string? configFile = null;
        var format = OutputFormat.Text;
        var contextLines = DefaultContextLines;
        var strict = false;
        var allowEmpty = false;
        var silent = false;

        var remaining = new Queue<string>(args);
        while (remaining.Count > 0)
        {
            var arg = remaining.Dequeue();
            switch (arg)
            {
                case "--silent":
                    silent = true;
                    break;
                case "--strict":
                    strict = true;
                    break;
                case "--allow-empty":
                    allowEmpty = true;
                    break;
                case "--config":
                    configFile = remaining.Dequeue();
                    break;
                case "--format":
                    format = remaining.Dequeue() switch
                    {
                        "json" => OutputFormat.Json,
                        "json-detailed" => OutputFormat.JsonDetailed,
                        _ => OutputFormat.Text
                    };
                    break;
                case "--context-lines":
                    contextLines = int.Parse(remaining.Dequeue());
                    break;
                default:
                    globs.Add(arg);
                    break;
            }
        }

        return new FakeLintRunContext
        {
            Globs = globs,
            ConfigFile = configFile,
            Format = format,
            ContextLines = contextLines,
            Strict = strict,
            AllowEmpty = allowEmpty,
            _silent = silent
        };
    }

    /// <inheritdoc />
    public void WriteLine(string message)
    {
        if (!_silent)
        {
            Console.WriteLine(message);
        }
    }

    /// <inheritdoc />
    public void WriteError(string message)
    {
        _hasErrors = true;
        WriteErrorLine(message);
    }

    /// <inheritdoc />
    public void WriteNoFilesMatchedError(string message)
    {
        _noFilesMatched = true;
        WriteErrorLine(message);
    }

    /// <inheritdoc />
    public void MarkFailure()
    {
        _hasErrors = true;
    }

    /// <inheritdoc />
    public void MarkNoFilesMatched()
    {
        _noFilesMatched = true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // Nothing to release; the host exists so tests can use the same 'using' pattern as the real host.
    }

    /// <summary>
    ///     Writes an error line to the error console unless the host is silent.
    /// </summary>
    /// <param name="message">The error message.</param>
    private void WriteErrorLine(string message)
    {
        if (!_silent)
        {
            Console.Error.WriteLine(message);
        }
    }
}
