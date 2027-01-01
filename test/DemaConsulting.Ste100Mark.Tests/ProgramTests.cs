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
using DemaConsulting.FileScope;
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
            new SharpYaml.YamlException("message")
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
    ///     Test that Main prints a legacy value of --file-access as exactly one 'Error:' line that names the replacement,
    ///     and returns exit code 1, before any input is read.
    /// </summary>
    [Fact]
    public void Program_Main_LegacyFileAccessValue_PrintsErrorAndReturnsOne()
    {
        // Act: invoke Main with the legacy value 'roots'
        var (exitCode, output, error) = RunMain("--file-access", "roots");

        // Assert: the exact catalog message after 'Error: ', on the error stream only
        Assert.Equal(1, exitCode);
        Assert.Equal(
            "Error: Option value 'roots' is not valid; --file-access takes follow, within, or block: write within instead of roots.",
            error.Trim());
        Assert.DoesNotContain("Ste100Mark version", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the help text lists the two shared help lines of the file-access options, word for word.
    /// </summary>
    [Fact]
    public void Program_Run_Help_ListsFileAccessHelpLines()
    {
        // Act
        var output = RunTool("--help");

        // Assert: each shared line is there, with its usage and its description on one line
        foreach (var (usage, description) in FileAccessCommandLine.HelpLines)
        {
            Assert.Contains(output.ReplaceLineEndings("\n").Split('\n'), line =>
                line.TrimStart().StartsWith(usage, StringComparison.Ordinal) &&
                line.EndsWith(description, StringComparison.Ordinal));
        }

        Assert.Contains("--file-access", output, StringComparison.Ordinal);
        Assert.Contains("--allow-root", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a root that does not exist is reported with the shared message, exit code 1, and no lint run.
    /// </summary>
    [Fact]
    public void Program_Main_AllowRootMissing_ReportsErrorAndReturnsOne()
    {
        // Arrange
        using var fixture = new ConfinedFixture();
        fixture.Write("work/clean.md", CleanDocument);

        // Act
        var (exitCode, output, error) = RunMain("clean.md", "--allow-root", "missing-root");

        // Assert: one 'Error:' line from the shared helper, and nothing was linted
        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: Path ", error, StringComparison.Ordinal);
        Assert.Contains("missing-root", error, StringComparison.Ordinal);
        Assert.DoesNotContain("Checked", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that --allow-root with --file-access follow is reported with the shared message, exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_AllowRootWithFollow_ReportsConflictAndReturnsOne()
    {
        // Arrange
        using var fixture = new ConfinedFixture();
        fixture.Write("work/clean.md", CleanDocument);

        // Act
        var (exitCode, _, error) = RunMain("clean.md", "--allow-root", ".", "--file-access", "follow");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Equal(
            "Error: Option value '--allow-root' is not valid; it cannot be used with --file-access follow.",
            error.Trim());
    }

    /// <summary>
    ///     Test that a contained mode refuses a dictionary, glossary, deprecated-terms file, or include pattern that
    ///     the configuration names outside the roots, naming the path, and that the default mode still reads them.
    /// </summary>
    /// <param name="kind">What the configuration names: dictionary, glossary, deprecated, or include.</param>
    /// <param name="mode">The file-access mode.</param>
    [Theory]
    [InlineData("dictionary", "within")]
    [InlineData("dictionary", "block")]
    [InlineData("glossary", "within")]
    [InlineData("deprecated", "within")]
    [InlineData("include", "within")]
    [InlineData("include", "block")]
    public void Program_Main_ContainedModeConfigNamesFileOutside_ReportsRefusalNamingPath(string kind, string mode)
    {
        // Arrange: a working folder whose configuration names a file in the sibling folder
        using var fixture = new ConfinedFixture();
        fixture.WriteConfig(kind, "../outside/x.yaml", "../outside/*.md");
        string[] positional = kind == "include" ? [] : ["clean.md"];

        // Act: run confined, and run with the default mode
        var (confinedExit, confinedOut, confinedError) = RunMain([.. positional, "--file-access", mode]);
        var (followExit, _, followError) = RunMain(positional);

        // Assert: confined, a refusal that names the path and exit code 1 (not the no-files code); default, success
        Assert.Equal(1, confinedExit);
        var text = confinedOut + confinedError;
        Assert.Contains("outside", text, StringComparison.Ordinal);
        Assert.Equal(string.Empty, followError.Trim());
        Assert.Equal(0, followExit);
    }

    /// <summary>
    ///     Test that --allow-root names the folder that the configuration may use, so a dictionary inside it is read,
    ///     and that the roots replace the default roots.
    /// </summary>
    [Fact]
    public void Program_Main_WithinAllowRootCoversDictionary_Succeeds()
    {
        // Arrange: a dictionary in the sibling folder, named by the configuration
        using var fixture = new ConfinedFixture();
        fixture.WriteConfig("dictionary", "../outside/x.yaml", "");

        // Act: allow the working folder and the sibling folder, and then only the working folder
        var (allowedExit, _, allowedError) = RunMain("clean.md", "--allow-root", ".", "--allow-root", "../outside");
        var (narrowExit, narrowOut, narrowError) = RunMain("clean.md", "--allow-root", ".");

        // Assert: read with both roots, refused with one
        Assert.Equal(string.Empty, allowedError.Trim());
        Assert.Equal(0, allowedExit);
        Assert.Equal(1, narrowExit);
        Assert.Contains("outside", narrowOut + narrowError, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the documents named on the command line stay trusted: a glob outside the roots is linted in a
    ///     contained mode.
    /// </summary>
    [Fact]
    public void Program_Main_WithinHostGlobOutsideRoots_StillLints()
    {
        // Arrange: a clean document in the sibling folder, named by an absolute glob
        using var fixture = new ConfinedFixture();
        var document = fixture.Write("outside/doc.md", CleanDocument);

        // Act
        var (exitCode, output, _) = RunMain(document, "--file-access", "within");

        // Assert: the file outside the roots was checked
        Assert.Equal(0, exitCode);
        Assert.Contains("Checked 1 file(s)", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the default configuration file of the working folder is a command-line path: it is loaded even
    ///     when the only allowed root is another folder, and the files that it names are confined to that root.
    /// </summary>
    [Fact]
    public void Program_Main_AllowRootOnlyDocs_DefaultConfigInWorkingFolderStillLoads()
    {
        // Arrange: a configuration in the working folder that selects the files of 'docs'
        using var fixture = new ConfinedFixture();
        fixture.Write("work/.ste100mark.yaml", "include: ['docs/*.md']\n");
        fixture.Write("work/docs/a.md", CleanDocument);
        fixture.Write("work/other/b.md", CleanDocument);

        // Act
        var (exitCode, output, error) = RunMain("--allow-root", "docs");

        // Assert: the configuration was read although its folder is not a root, and it selected the file inside
        Assert.Equal(string.Empty, error.Trim());
        Assert.Equal(0, exitCode);
        Assert.Contains("Checked 1 file(s)", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a configuration file named with --config is a command-line path, wherever it is, and that its
    ///     folder is a default root for the files that it names.
    /// </summary>
    [Fact]
    public void Program_Main_WithinConfigArgumentOutsideWorkingFolder_LoadsAndDefaultRootIsConfigFolder()
    {
        // Arrange: a configuration and its dictionary in a folder beside the working folder
        using var fixture = new ConfinedFixture();
        fixture.Write("work/clean.md", CleanDocument);
        fixture.Write("outside/cfg.yaml", "dictionary:\n  file: x.yaml\n");
        fixture.Write("outside/x.yaml", DictionaryFile);

        // Act
        var (exitCode, output, error) = RunMain("clean.md", "--config", "../outside/cfg.yaml", "--file-access", "within");

        // Assert: the configuration and the dictionary in its folder were read
        Assert.Equal(string.Empty, error.Trim());
        Assert.Equal(0, exitCode);
        Assert.Contains("Checked 1 file(s)", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the include patterns of a configuration that is named with --config are relative to the folder of
    ///     that configuration and not to the working folder, in the default and the contained modes.
    /// </summary>
    /// <param name="mode">The file-access mode: follow, within, or block.</param>
    [Theory]
    [InlineData("follow")]
    [InlineData("within")]
    [InlineData("block")]
    public void Program_Main_ConfigArgumentInOtherFolder_IncludePatternsRelativeToConfigFolder(string mode)
    {
        // Arrange: a configuration beside the working folder that selects the documents of its own 'docs' folder,
        // while the working folder has a 'docs' folder of its own with a document that must not be selected
        using var fixture = new ConfinedFixture();
        fixture.Write("outside/cfg.yaml", "include: ['docs/*.md']\nexclude: ['docs/skip.md']\n");
        fixture.Write("outside/docs/a.md", CleanDocument);
        fixture.Write("outside/docs/skip.md", "# Title\n\nOpen the panel; then close it.\n");
        fixture.Write("work/docs/other.md", "# Title\n\nOpen the panel; then close it.\n");

        // Act
        var (exitCode, output, error) = RunMain("--config", "../outside/cfg.yaml", "--file-access", mode);

        // Assert: only the document of the configuration folder was checked, and it passed
        Assert.Equal(string.Empty, error.Trim());
        Assert.Equal(0, exitCode);
        Assert.Contains("Checked 1 file(s)", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the include patterns of a configuration in another folder are still refused outside the roots:
    ///     the folder of the configuration is a root, and another folder is not.
    /// </summary>
    [Fact]
    public void Program_Main_ConfigArgumentInOtherFolder_IncludeOutsideRootsStillRefused()
    {
        // Arrange: a configuration that selects a document of a third folder, which is not a root
        using var fixture = new ConfinedFixture();
        fixture.Write("outside/cfg.yaml", "include: ['../third/*.md']\n");
        fixture.Write("third/doc.md", CleanDocument);

        // Act: confined, and with the default mode
        var (withinExit, withinOut, withinError) = RunMain("--config", "../outside/cfg.yaml", "--file-access", "within");
        var (followExit, followOut, _) = RunMain("--config", "../outside/cfg.yaml");

        // Assert: refused and named when confined, read by default
        Assert.Equal(1, withinExit);
        Assert.Contains("third", withinOut + withinError, StringComparison.Ordinal);
        Assert.Equal(0, followExit);
        Assert.Contains("Checked 1 file(s)", followOut, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a contained mode refuses a dictionary, glossary, or deprecated-terms file that the configuration
    ///     names by an absolute path outside the roots, naming the path, and that the default mode still reads it.
    /// </summary>
    /// <param name="kind">What the configuration names: dictionary, glossary, or deprecated.</param>
    /// <param name="mode">The file-access mode.</param>
    [Theory]
    [InlineData("dictionary", "within")]
    [InlineData("dictionary", "block")]
    [InlineData("glossary", "within")]
    [InlineData("glossary", "block")]
    [InlineData("deprecated", "within")]
    [InlineData("deprecated", "block")]
    public void Program_Main_ContainedModeConfigNamesAbsolutePathOutside_ReportsRefusalNamingPath(string kind, string mode)
    {
        // Arrange: a configuration of the working folder that names the file of the sibling folder by its full path
        using var fixture = new ConfinedFixture();
        var absolute = System.IO.Path.Combine(fixture.Scratch.Path, "outside", "x.yaml");
        fixture.WriteConfig(kind, absolute, string.Empty);

        // Act: run confined, and run with the default mode
        var (confinedExit, confinedOut, confinedError) = RunMain("clean.md", "--file-access", mode);
        var (followExit, _, followError) = RunMain("clean.md");

        // Assert: confined, a refusal that names the path and exit code 1; default, success
        Assert.Equal(1, confinedExit);
        Assert.Contains(absolute, confinedOut + confinedError, StringComparison.Ordinal);
        Assert.Equal(string.Empty, followError.Trim());
        Assert.Equal(0, followExit);
    }

    /// <summary>
    ///     Test that a link and a hard link that lead outside the roots are refused in the contained modes.
    /// </summary>
    /// <param name="hardLink">Whether the file is a hard link instead of a file below a link to a folder.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Program_Main_BlockDictionaryThroughLink_Refused(bool hardLink)
    {
        // Arrange: a dictionary outside the working folder, reached through a link or a hard link inside it
        using var fixture = new ConfinedFixture();
        fixture.Write("work/clean.md", CleanDocument);
        fixture.Write("outside/x.yaml", DictionaryFile);
        var folderLink = OperatingSystem.IsWindows() ? LinkKind.Junction : LinkKind.SymbolicLinkFolder;
        var kind = hardLink ? LinkKind.HardLink : folderLink;
        Assert.SkipUnless(fixture.Scratch.CanCreateLink(kind, out var reason), reason);
        var created = hardLink
            ? fixture.Scratch.TryCreateLink(kind, "work/hard.yaml", "outside/x.yaml", out _, out var failure)
            : fixture.Scratch.TryCreateLink(kind, "work/lnk", "outside", out _, out failure);
        Assert.SkipUnless(created, failure);
        var path = hardLink ? "hard.yaml" : "lnk/x.yaml";
        fixture.Write("work/.ste100mark.yaml", $"dictionary:\n  file: {path}\n");

        // Act
        var (blockExit, blockOut, blockError) = RunMain("clean.md", "--file-access", "block");
        var (followExit, _, _) = RunMain("clean.md");

        // Assert: refused and named in the contained mode, read by default
        Assert.Equal(1, blockExit);
        Assert.Contains(path, blockOut + blockError, StringComparison.Ordinal);
        Assert.Equal(0, followExit);
    }

    /// <summary>
    ///     Test that a <c>${VAR}</c> reference in a glossary path is refused in a contained mode, naming the variable.
    /// </summary>
    [Fact]
    public void Program_Main_WithinEnvironmentVariableInGlossaryPath_Refused()
    {
        // Arrange: a glossary inside the working folder, named through an environment variable
        const string variable = "STE100MARK_PROGRAM_TEST_DIR";
        using var fixture = new ConfinedFixture();
        fixture.Write("work/clean.md", CleanDocument);
        fixture.Write("work/terms/terms.yaml", "Zorbix: A made-up term.\n");
        fixture.Write("work/.ste100mark.yaml", "dictionary:\n  glossary-file: '${" + variable + "}/terms.yaml'\n");
        var original = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, Path.Combine(fixture.Scratch.Path, "work", "terms"));
        try
        {
            // Act
            var (withinExit, withinOut, withinError) = RunMain("clean.md", "--file-access", "within");
            var (followExit, _, _) = RunMain("clean.md");

            // Assert: refused naming the variable in a contained mode, expanded by default
            Assert.Equal(1, withinExit);
            Assert.Contains(variable, withinOut + withinError, StringComparison.Ordinal);
            Assert.Equal(0, followExit);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
    }

    /// <summary>
    ///     Test that a refused include glob is an error and not an empty selection, so the exit code is 1 and not 2.
    /// </summary>
    [Fact]
    public void Program_Main_RefusedGlob_DoesNotShrinkSelectionSilently()
    {
        // Arrange: an include pattern outside the roots, in a tree with a file inside the roots
        using var fixture = new ConfinedFixture();
        fixture.Write("work/inside.md", CleanDocument);
        fixture.Write("outside/doc.md", CleanDocument);
        fixture.Write("work/.ste100mark.yaml", "include: ['*.md', '../outside/*.md']\n");

        // Act
        var (exitCode, output, error) = RunMain("--file-access", "within");

        // Assert: the whole run failed with the refusal, and the file inside was not reported as the whole selection
        Assert.Equal(1, exitCode);
        Assert.NotEqual(Context.NoFilesMatchedExitCode, exitCode);
        Assert.Contains("outside", output + error, StringComparison.Ordinal);
        Assert.DoesNotContain("Checked 1 file(s)", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Runs Main with the given arguments and returns the exit code and what it wrote to each stream.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>The exit code, the standard output, and the standard error.</returns>
    private static (int ExitCode, string Output, string Error) RunMain(params string[] args)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            var exitCode = Program.Main(args);
            return (exitCode, outWriter.ToString(), errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     A clean document.
    /// </summary>
    private const string CleanDocument = "# Title\n\nOpen the panel.\n";

    /// <summary>
    ///     A valid dictionary file.
    /// </summary>
    private const string DictionaryFile = "froobnicate:\n  - pos: verb\n    alternatives: [configure]\n";

    /// <summary>
    ///     A scratch folder with a working folder <c>work</c> (the current directory while the fixture exists) and a
    ///     sibling folder <c>outside</c>.
    /// </summary>
    private sealed class ConfinedFixture : IDisposable
    {
        private readonly string _originalDirectory = Directory.GetCurrentDirectory();

        /// <summary>
        ///     Creates the folders and makes <c>work</c> the current directory.
        /// </summary>
        public ConfinedFixture()
        {
            Scratch = ScratchDirectory.Create("ste100mark-confined-program-");
            Scratch.CreateFolder("work");
            Scratch.CreateFolder("outside");
            Directory.SetCurrentDirectory(System.IO.Path.Combine(Scratch.Path, "work"));
        }

        /// <summary>
        ///     Gets the scratch folder.
        /// </summary>
        public ScratchDirectory Scratch { get; }

        /// <summary>
        ///     Writes a file below the scratch folder and returns its full path.
        /// </summary>
        /// <param name="relative">The path below the scratch folder.</param>
        /// <param name="content">The text.</param>
        /// <returns>The full path.</returns>
        public string Write(string relative, string content) => Scratch.WriteText(relative, content);

        /// <summary>
        ///     Writes the files of a scenario in which the configuration of the working folder names a file outside it:
        ///     a clean document, the named file, and <c>.ste100mark.yaml</c>.
        /// </summary>
        /// <param name="kind">What the configuration names: dictionary, glossary, deprecated, or include.</param>
        /// <param name="file">The path that the configuration names for the three kinds of vocabulary file.</param>
        /// <param name="include">The include pattern that the configuration names for the kind include.</param>
        public void WriteConfig(string kind, string file, string include)
        {
            Write("work/clean.md", CleanDocument);
            Write("outside/x.yaml", kind switch
            {
                "glossary" => "Zorbix: A made-up term.\n",
                "deprecated" => "old thing:\n  use: new thing\n",
                _ => DictionaryFile
            });
            Write("outside/doc.md", CleanDocument);
            Write("work/.ste100mark.yaml", kind switch
            {
                "dictionary" => $"dictionary:\n  file: '{file}'\n",
                "glossary" => $"dictionary:\n  glossary-file: '{file}'\n",
                "deprecated" => $"dictionary:\n  deprecated-file: '{file}'\n",
                _ => $"include: ['{include}']\n"
            });
        }

        /// <summary>
        ///     Restores the current directory and deletes the folders.
        /// </summary>
        public void Dispose()
        {
            Directory.SetCurrentDirectory(_originalDirectory);
            Scratch.Dispose();
        }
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
