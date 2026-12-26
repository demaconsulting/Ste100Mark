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
///     Runs a <see cref="LintRunHost"/> the way the command-line tool runs its host; the linting
///     tests read as <c>Linter.Run(context)</c> through an alias of this class.
/// </summary>
internal static class LintRunner
{
    /// <summary>
    ///     Runs a full lint pass for the host through the public linter API.
    /// </summary>
    /// <param name="host">The host that carries the options and receives the report.</param>
    public static void Run(LintRunHost host) => host.Run();
}

/// <summary>
///     Test host for the linting code: it reads the same options as the command-line tool, runs the
///     public <see cref="Linter"/> API the way the tool does, and writes the report to the console,
///     so the linting tests can run without the command-line tool.
/// </summary>
/// <remarks>
///     It mirrors the command-line tool's host behavior for the options that the linting code
///     uses: positional arguments are globs, <c>--silent</c> suppresses the console output, and
///     the exit code is 1 after a reported failure, 2 after a zero-file selection, and 0 otherwise.
///     The command-line tool tests cover the real host.
/// </remarks>
internal sealed class LintRunHost : IDisposable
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

    /// <summary>Gets the positional glob patterns.</summary>
    public IReadOnlyList<string> Globs { get; private init; } = [];

    /// <summary>Gets the explicit configuration file path, or <see langword="null"/>.</summary>
    public string? ConfigFile { get; private init; }

    /// <summary>Gets the report format.</summary>
    public OutputFormat Format { get; private init; } = OutputFormat.Text;

    /// <summary>Gets the number of context lines of the detailed format.</summary>
    public int ContextLines { get; private init; } = DefaultContextLines;

    /// <summary>Gets a value indicating whether warnings fail the run.</summary>
    public bool Strict { get; private init; }

    /// <summary>Gets a value indicating whether an empty selection is accepted.</summary>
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
    public static LintRunHost Create(string[] args)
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

        return new LintRunHost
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

    /// <summary>
    ///     Runs a full lint pass through the public API the way the command-line tool does: the
    ///     globs, configuration path, report format, and strict flag of this host select the work, the
    ///     report goes to <see cref="WriteLine"/>, and a failure is recorded for <see cref="ExitCode"/>.
    /// </summary>
    public void Run()
    {
        try
        {
            var options = new LinterOptions
            {
                Strict = Strict,
                AllowEmptySelection = AllowEmpty,
                DetailedFindings = Format == OutputFormat.JsonDetailed,
                ContextLines = ContextLines
            };
            var linter = ConfigFile is { } configFile
                ? Linter.FromConfigFile(configFile, options)
                : Linter.FromDirectory(Directory.GetCurrentDirectory(), options);
            var result = Globs.Count > 0 ? linter.LintFiles(Globs) : linter.LintConfiguredFiles();

            WriteLine(DiagnosticReporter.Format(
                result,
                new ReportOptions
                {
                    Format = Format,
                    EmptySelectionAdvice = "Use --allow-empty to accept an intentionally empty file selection."
                }));

            switch (result.Outcome)
            {
                case LintOutcome.NoFilesMatched:
                    if (Format.IsJson())
                    {
                        MarkNoFilesMatched();
                    }
                    else
                    {
                        WriteNoFilesMatchedError("Ste100Mark found no files to check; the file selection matched zero files.");
                    }

                    break;
                case LintOutcome.Failed:
                    if (Format.IsJson())
                    {
                        MarkFailure();
                    }
                    else
                    {
                        var reason = Strict && result.ErrorCount == 0
                            ? $"{result.WarningCount} warning(s) promoted to errors by --strict"
                            : $"{result.ErrorCount} error(s)";
                        WriteError($"Ste100Mark found linting issues ({reason}).");
                    }

                    break;
            }
        }
        catch (LintConfigurationException ex)
        {
            WriteError(ex.Message);
        }
    }

    /// <summary>Writes a line of normal output unless the host is silent.</summary>
    /// <param name="message">The message.</param>
    public void WriteLine(string message)
    {
        if (!_silent)
        {
            Console.WriteLine(message);
        }
    }

    /// <summary>Writes an error message and records the failure.</summary>
    /// <param name="message">The message.</param>
    public void WriteError(string message)
    {
        _hasErrors = true;
        WriteErrorLine(message);
    }

    /// <summary>Writes an error message and records the empty selection.</summary>
    /// <param name="message">The message.</param>
    public void WriteNoFilesMatchedError(string message)
    {
        _noFilesMatched = true;
        WriteErrorLine(message);
    }

    /// <summary>Records the failure without output.</summary>
    public void MarkFailure()
    {
        _hasErrors = true;
    }

    /// <summary>Records the empty selection without output.</summary>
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
