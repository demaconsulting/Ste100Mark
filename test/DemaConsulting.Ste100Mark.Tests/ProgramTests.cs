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

using System.Text.Json;
using DemaConsulting.Ste100Mark.Cli;
using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Tests;

/// <summary>
///     Unit tests for the Program class.
/// </summary>
[Collection("Sequential")]
public class ProgramTests
{
    /// <summary>
    ///     Test that Run with version flag displays version only.
    /// </summary>
    [Fact]
    public void Program_Run_WithVersionFlag_DisplaysVersionOnly()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--version"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains(Program.Version, output);
            Assert.DoesNotContain("Copyright", output);
            Assert.DoesNotContain("Ste100Mark version", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with list-rules flag displays the rule catalog only.
    /// </summary>
    [Fact]
    public void Program_Run_WithListRulesFlag_DisplaysRuleCatalogOnly()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--list-rules"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            using var document = JsonDocument.Parse(output);
            Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
            var codes = document.RootElement.EnumerateArray()
                .Select(e => e.GetProperty("code").GetString())
                .ToList();
            Assert.Contains("STE100-4.1", codes);
            Assert.Contains("STE100-DICT", codes);
            Assert.DoesNotContain("Copyright", output);
            Assert.DoesNotContain("Ste100Mark version", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with help flag displays usage information.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_DisplaysUsageInformation()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--help"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior, including new linting-related options
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Contains("--version", output);
            Assert.Contains("--help", output);
            Assert.Contains("--config", output);
            Assert.Contains("--format", output);
            Assert.Contains("--strict", output);
            Assert.Contains("--allow-empty", output);
            Assert.Contains("--list-rules", output);
            Assert.Contains("globs", output);
            Assert.Contains($"{HelpCommand.ToolName} help [topic]", output);
            Assert.EndsWith(HelpCommand.Default.Footer, output.TrimEnd());
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main answers the help verb from the help cards before the options are parsed.
    /// </summary>
    [Fact]
    public void Program_Main_WithHelpVerb_PrintsHelpIndex()
    {
        // Arrange: capture console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: invoke Main with the help verb, which is not an option
            var result = Program.Main(["help"]);

            // Assert: the topic index is printed without the banner, and the exit code is success
            var output = outWriter.ToString();
            Assert.Equal(0, result);
            HelpIndexAssert.ContainsTopicIndex(output);
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with validate flag runs validation.
    /// </summary>
    [Fact]
    public void Program_Run_WithValidateFlag_RunsValidation()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--validate"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Total Tests:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with no arguments displays default behavior.
    /// </summary>
    /// <remarks>
    ///     Runs in an isolated working directory containing one deterministic,
    ///     ASD-STE100-compliant Markdown file, so the default <c>**/*.md</c> include pattern
    ///     matches exactly that file and the run genuinely exercises "no arguments" end-to-end
    ///     (default file selection, a clean lint pass, exit code 0) rather than opting out of the
    ///     default file-selection behavior via <c>--allow-empty</c>.
    /// </remarks>
    [Fact]
    public void Program_Run_NoArguments_DisplaysDefaultBehavior()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        var originalDirectory = Directory.GetCurrentDirectory();
        var workingDirectory = Directory.CreateTempSubdirectory("ste100mark-program-").FullName;
        try
        {
            File.WriteAllText(
                Path.Combine(workingDirectory, "doc.md"),
                "# Title\n\nOpen the panel.\n");
            Directory.SetCurrentDirectory(workingDirectory);

            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Ste100Mark version", output);
            Assert.Contains("Copyright", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
            Directory.SetCurrentDirectory(originalDirectory);
            Directory.Delete(workingDirectory, true);
        }
    }

    /// <summary>
    ///     Test that version property returns non-empty version string.
    /// </summary>
    [Fact]
    public void Program_Version_ReturnsNonEmptyString()
    {
        // Act: execute the operation being tested
        var version = Program.Version;

        // Assert: verify expected behavior
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Test that Main with invalid arguments returns non-zero exit code.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode()
    {
        // Arrange: redirect stderr to suppress error output during test
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: invalid arguments produce a non-zero exit code
            Assert.Equal(1, result);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Run with short version flag -v displays version.
    /// </summary>
    [Fact]
    public void Program_Run_WithShortVersionFlag_DisplaysVersion()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-v"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains(Program.Version, output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with short help flag -h displays usage.
    /// </summary>
    [Fact]
    public void Program_Run_WithShortHelpFlag_DisplaysUsage()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-h"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with short help flag -? displays usage.
    /// </summary>
    [Fact]
    public void Program_Run_WithQuestionMarkFlag_DisplaysUsage()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-?"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main prints an argument error as exactly 'Error: ' and the intended message.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName()
    {
        // Arrange: capture stderr
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: exit code 1 and the message carries no "(Parameter 'args')" suffix
            Assert.Equal(1, result);
            Assert.Equal("Error: Unsupported argument '--invalid-argument'", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main reports a file failure (a log file that cannot be opened) as one 'Error:' line with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne()
    {
        // Arrange: a file that stands where the folder of the log file must be; capture stderr
        var blockingFile = Path.Combine(Path.GetTempPath(), $"program_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with a log file that cannot be created
            var result = Program.Main(["--log", Path.Combine(blockingFile, "tool.log")]);

            // Assert: Main's expected-error catch printed one 'Error:' line and returned 1
            var error = errWriter.ToString().Trim();
            Assert.Equal(1, result);
            Assert.StartsWith("Error: Failed to open log file", error);
            Assert.Single(error.Split('\n'));
        }
        finally
        {
            Console.SetError(originalError);
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that Main reports a configuration that is missing or invalid as one error message on the error
    ///     stream and returns exit code 1, without a stack trace and without the report of a lint run.
    /// </summary>
    /// <param name="configContent">The content of the configuration file, or <see langword="null"/> for a missing file.</param>
    /// <param name="expectedText">The text that the error message must contain.</param>
    [Theory]
    [InlineData(null, "config-under-test.yaml")]
    [InlineData("default-mode: nonsense\n", "nonsense")]
    public void Program_Main_WithInvalidConfiguration_ReportsErrorAndReturnsOne(string? configContent, string expectedText)
    {
        // Arrange: a project folder with a clean file, a configuration path, and captured console streams
        using var project = new ProjectFolder();
        project.Write("clean.md", "# Title\n\nOpen the panel.\n");
        var configPath = System.IO.Path.Combine(project.Path, "config-under-test.yaml");
        if (configContent is not null)
        {
            File.WriteAllText(configPath, configContent);
        }

        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act: invoke Main with the configuration that cannot be used
            var result = Program.Main(["clean.md", "--config", configPath]);

            // Assert: exit code 1, a message that names the cause, no stack trace, and no lint report
            Assert.Equal(1, result);
            var error = errWriter.ToString();
            Assert.Contains(expectedText, error, StringComparison.Ordinal);
            Assert.DoesNotContain("   at ", error, StringComparison.Ordinal);
            Assert.DoesNotContain("Checked 1 file(s)", outWriter.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that the classification used by Main's expected-error catch includes every argument, file,
    ///     data, and YAML parse failure type.
    /// </summary>
    /// <remarks>
    ///     Only the classification is verified here. Main's catch, stderr format, and exit code are verified
    ///     end to end by the Program_Main_* tests, with an argument failure and a file failure.
    /// </remarks>
    [Fact]
    public void Program_IsExpectedError_ExpectedFailure_ReturnsTrue()
    {
        // Arrange: one failure of every expected kind, including IOException subclasses
        Exception[] failures =
        [
            new ArgumentException("message"),
            new InvalidOperationException("message"),
            new DemaConsulting.Ste100Mark.Core.Linting.LintConfigurationException("message"),
            new IOException("message"),
            new FileNotFoundException("message"),
            new DirectoryNotFoundException("message"),
            new UnauthorizedAccessException("message"),
            new FormatException("message"),
            new InvalidDataException("message"),
            new YamlDotNet.Core.YamlException("message")
        ];

        // Act & Assert: each is classed as an expected error
        Assert.All(failures, failure => Assert.True(Program.IsExpectedError(failure), failure.GetType().Name));
    }

    /// <summary>
    ///     Test that a programming fault is not classed as an expected error.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_UnexpectedFailure_ReturnsFalse()
    {
        // Arrange: a failure that indicates a defect, not bad input
        var exception = new NullReferenceException("message");

        // Act: classify the failure
        var expected = Program.IsExpectedError(exception);

        // Assert: it is not classed as expected, so it stays on the unexpected-error path
        Assert.False(expected);
    }

    /// <summary>
    ///     Test that the tool prints exactly the report that the Core library formats for the same
    ///     run, in every format, so the two cannot drift apart.
    /// </summary>
    [Theory]
    [InlineData("text", OutputFormat.Text)]
    [InlineData("json", OutputFormat.Json)]
    [InlineData("json-detailed", OutputFormat.JsonDetailed)]
    public void Program_Run_ReportFormats_EqualCoreDiagnosticReporterOutput(string format, OutputFormat expectedFormat)
    {
        // Arrange: a project folder with findings, made the current directory
        using var project = new ProjectFolder();
        project.Write("bad.md", "# Title\n\nPlease utilize the tool; then stop.\n");
        var linter = Linter.FromDirectory(
            project.Path,
            new LinterOptions { DetailedFindings = expectedFormat == OutputFormat.JsonDetailed });
        var expected = DiagnosticReporter.Format(
            linter.LintFiles(["bad.md"], project.Path, TestContext.Current.CancellationToken),
            new ReportOptions
            {
                Format = expectedFormat,
                EmptySelectionAdvice = "Use --allow-empty to accept an intentionally empty file selection."
            });

        // Act: run the tool on the same file
        var output = RunTool("bad.md", "--format", format);

        // Assert: the complete normalized stdout text equals the library report, in every format
        Assert.Equal(Normalize(expected), Normalize(output));
    }

    /// <summary>
    ///     Normalizes report text for comparison: line endings become <c>\n</c> and the ends are trimmed.
    ///     The banner that the tool writes before a text report (version, copyright, blank line) is removed.
    /// </summary>
    /// <param name="text">The report text.</param>
    /// <returns>The normalized text.</returns>
    private static string Normalize(string text)
    {
        var normalized = text.ReplaceLineEndings("\n").Trim();
        if (normalized.StartsWith("Ste100Mark version ", StringComparison.Ordinal))
        {
            var blank = normalized.IndexOf("\n\n", StringComparison.Ordinal);
            Assert.True(blank > 0, "The banner of the tool is not followed by a blank line.");
            Assert.Contains("Copyright", normalized[..blank], StringComparison.Ordinal);
            normalized = normalized[(blank + 2)..];
        }

        return normalized;
    }

    /// <summary>
    ///     Test that the exit code of the tool equals the outcome that the library reports for the
    ///     same run, for success, failure, and an empty selection.
    /// </summary>
    [Theory]
    [InlineData("clean.md", LintOutcome.Success)]
    [InlineData("bad.md", LintOutcome.Failed)]
    [InlineData("none-*.md", LintOutcome.NoFilesMatched)]
    public void Program_Run_ExitCode_EqualsLibraryOutcome(string glob, LintOutcome expected)
    {
        // Arrange: a project folder with a clean and a failing file, made the current directory
        using var project = new ProjectFolder();
        project.Write("clean.md", "# Title\n\nOpen the panel.\n");
        project.Write("bad.md", "# Title\n\nOpen the panel; then close it.\n");
        var outcome = Linter.FromDirectory(project.Path)
            .LintFiles([glob], project.Path, TestContext.Current.CancellationToken)
            .Outcome;

        // Act: run the tool without console output
        using var context = Context.Create([glob, "--silent"]);
        Program.Run(context);

        // Assert: the library and the tool agree
        Assert.Equal(expected, outcome);
        Assert.Equal((int)outcome, context.ExitCode);
    }

    /// <summary>
    ///     Runs the tool with the given arguments and returns the standard output.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>The text the tool wrote to the standard output.</returns>
    private static string RunTool(params string[] args)
    {
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(args);
            Program.Run(context);
            return outWriter.ToString();
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     A temporary project folder that is the current directory while it exists.
    /// </summary>
    private sealed class ProjectFolder : IDisposable
    {
        private readonly string _originalDirectory = Directory.GetCurrentDirectory();
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("ste100mark-parity-test-");

        /// <summary>
        ///     Creates the folder and makes it the current directory.
        /// </summary>
        public ProjectFolder()
        {
            Directory.SetCurrentDirectory(_directory.FullName);
        }

        /// <summary>
        ///     Gets the full path of the folder.
        /// </summary>
        public string Path => _directory.FullName;

        /// <summary>
        ///     Writes a file into the folder.
        /// </summary>
        /// <param name="name">File name.</param>
        /// <param name="content">File content.</param>
        public void Write(string name, string content) => File.WriteAllText(System.IO.Path.Combine(_directory.FullName, name), content);

        /// <summary>
        ///     Restores the current directory and deletes the folder.
        /// </summary>
        public void Dispose()
        {
            Directory.SetCurrentDirectory(_originalDirectory);
            _directory.Delete(true);
        }
    }
}
