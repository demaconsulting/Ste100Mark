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
using DemaConsulting.Ste100Mark.Cli;
using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Tests.Cli;

/// <summary>
///     Subsystem tests for the CLI subsystem covering Context and Program integration.
/// </summary>
[Collection("Sequential")]
public class CliSubsystemTests
{
    /// <summary>
    ///     Test that Context and Program work together to handle version flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits()
    {
        // Arrange: command line arguments with version flag; capture console output
        var args = new[] { "--version" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: version flag is parsed, version text is displayed, and exit code is success
            Assert.True(context.Version, "Context should parse version flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains(Program.Version, capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -v short version flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag()
    {
        // Arrange: command line arguments with -v short version flag; capture console output
        var args = new[] { "-v" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: version flag is parsed, version text is displayed, and exit code is success
            Assert.True(context.Version, "Context should parse -v flag as version");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains(Program.Version, capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle help flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits()
    {
        // Arrange: command line arguments with help flag; capture console output
        var args = new[] { "--help" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse help flag");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -? short help flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag()
    {
        // Arrange: command line arguments with -? short help flag; capture console output
        var args = new[] { "-?" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse -? flag as help");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -h short help flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag()
    {
        // Arrange: command line arguments with -h short help flag; capture console output
        var args = new[] { "-h" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse -h flag as help");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle validation flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits()
    {
        // Arrange: command line arguments with validate flag; capture console output
        var args = new[] { "--validate" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: validate flag is parsed, summary is output, and exit code is success
            Assert.True(context.Validate, "Context should parse validate flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains("Total Tests:", capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle silent flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput()
    {
        // Arrange: command line arguments with version and silent flags; capture console streams
        var args = new[] { "--version", "--silent" };
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var capturedOut = new StringWriter();
        using var capturedError = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);
            Console.SetError(capturedError);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: silent flag is parsed, exit code is success, and no console output is produced
            Assert.True(context.Silent, "Context should parse silent flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Equal(string.Empty, capturedOut.ToString());
            Assert.Equal(string.Empty, capturedError.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle results flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile()
    {
        // Arrange: temporary results file path and validation command with results output
        var tempDir = Path.GetTempPath();
        var resultsFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.trx");
        var args = new[] { "--validate", "--silent", "--results", resultsFile };

        try
        {
            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: results flag is parsed, validation runs, and results file is written
            Assert.Equal(resultsFile, context.ResultsFile);
            Assert.Equal(0, context.ExitCode);
            Assert.True(File.Exists(resultsFile), "Results file should be written to specified path");
        }
        finally
        {
            // Cleanup
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle log flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile()
    {
        // Arrange: temporary log file path and version command with log output
        var tempDir = Path.GetTempPath();
        var logFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.log");
        var args = new[] { "--version", "--log", logFile };

        try
        {
            // Act: create context and run program logic
            using (var context = Context.Create(args))
            {
                Program.Run(context);

                // Assert: version flag is parsed and exit code is success
                Assert.True(context.Version, "Context should parse version flag");
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: log file is written with version output
            Assert.True(File.Exists(logFile), "Log file should be created at specified path");
            var logContent = File.ReadAllText(logFile);
            Assert.False(string.IsNullOrWhiteSpace(logContent), "Log file should contain version output");
        }
        finally
        {
            // Cleanup
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that Program rejects unknown arguments, writes an error to stderr, and exits non-zero.
    /// </summary>
    [Fact]
    public void CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero()
    {
        // Arrange: unknown command-line argument
        var args = new[] { "--unknown-flag" };

        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke the actual CLI entry point with an unknown flag
            var result = Program.Main(args);

            // Assert: invalid arguments produce a non-zero exit code and an error on stderr
            Assert.Equal(1, result);
            var errorOutput = errWriter.ToString();
            Assert.False(string.IsNullOrWhiteSpace(errorOutput), "Program should write an error to stderr for unknown arguments");
            Assert.Contains("--unknown-flag", errorOutput);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context writes error messages to stderr.
    /// </summary>
    [Fact]
    public void CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr()
    {
        // Arrange: redirect stderr to capture error output
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: write an error message through the context
            context.WriteError("Test error message");

            // Assert: error is written to stderr and exit code reflects failure
            var errorOutput = errWriter.ToString();
            Assert.Contains("Test error message", errorOutput);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the --result legacy alias for results.
    /// </summary>
    [Fact]
    public void CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile()
    {
        // Arrange: temporary results file path and validation command with legacy --result alias
        var tempDir = Path.GetTempPath();
        var resultsFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.trx");
        var args = new[] { "--validate", "--silent", "--result", resultsFile };

        try
        {
            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: legacy --result alias is parsed, validation runs, and results file is written
            Assert.Equal(resultsFile, context.ResultsFile);
            Assert.Equal(0, context.ExitCode);
            Assert.True(File.Exists(resultsFile), "Results file should be written to specified path");
        }
        finally
        {
            // Cleanup
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle depth flag with self-validation.
    /// </summary>
    [Fact]
    public void CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth()
    {
        // Arrange: command line with --validate, --depth 2, and a log file to capture output
        var tempDir = Path.GetTempPath();
        var logFile = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.log");
        var args = new[] { "--validate", "--silent", "--depth", "2", "--log", logFile };

        try
        {
            // Act: create context and run program logic
            using (var context = Context.Create(args))
            {
                Program.Run(context);

                // Assert: depth is parsed correctly
                Assert.Equal(2, context.HeadingDepth);
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: log contains level-2 heading
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("## DEMA Consulting", logContent);
        }
        finally
        {
            // Cleanup
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that Context parses an explicit --config path.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_ContextAndProgram_AcceptsExplicitConfigPath()
    {
        // Arrange: command line arguments with an explicit lint configuration file path
        var args = new[] { "--config", "custom.ste100mark.yaml" };

        // Act: create context from the provided arguments
        using var context = Context.Create(args);

        // Assert: the explicit configuration path is preserved for the lint flow
        Assert.Equal("custom.ste100mark.yaml", context.ConfigFile);
    }

    /// <summary>
    ///     Test that Context parses the --strict flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_StrictFlow_ContextAndProgram_ParsesStrictFlag()
    {
        // Arrange: command line arguments with the strict flag
        var args = new[] { "--strict" };

        // Act: create context from the provided arguments
        using var context = Context.Create(args);

        // Assert: strict mode is preserved for the lint flow
        Assert.True(context.Strict, "Context should parse strict flag");
    }

    /// <summary>
    ///     Test that Context parses the --allow-empty flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_AllowEmptyFlow_ContextAndProgram_ParsesAllowEmptyFlag()
    {
        // Arrange: command line arguments with the allow-empty flag
        var args = new[] { "--allow-empty" };

        // Act: create context from the provided arguments
        using var context = Context.Create(args);

        // Assert: allow-empty mode is preserved for the lint flow
        Assert.True(context.AllowEmpty, "Context should parse allow-empty flag");
    }

    /// <summary>
    ///     Test that Context parses the --list-rules flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_ListRulesFlow_ContextAndProgram_ParsesListRulesFlag()
    {
        // Arrange: command line arguments with the list-rules flag
        var args = new[] { "--list-rules" };

        // Act: create context from the provided arguments
        using var context = Context.Create(args);

        // Assert: list-rules mode is preserved for the CLI dispatch flow
        Assert.True(context.ListRules, "Context should parse list-rules flag");
    }

    /// <summary>
    ///     Test that Context and Program work together to parse the --format json option and suppress the banner for lint output.
    /// </summary>
    [Fact]
    public void CliSubsystem_FormatFlow_ContextAndProgram_SelectsJsonOutputAndSuppressesBanner()
    {
        // Arrange: a clean Markdown file linted with JSON output; capture console output
        var tempDir = Path.GetTempPath();
        var filePath = Path.Combine(tempDir, $"cli_test_{Guid.NewGuid()}.md");
        var args = new[] { filePath, "--format", "json" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            File.WriteAllText(filePath, "# Title\r\n\r\nOpen the panel.\r\n");
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: JSON format is parsed, lint output stays machine-readable, and exit code is success
            Assert.Equal(OutputFormat.Json, context.Format);
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.StartsWith("{", output.TrimStart(), StringComparison.Ordinal);
            Assert.DoesNotContain("Ste100Mark version", output, StringComparison.Ordinal);
        }
        finally
        {
            Console.SetOut(originalOut);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }

    /// <summary>
    ///     Test that Context and Program work together for --format json-detailed: the banner is
    ///     suppressed, the output is one JSON document with a schema and the requested context lines.
    /// </summary>
    [Fact]
    public void CliSubsystem_DetailedFormatFlow_ContextAndProgram_SuppressesBannerAndWritesDetailedJson()
    {
        // Arrange: a file with a finding, linted with detailed JSON output in the temp directory
        var directory = Directory.CreateTempSubdirectory("ste100mark-cli-detailed-").FullName;
        var originalOut = Console.Out;
        var originalDirectory = Directory.GetCurrentDirectory();
        using var capturedOut = new StringWriter();

        try
        {
            File.WriteAllText(
                Path.Combine(directory, ".ste100mark.yaml"),
                "dictionary:\n  use-embedded: false\n  disallow:\n    perform:\n      - pos: verb\n        alternatives: [carry out]\n");
            File.WriteAllText(Path.Combine(directory, "doc.md"), "# Title\n\nThe crew will perform the check.\n");
            Directory.SetCurrentDirectory(directory);
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(["doc.md", "--format", "json-detailed", "--context-lines", "1"]);
            Program.Run(context);

            // Assert: no banner, a detailed document, and the requested context size
            Assert.Equal(OutputFormat.JsonDetailed, context.Format);
            var output = capturedOut.ToString();
            Assert.DoesNotContain("Ste100Mark version", output, StringComparison.Ordinal);
            using var document = System.Text.Json.JsonDocument.Parse(output);
            Assert.Equal("ste100mark-detailed/1", document.RootElement.GetProperty("schema").GetString());
            Assert.Equal(1, document.RootElement.GetProperty("contextLines").GetInt32());
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            Console.SetOut(originalOut);
            Directory.Delete(directory, true);
        }
    }

    /// <summary>
    ///     Test that the help command prints a requested topic from the built-in help cards.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_TopicRequested_PrintsTopic()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: ask for the command-line topic
        var answered = command.TryRun(["help", "command-line"], out var exitCode);

        // Assert: the topic card is printed and the exit code is success
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains("# Command-line options", output.ToString());
    }

    /// <summary>
    ///     Test that Context and Program work together to confine the files that the configuration names: with
    ///     --file-access within a dictionary outside the working folder is refused and named in the log.
    /// </summary>
    [Fact]
    public void CliSubsystem_FileAccessFlow_ContextAndProgram_ConfinesConfiguredFiles()
    {
        // Arrange: a working folder whose configuration names a dictionary in the sibling folder
        using var scratch = ScratchDirectory.Create("ste100mark-cli-file-access-");
        var work = scratch.CreateFolder("work");
        scratch.WriteText("work/clean.md", "# Title\n\nOpen the panel.\n");
        scratch.WriteText("work/.ste100mark.yaml", "dictionary:\n  file: ../outside/x.yaml\n");
        scratch.WriteText("outside/x.yaml", "froobnicate:\n  - pos: verb\n    alternatives: [configure]\n");
        var logFile = Path.Combine(scratch.Path, "run.log");
        var originalDirectory = Directory.GetCurrentDirectory();

        try
        {
            Directory.SetCurrentDirectory(work);

            // Act: create the context with the option, and run the program logic
            using (var context = Context.Create(["clean.md", "--file-access", "within", "--silent", "--log", logFile]))
            {
                Program.Run(context);

                // Assert: the option is parsed, and the run failed with the refusal
                Assert.Equal(LinkMode.Within, context.FileAccess.Mode);
                Assert.Equal(1, context.ExitCode);
            }

            Assert.Contains("x.yaml", File.ReadAllText(logFile), StringComparison.Ordinal);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to allow the folder that --allow-root names: the same
    ///     configuration passes when the sibling folder is an allowed root.
    /// </summary>
    [Fact]
    public void CliSubsystem_AllowRootFlow_ContextAndProgram_AllowsTheNamedFolder()
    {
        // Arrange: the same working folder and sibling folder
        using var scratch = ScratchDirectory.Create("ste100mark-cli-file-access-");
        var work = scratch.CreateFolder("work");
        scratch.WriteText("work/clean.md", "# Title\n\nOpen the panel.\n");
        scratch.WriteText("work/.ste100mark.yaml", "dictionary:\n  file: ../outside/x.yaml\n");
        scratch.WriteText("outside/x.yaml", "froobnicate:\n  - pos: verb\n    alternatives: [configure]\n");
        var originalDirectory = Directory.GetCurrentDirectory();

        try
        {
            Directory.SetCurrentDirectory(work);

            // Act: allow both folders
            using var context = Context.Create(["clean.md", "--allow-root", ".", "--allow-root", "../outside", "--silent"]);
            Program.Run(context);

            // Assert: the roots are recorded, the mode is within, and the run passed
            Assert.Equal(LinkMode.Within, context.FileAccess.Mode);
            Assert.Equal([".", "../outside"], context.FileAccess.Roots);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
        }
    }
}
