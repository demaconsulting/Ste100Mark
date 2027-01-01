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

using System.Reflection;
using DemaConsulting.FileScope;
using DemaConsulting.Ste100Mark.Cli;
using DemaConsulting.Ste100Mark.Core.Linting;
using DemaConsulting.Ste100Mark.SelfTest;

namespace DemaConsulting.Ste100Mark;

/// <summary>
///     Main program entry point for the Ste100Mark.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Gets the application version string.
    /// </summary>
    /// <remarks>
    ///     The version is read from the <see cref="AssemblyInformationalVersionAttribute"/> via
    ///     reflection on every access. There is no caching; callers that need the value more than
    ///     once should store the result locally.
    /// </remarks>
    public static string Version
    {
        get
        {
            // Get the assembly containing this program
            var assembly = typeof(Program).Assembly;

            // Try to get version from assembly attributes, fallback to AssemblyVersion, or default to 0.0.0
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                   ?? assembly.GetName().Version?.ToString()
                   ?? "0.0.0";
        }
    }

    /// <summary>
    ///     Main entry point for the Ste100Mark.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code: 0 for success, non-zero for failure.</returns>
    /// <exception cref="Exception">Thrown when an unexpected error occurs; re-thrown after writing to stderr.</exception>
    /// <remarks>
    ///     <para>
    ///         The <c>help</c> command is answered first, by <see cref="HelpCommand"/>, before the
    ///         command-line options are parsed: <c>help</c> is a command and not an option, so
    ///         <see cref="Context.Create"/> would treat it as a glob. Its exit code is returned as is.
    ///     </para>
    ///     <para>
    ///         Expected failures (see <see cref="IsExpectedError"/>) have their messages written to
    ///         stderr as <c>Error: {message}</c>, and exit code 1 is returned without a stack trace. Any
    ///         other exception is written to stderr and then re-thrown so that the runtime can record it
    ///         in event logs.
    ///     </para>
    /// </remarks>
    public static int Main(string[] args)
    {
        try
        {
            // Answer the help command before the options are parsed
            if (HelpCommand.Default.TryRun(args, out var helpExitCode))
            {
                return helpExitCode;
            }

            // Create context from command-line arguments
            using var context = Context.Create(args);

            // Run the program logic
            Run(context);

            // Return the exit code from the context
            return context.ExitCode;
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Print expected failures (bad arguments, file or data problems) and return error code
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            // Print unexpected exceptions and re-throw to generate event logs
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    ///     Determines whether an exception is an expected failure that is reported as a plain error.
    /// </summary>
    /// <param name="ex">The exception that reached <see cref="Main"/>. Must not be null.</param>
    /// <returns>
    ///     <see langword="true"/> for argument and operation errors, lint configuration errors
    ///     (<see cref="LintConfigurationException"/>), file-system errors
    ///     (<see cref="IOException"/> and its subclasses, <see cref="UnauthorizedAccessException"/>),
    ///     bad-data errors (<see cref="FormatException"/>, <see cref="InvalidDataException"/>), and YAML
    ///     parse errors (<see cref="SharpYaml.YamlException"/>); otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     These failures come from what the user supplied (arguments, files, data), so a one-line
    ///     <c>Error:</c> message and exit code 1 serve the user better than a stack trace and a runtime
    ///     crash code. The tool parses YAML configuration and dictionary files with SharpYaml, so its
    ///     <see cref="SharpYaml.YamlException"/> is listed; the tool makes no network calls, so no
    ///     HTTP exception is listed. Stateless and thread-safe.
    /// </remarks>
    internal static bool IsExpectedError(Exception ex) =>
        ex is ArgumentException
            or InvalidOperationException
            or LintConfigurationException
            or IOException
            or UnauthorizedAccessException
            or FormatException
            or InvalidDataException
            or SharpYaml.YamlException;

    /// <summary>
    ///     Runs the program logic based on the provided context.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    /// <remarks>
    ///     Dispatch is priority-ordered: version check first, then the rule catalog query, then help,
    ///     then self-validation, then main tool logic. Only the highest-priority matching action is
    ///     executed per invocation.
    /// </remarks>
    public static void Run(Context context)
    {
        // Priority 1: Version query
        if (context.Version)
        {
            context.WriteLine(Version);
            return;
        }

        // Priority 1b: Rule catalog query. Dispatched before the banner (like --version) so stdout
        // remains a single parseable JSON document and does not require any Markdown file selection.
        if (context.ListRules)
        {
            context.WriteLine(RuleCatalog.ToJson());
            return;
        }

        // Suppress the banner only when main lint execution is emitting JSON so stdout remains a
        // single parseable document; help and validation still print the banner even with --format json.
        var suppressBanner = context.Format.IsJson() && !context.Help && !context.Validate;
        if (!suppressBanner)
        {
            PrintBanner(context);
        }

        // Priority 2: Help
        if (context.Help)
        {
            PrintHelp(context);
            return;
        }

        // Priority 3: Self-Validation
        if (context.Validate)
        {
            Validation.Run(context);
            return;
        }

        // Priority 4: Main tool functionality
        RunToolLogic(context);
    }

    /// <summary>
    ///     Prints the application banner.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintBanner(Context context)
    {
        context.WriteLine($"Ste100Mark version {Version}");
        context.WriteLine("Copyright (c) DEMA Consulting");
        context.WriteLine("");
    }

    /// <summary>
    ///     Prints usage information, ending with a pointer to the built-in help topics.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintHelp(Context context)
    {
        // The two file-access lines come from the shared FileScope helper, so every tool says the same words; the
        // table pads every usage to one column, wide enough for the longest of them.
        (string Usage, string Description)[] options =
        [
            ("-v, --version", "Display version information"),
            ("-?, -h, --help", "Display this help message"),
            ("--silent", "Suppress console output"),
            ("--validate", "Run self-validation"),
            ("--results <file>", "Write validation results to file (.trx or .xml)"),
            ("--depth <#>", "Set heading depth for markdown output (default: 1)"),
            ("--log <file>", "Write output to log file"),
            ("--config <file>", "Path to lint configuration file (default: .ste100mark.yaml)"),
            .. FileAccessCommandLine.HelpLines,
            ("--format <text|json|json-detailed>", "Diagnostic output format (default: text); json-detailed adds evidence"),
            ("--context-lines <#>", "Context lines per finding for json-detailed, 0 to 10 (default: 2)"),
            ("--strict", "Promote warn-severity findings to errors for exit code"),
            ("--allow-empty", $"Treat zero matched files as success (default: exit code {Context.NoFilesMatchedExitCode})"),
            ("--list-rules", "Display the rule catalog as JSON and exit")
        ];
        var optionLines = string.Join('\n', options.Select(FormatOption));

        context.WriteLine(
            $"""
            Usage: {HelpCommand.ToolName} [globs...] [options]
                   {HelpCommand.ToolName} help [topic]

            Options:
            {optionLines}

            [globs...] are optional Markdown glob patterns to lint (e.g. "docs/**/*.md"); a
            literal file path is simply a pattern with no wildcard characters, so plain paths
            work the same way, and either form may be relative to the current directory or
            absolute.
            When omitted, the include/exclude patterns from the resolved configuration are used.
            The files that the configuration names (dictionary, glossary, deprecated terms, include
            and exclude) are confined by --file-access within or block; the globs, --config, --log,
            and --results are paths that you name, so they stay trusted.
            Exit codes: 0 = success, 1 = lint or argument errors, {Context.NoFilesMatchedExitCode} = the file
            selection matched zero files (use --allow-empty to accept an intentionally empty
            selection).

            {HelpCommand.Default.Footer}
            """);
    }

    /// <summary>
    ///     Formats one line of the option table: the usage padded to a fixed column, then the description.
    /// </summary>
    /// <param name="option">The usage and the description of the option.</param>
    /// <returns>
    ///     The line, indented by two spaces; a usage that is longer than the column takes a line of its own, and the
    ///     description goes on the next line.
    /// </returns>
    private static string FormatOption((string Usage, string Description) option)
    {
        const int usageWidth = 30;
        return option.Usage.Length <= usageWidth
            ? $"  {option.Usage.PadRight(usageWidth)} {option.Description}"
            : $"  {option.Usage}\n  {string.Empty.PadRight(usageWidth)} {option.Description}";
    }

    /// <summary>
    ///     Runs the main tool logic: lints Markdown files for ASD-STE100 Issue 9 compliance through the
    ///     public <see cref="Linter"/> API of the Core library, writes the report with
    ///     <see cref="DiagnosticReporter"/>, and maps the <see cref="LintResult"/> outcome to the exit code.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    /// <remarks>
    ///     <para>
    ///         Command-line paths are trusted: the configuration file (<c>--config</c>, or the default
    ///         <c>.ste100mark.yaml</c> of the working directory) is read through a trusted scope, and so are the
    ///         positional globs and the files that they select. The files that the configuration names
    ///         (dictionary, glossary, deprecated-terms files, and the <c>include</c>/<c>exclude</c> patterns) are
    ///         read through the content scope that <see cref="Context.FileAccess"/> creates: with
    ///         <c>--file-access within</c> or <c>block</c>, or <c>--allow-root</c>, a path outside the roots is
    ///         refused and named. By default (<c>follow</c>) the content scope is trusted, so the behavior is the
    ///         one of earlier versions.
    ///     </para>
    ///     <para>
    ///         Configuration and dictionary loading failures (missing/invalid <c>--config</c> file,
    ///         missing/invalid dictionary file, a path outside the roots, malformed file pattern) raise a
    ///         <see cref="LintConfigurationException"/>; they are written as a plain error message and cause
    ///         a non-zero exit code, and do not propagate, so that the top-level exception handling is
    ///         reserved for genuinely unexpected failures. A mistake of the file-access options that is found
    ///         when the scope is created (a root that does not exist, <c>--allow-root</c> with
    ///         <c>--file-access follow</c>, a root on a network share) raises a <c>PathException</c>, an
    ///         argument error that <see cref="Main"/> prints as <c>Error: {message}</c>. In the JSON formats no
    ///         extra line is written on a failed run, so the JSON document stays the only content of the output.
    ///     </para>
    /// </remarks>
    private static void RunToolLogic(Context context)
    {
        try
        {
            // The scope of the command line: the paths that the user named, which are trusted.
            using var host = Scope.Trusted();

            // Created before any input is read, so that every option mistake is reported first. The config file
            // named with --config is the only source file; the default file is in the working directory, which is
            // a default root.
            string[] sourceFiles = context.ConfigFile is { } named ? [named] : [];
            using var content = context.FileAccess.CreateContentScope(host.BaseDirectory, sourceFiles);

            // The configuration file itself is a command-line path: the named file, else the default file of the
            // current folder, read through the trusted scope even when the roots exclude it.
            var (config, configDirectory) = LoadConfiguration(context, host);

            // The files that the configuration names are read through the content scope.
            var options = new LinterOptions
            {
                ConfigDirectory = configDirectory,
                Strict = context.Strict,
                AllowEmptySelection = context.AllowEmpty,
                DetailedFindings = context.Format == OutputFormat.JsonDetailed,
                ContextLines = context.ContextLines,
                Scope = content
            };
            var linter = new Linter(config, options);

            // Positional globs replace the include/exclude patterns of the configuration, and are paths that the user
            // named, so they are read through the trusted scope.
            var result = context.Globs.Count > 0
                ? linter.LintFiles(host, context.Globs)
                : linter.LintConfiguredFiles();

            // One call produces the whole report, so the output cannot drift from the library.
            context.WriteLine(DiagnosticReporter.Format(
                result,
                new ReportOptions
                {
                    Format = context.Format,
                    EmptySelectionAdvice = "Use --allow-empty to accept an intentionally empty file selection."
                }));

            ReportOutcome(context, result);
        }
        catch (LintConfigurationException ex)
        {
            // Configuration or dictionary loading failures are expected, user-correctable problems;
            // report them the same way as any other lint failure instead of letting them propagate to
            // the top-level unexpected-exception handling.
            context.WriteError(ex.Message);
        }
    }

    /// <summary>
    ///     Loads the lint configuration that the command line names, or else the default file of the working
    ///     directory, through the trusted scope of the command line.
    /// </summary>
    /// <param name="context">The context that holds the <c>--config</c> path.</param>
    /// <param name="host">The trusted scope whose base folder is the working directory.</param>
    /// <returns>The configuration, and the folder against which its relative paths resolve.</returns>
    /// <exception cref="LintConfigurationException">The file does not exist or is not valid.</exception>
    private static (LintConfig Config, string Directory) LoadConfiguration(Context context, Scope host)
    {
        if (context.ConfigFile is { } configFile)
        {
            var named = LintConfig.FromFile(host, configFile);
            return (named, Path.GetDirectoryName(host.Resolve(configFile)) ?? host.BaseDirectory);
        }

        // Only the working directory is searched, never its parents; a missing file means the defaults.
        var defaultPath = Path.Combine(host.BaseDirectory, LintConfig.DefaultFileName);
        var config = host.FileExists(defaultPath) ? LintConfig.FromFile(host, defaultPath) : new LintConfig();
        return (config, host.BaseDirectory);
    }

    /// <summary>
    ///     Records the pass or fail decision of a lint run on the context, and in text mode writes the
    ///     closing error line.
    /// </summary>
    /// <param name="context">The context to record the outcome on.</param>
    /// <param name="result">The lint result.</param>
    private static void ReportOutcome(Context context, LintResult result)
    {
        switch (result.Outcome)
        {
            case LintOutcome.NoFilesMatched:
                if (context.Format.IsJson())
                {
                    // Avoid emitting any additional text so the JSON document remains the only
                    // content on the combined output stream.
                    context.MarkNoFilesMatched();
                }
                else
                {
                    context.WriteNoFilesMatchedError(
                        "Ste100Mark found no files to check; the file selection matched zero files.");
                }

                break;

            case LintOutcome.Failed:
                if (context.Format.IsJson())
                {
                    context.MarkFailure();
                }
                else
                {
                    var reason = context.Strict && result.ErrorCount == 0
                        ? $"{result.WarningCount} warning(s) promoted to errors by --strict"
                        : $"{result.ErrorCount} error(s)";
                    context.WriteError($"Ste100Mark found linting issues ({reason}).");
                }

                break;
        }
    }
}
