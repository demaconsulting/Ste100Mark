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

using DemaConsulting.FileScope;
using DemaConsulting.Ste100Mark.Core.Linting;
using DemaConsulting.Ste100Mark.Utilities;

namespace DemaConsulting.Ste100Mark.Cli;

/// <summary>
///     Context class that handles command-line arguments and program output.
/// </summary>
internal sealed class Context : IDisposable
{
    /// <summary>
    ///     Log file stream writer (if logging is enabled).
    /// </summary>
    private StreamWriter? _logWriter;

    /// <summary>
    ///     Indicates whether errors have been reported.
    /// </summary>
    private bool _hasErrors;

    /// <summary>
    ///     Indicates whether the file selection matched zero files and this was not accepted via
    ///     <see cref="AllowEmpty"/>.
    /// </summary>
    private bool _noFilesMatched;

    /// <summary>
    ///     Gets a value indicating whether the version flag was specified.
    /// </summary>
    public bool Version { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the help flag was specified.
    /// </summary>
    public bool Help { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the silent flag was specified.
    /// </summary>
    public bool Silent { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the validate flag was specified.
    /// </summary>
    public bool Validate { get; private init; }

    /// <summary>
    ///     Gets the validation results file path.
    /// </summary>
    public string? ResultsFile { get; private init; }

    /// <summary>
    ///     Gets the heading depth for markdown output (default is 1).
    /// </summary>
    public int HeadingDepth { get; private init; } = 1;

    /// <summary>
    ///     Gets the positional glob patterns supplied on the command line.
    /// </summary>
    /// <remarks>
    ///     These are the non-flag tokens (tokens that do not begin with <c>-</c>) collected from
    ///     the argument list, in the order they were supplied. When empty, the linter falls back
    ///     to the <c>include</c>/<c>exclude</c> patterns from the resolved lint configuration file.
    /// </remarks>
    public IReadOnlyList<string> Globs { get; private init; } = [];

    /// <summary>
    ///     Gets the path to the lint configuration file supplied via <c>--config</c>, or
    ///     <see langword="null"/> when not specified.
    /// </summary>
    /// <remarks>
    ///     When <see langword="null"/>, the linter looks for <c>.ste100mark.yaml</c> in the
    ///     current working directory and proceeds with built-in defaults if that file is absent.
    /// </remarks>
    public string? ConfigFile { get; private init; }

    /// <summary>
    ///     Gets the diagnostic output format selected via <c>--format</c> (default is
    ///     <see cref="OutputFormat.Text"/>).
    /// </summary>
    public OutputFormat Format { get; private init; } = OutputFormat.Text;

    /// <summary>
    ///     Gets the number of source lines of context written before and after a finding in the
    ///     <see cref="OutputFormat.JsonDetailed"/> format, selected via <c>--context-lines</c>
    ///     (0 to <see cref="MaxContextLines"/>, default <see cref="DefaultContextLines"/>).
    /// </summary>
    /// <remarks>
    ///     Only meaningful for <see cref="OutputFormat.JsonDetailed"/>; the option is rejected with
    ///     any other format.
    /// </remarks>
    public int ContextLines { get; private init; } = DefaultContextLines;

    /// <summary>
    ///     Default value of <see cref="ContextLines"/>.
    /// </summary>
    internal const int DefaultContextLines = LinterOptions.DefaultContextLines;

    /// <summary>
    ///     Largest accepted value of <see cref="ContextLines"/>.
    /// </summary>
    internal const int MaxContextLines = LinterOptions.MaxContextLines;

    /// <summary>
    ///     Gets a value indicating whether the strict flag was specified.
    /// </summary>
    /// <remarks>
    ///     When <see langword="true"/>, the linter promotes all <c>warn</c>-severity findings to
    ///     <c>error</c> severity for exit-code purposes only; reported severities are unaffected.
    /// </remarks>
    public bool Strict { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the <c>--allow-empty</c> flag was specified.
    /// </summary>
    /// <remarks>
    ///     A file selection (positional globs, or configured <c>include</c>/<c>exclude</c>
    ///     patterns) that matches zero files is treated as a failure by default, because it is
    ///     otherwise indistinguishable from a genuine clean pass to a caller that only inspects
    ///     the exit code - a typo'd glob or a moved directory could silently "pass" a CI job that
    ///     verified nothing. Setting this flag opts a specific invocation out of that failure for
    ///     scenarios where an empty match is legitimately expected (for example, a glob scoped to
    ///     an optional directory that does not always exist).
    /// </remarks>
    public bool AllowEmpty { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the <c>--list-rules</c> flag was specified.
    /// </summary>
    /// <remarks>
    ///     When <see langword="true"/>, the program dispatches to an alternate path that emits
    ///     the machine-readable rule catalog as JSON and exits, without requiring any Markdown
    ///     file selection to exist.
    /// </remarks>
    public bool ListRules { get; private init; }

    /// <summary>
    ///     Gets the file-access options given on the command line (<c>--file-access</c> and
    ///     <c>--allow-root</c>), parsed by the shared FileScope helper.
    /// </summary>
    /// <remarks>
    ///     With neither option the mode is <c>follow</c>, which reads any path as earlier versions did.
    ///     The program creates the scope for the files that the configuration names from this object.
    /// </remarks>
    public FileAccessCommandLine FileAccess { get; private init; } = new();

    /// <summary>
    ///     Exit code returned by <see cref="ExitCode"/> when the file selection matched zero files
    ///     and <see cref="AllowEmpty"/> was not specified.
    /// </summary>
    /// <remarks>
    ///     This is distinct from the normal failure exit code (<c>1</c>) so that automation can
    ///     tell "checked N files, found lint violations" apart from "checked nothing" without
    ///     inspecting the diagnostic report. Documented in <see cref="Program"/>'s help text.
    /// </remarks>
    internal const int NoFilesMatchedExitCode = 2;

    /// <summary>
    ///     Gets the proposed exit code for the application: 0 for success, 1 when lint/argument
    ///     errors were reported, or <see cref="NoFilesMatchedExitCode"/> (2) when the file
    ///     selection matched zero files and <see cref="AllowEmpty"/> was not specified.
    /// </summary>
    /// <remarks>
    ///     <c>_hasErrors</c> takes precedence over <c>_noFilesMatched</c>. The two conditions are
    ///     not expected to co-occur in practice - a zero-file run produces no diagnostics, and
    ///     configuration/dictionary load failures short-circuit before file resolution runs - but
    ///     the ordering is a defensive guarantee that a genuine reported error is never masked by
    ///     the zero-files exit code.
    /// </remarks>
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
    ///     Private constructor - use Create factory method instead.
    /// </summary>
    private Context()
    {
    }

    /// <summary>
    ///     Creates a Context instance from command-line arguments.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>A new Context instance.</returns>
    /// <exception cref="ArgumentException">Thrown when arguments are invalid.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the specified log file cannot be opened.</exception>
    public static Context Create(string[] args)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(args);

        var parser = new ArgumentParser();
        parser.ParseArguments(args);

        var result = new Context
        {
            Version = parser.Version,
            Help = parser.Help,
            Silent = parser.Silent,
            Validate = parser.Validate,
            ResultsFile = parser.ResultsFile,
            HeadingDepth = parser.HeadingDepth,
            Globs = parser.Globs,
            ConfigFile = parser.ConfigFile,
            Format = parser.Format,
            ContextLines = parser.ContextLines,
            Strict = parser.Strict,
            AllowEmpty = parser.AllowEmpty,
            ListRules = parser.ListRules,
            FileAccess = parser.FileAccess
        };

        // Open log file if specified
        if (parser.LogFile != null)
        {
            result.OpenLogFile(parser.LogFile);
        }

        return result;
    }

    /// <summary>
    ///     Opens the log file for writing
    /// </summary>
    /// <param name="logFile">Log file path</param>
    /// <remarks>
    ///     The folder of the log file is created when it does not exist.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the folder cannot be created or the file cannot be opened.
    /// </exception>
    private void OpenLogFile(string logFile)
    {
        try
        {
            // Create the folder of the log file when it does not exist
            PathHelpers.CreateParentDirectory(logFile);

            // Open with AutoFlush enabled so log entries are immediately written to disk
            // even if the application terminates unexpectedly before Dispose is called
            _logWriter = new StreamWriter(logFile, append: false) { AutoFlush = true };
        }
        // Generic catch is justified here to wrap any file system exception with context.
        // Expected exceptions include IOException, UnauthorizedAccessException, ArgumentException,
        // NotSupportedException, and other file system-related exceptions.
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to open log file '{logFile}': {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Helper class for parsing command-line arguments
    /// </summary>
    private sealed class ArgumentParser
    {
        /// <summary>
        ///     Every option name the parser accepts; keep in step with <see cref="ParseArgument"/>.
        /// </summary>
        /// <remarks>
        ///     An option that takes a value must not swallow another option of the tool as that value
        ///     (for example <c>--log --silent</c>), so the next token is checked against this exact list.
        ///     Other values that start with <c>-</c> are still accepted.
        /// </remarks>
        private static readonly HashSet<string> KnownOptions = new(StringComparer.Ordinal)
        {
            "-v", "--version",
            "-?", "-h", "--help",
            "--silent",
            "--validate",
            "--log",
            "--results", "--result",
            "--depth",
            "--config",
            "--format",
            "--context-lines",
            "--strict",
            "--allow-empty",
            "--list-rules",
            FileAccessCommandLine.ModeOption,
            FileAccessCommandLine.RootOption
        };

        /// <summary>
        ///     Gets a value indicating whether the version flag was specified.
        /// </summary>
        public bool Version { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the help flag was specified.
        /// </summary>
        public bool Help { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the silent flag was specified.
        /// </summary>
        public bool Silent { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the validate flag was specified.
        /// </summary>
        public bool Validate { get; private set; }

        /// <summary>
        ///     Gets the log file path.
        /// </summary>
        public string? LogFile { get; private set; }

        /// <summary>
        ///     Gets the validation results file path.
        /// </summary>
        public string? ResultsFile { get; private set; }

        /// <summary>
        ///     Gets the heading depth for markdown output.
        /// </summary>
        public int HeadingDepth { get; private set; } = 1;

        /// <summary>
        ///     Gets the positional glob patterns collected from non-flag arguments.
        /// </summary>
        public List<string> Globs { get; } = [];

        /// <summary>
        ///     Gets the lint configuration file path.
        /// </summary>
        public string? ConfigFile { get; private set; }

        /// <summary>
        ///     Gets the diagnostic output format.
        /// </summary>
        public OutputFormat Format { get; private set; } = OutputFormat.Text;

        /// <summary>
        ///     Gets the number of context lines for the detailed JSON format.
        /// </summary>
        public int ContextLines { get; private set; } = DefaultContextLines;

        /// <summary>
        ///     Gets a value indicating whether <c>--context-lines</c> was specified.
        /// </summary>
        private bool ContextLinesSpecified { get; set; }

        /// <summary>
        ///     Gets a value indicating whether the strict flag was specified.
        /// </summary>
        public bool Strict { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the <c>--allow-empty</c> flag was specified.
        /// </summary>
        public bool AllowEmpty { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the <c>--list-rules</c> flag was specified.
        /// </summary>
        public bool ListRules { get; private set; }

        /// <summary>
        ///     Gets the file-access options (<c>--file-access</c> and <c>--allow-root</c>) that were given.
        /// </summary>
        public FileAccessCommandLine FileAccess { get; } = new();

        /// <summary>
        ///     Parses command-line arguments
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        public void ParseArguments(string[] args)
        {
            // Validate input
            ArgumentNullException.ThrowIfNull(args);

            int i = 0;
            while (i < args.Length)
            {
                var arg = args[i++];
                i = ParseArgument(arg, args, i);
            }

            // Cross-option validation is done after parsing so the order of the options does not matter.
            if (ContextLinesSpecified && Format != OutputFormat.JsonDetailed)
            {
                // No parameter name: Program prints the message, which must not end in "(Parameter 'args')"
                throw new ArgumentException("--context-lines is only valid with --format json-detailed");
            }
        }

        /// <summary>
        ///     Parses a single argument
        /// </summary>
        /// <param name="arg">Argument to parse</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>Updated index</returns>
        private int ParseArgument(string arg, string[] args, int index)
        {
            switch (arg)
            {
                case "-v":
                case "--version":
                    Version = true;
                    return index;

                case "-?":
                case "-h":
                case "--help":
                    Help = true;
                    return index;

                case "--silent":
                    Silent = true;
                    return index;

                case "--validate":
                    Validate = true;
                    return index;

                case "--log":
                    LogFile = GetRequiredStringArgument(arg, args, index, "a filename argument");
                    return index + 1;

                case "--results":
                case "--result":
                    ResultsFile = GetRequiredStringArgument(arg, args, index, "a results filename argument");
                    return index + 1;

                case "--depth":
                    HeadingDepth = GetRequiredIntArgument(arg, args, index, "a heading depth argument", 1, 6);
                    return index + 1;

                case "--config":
                    ConfigFile = GetRequiredStringArgument(arg, args, index, "a lint configuration file argument");
                    return index + 1;

                case "--format":
                    Format = GetRequiredFormatArgument(arg, args, index);
                    return index + 1;

                case "--context-lines":
                    ContextLines = GetRequiredIntArgument(
                        arg, args, index, "a context line count argument", 0, MaxContextLines);
                    ContextLinesSpecified = true;
                    return index + 1;

                case "--strict":
                    Strict = true;
                    return index;

                case "--allow-empty":
                    AllowEmpty = true;
                    return index;

                case "--list-rules":
                    ListRules = true;
                    return index;

                default:
                    // The two file-access options belong to the shared FileScope command-line contract: the
                    // helper reads the option and its value, and refuses a missing, invalid, or legacy value
                    // with the shared message.
                    if (FileAccessCommandLine.IsOption(arg))
                    {
                        return FileAccess.Consume(args, index - 1);
                    }

                    // Unrecognized tokens beginning with '-' are unsupported flags and are rejected
                    // outright. Tokens that do not begin with '-' are treated as positional glob
                    // patterns for the linter (e.g. "docs/**/*.md") rather than an error, since the
                    // linter accepts zero or more glob arguments in place of the configured
                    // include/exclude patterns.
                    if (arg.StartsWith('-'))
                    {
                        // No parameter name: Program prints the message, which must not end in "(Parameter 'args')"
                        throw new ArgumentException($"Unsupported argument '{arg}'");
                    }

                    Globs.Add(arg);
                    return index;
            }
        }

        /// <summary>
        ///     Gets a required output-format argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>Parsed <see cref="OutputFormat"/> value</returns>
        private static OutputFormat GetRequiredFormatArgument(string arg, string[] args, int index)
        {
            var value = GetRequiredStringArgument(arg, args, index, "a format argument (text, json or json-detailed)");
            return value.ToLowerInvariant() switch
            {
                "text" => OutputFormat.Text,
                "json" => OutputFormat.Json,
                "json-detailed" => OutputFormat.JsonDetailed,
                _ => throw new ArgumentException($"{arg} requires 'text', 'json' or 'json-detailed', got '{value}'")
            };
        }

        /// <summary>
        ///     Gets a required string argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <returns>Argument value</returns>
        /// <exception cref="ArgumentException">
        ///     Thrown when the value is missing or is one of the tool's own option names.
        /// </exception>
        private static string GetRequiredStringArgument(string arg, string[] args, int index, string description)
        {
            // A missing value, or another option of the tool in its place, is a missing value
            if (index >= args.Length || KnownOptions.Contains(args[index]))
            {
                throw new ArgumentException($"{arg} requires {description}");
            }

            return args[index];
        }

        /// <summary>
        ///     Gets a required integer argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <param name="min">Minimum valid value (inclusive)</param>
        /// <param name="max">Maximum valid value (inclusive)</param>
        /// <returns>Argument value as an integer in [min, max]</returns>
        private static int GetRequiredIntArgument(string arg, string[] args, int index, string description, int min = 1, int max = int.MaxValue)
        {
            var value = GetRequiredStringArgument(arg, args, index, description);
            if (!int.TryParse(value, out var result) || result < min || result > max)
            {
                throw new ArgumentException($"{arg} requires an integer between {min} and {max} for {description}");
            }

            return result;
        }
    }

    /// <summary>
    ///     Writes a line of output to the console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The message to write.</param>
    /// <remarks>
    ///     Output is written to stdout. When <see cref="Silent"/> is <c>true</c>, stdout output is
    ///     suppressed, but the message is still written to the log file when one is open.
    /// </remarks>
    public void WriteLine(string message)
    {
        // Write to console unless silent mode is enabled
        if (!Silent)
        {
            Console.WriteLine(message);
        }

        // Write to log file if logging is enabled
        _logWriter?.WriteLine(message);
    }

    /// <summary>
    ///     Writes an error message to the error console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The error message to write.</param>
    /// <remarks>
    ///     <c>_hasErrors</c> is set to <c>true</c> unconditionally, so <see cref="ExitCode"/> will
    ///     return 1 regardless of whether <see cref="Silent"/> suppresses the console output.
    ///     Stderr output is suppressed when <see cref="Silent"/> is <c>true</c>, but the message
    ///     is still written to the log file when one is open.
    /// </remarks>
    public void WriteError(string message)
    {
        // Mark that we have encountered errors
        _hasErrors = true;

        WriteErrorLine(message);
    }

    /// <summary>
    ///     Writes an error message to the error console and log file (if logging is enabled),
    ///     without affecting the general <c>_hasErrors</c> flag.
    /// </summary>
    /// <param name="message">The error message to write.</param>
    /// <remarks>
    ///     <c>_noFilesMatched</c> is set to <c>true</c> so that <see cref="ExitCode"/> will return
    ///     <see cref="NoFilesMatchedExitCode"/> (2) rather than the ambiguous "clean pass" code 0,
    ///     regardless of whether <see cref="Silent"/> suppresses the console output. Use this instead
    ///     of <see cref="WriteError"/> so callers/CI systems that only check the exit code can tell a
    ///     "checked zero files" run apart from a genuine lint failure.
    /// </remarks>
    public void WriteNoFilesMatchedError(string message)
    {
        // Mark that the file selection matched zero files
        _noFilesMatched = true;

        WriteErrorLine(message);
    }

    /// <summary>
    ///     Shared console/log-writing body for error-style output, extracted so
    ///     <see cref="WriteError"/> and <see cref="WriteNoFilesMatchedError"/> do not duplicate the
    ///     red-stderr/log-file writing logic while each sets its own distinct failure flag.
    /// </summary>
    /// <param name="message">The error message to write.</param>
    private void WriteErrorLine(string message)
    {
        // Write to error console unless silent mode is enabled
        if (!Silent)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine(message);
            Console.ForegroundColor = previousColor;
        }

        // Write to log file if logging is enabled
        _logWriter?.WriteLine(message);
    }

    /// <summary>
    ///     Marks that a failure has occurred without emitting any console or log output.
    /// </summary>
    /// <remarks>
    ///     Callers that already reported the failure through a different, self-contained output
    ///     channel (for example, a single buffered JSON document written via <see cref="WriteLine"/>)
    ///     use this method to drive <see cref="ExitCode"/> to 1 without corrupting that document
    ///     with an interleaved error line. Prefer <see cref="WriteError"/> whenever a
    ///     human-readable error line is also desired.
    /// </remarks>
    public void MarkFailure()
    {
        _hasErrors = true;
    }

    /// <summary>
    ///     Marks that the file selection matched zero files, without emitting any console or log
    ///     output.
    /// </summary>
    /// <remarks>
    ///     Callers in JSON output mode use this instead of <see cref="WriteNoFilesMatchedError"/>
    ///     so that the single buffered JSON document written via <see cref="WriteLine"/> is not
    ///     interleaved with a stderr line, exactly as <see cref="MarkFailure"/> does today for lint
    ///     failures.
    /// </remarks>
    public void MarkNoFilesMatched()
    {
        _noFilesMatched = true;
    }

    /// <summary>
    ///     Disposes resources used by the Context.
    /// </summary>
    public void Dispose()
    {
        // Close and dispose the log file writer if it exists
        _logWriter?.Dispose();
        _logWriter = null;
    }
}
