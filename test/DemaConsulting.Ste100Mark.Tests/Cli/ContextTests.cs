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

namespace DemaConsulting.Ste100Mark.Tests;

/// <summary>
///     Unit tests for the Context class.
/// </summary>
[Collection("Sequential")]
public class ContextTests
{
    /// <summary>
    ///     Test creating a context with no arguments.
    /// </summary>
    [Fact]
    public void Context_Create_NoArguments_ReturnsDefaultContext()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.False(context.Help);
        Assert.False(context.Silent);
        Assert.False(context.Validate);
        Assert.Null(context.ResultsFile);
        Assert.Equal(1, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the version flag.
    /// </summary>
    [Fact]
    public void Context_Create_VersionFlag_SetsVersionTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--version"]);

        // Assert: verify expected behavior
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short version flag.
    /// </summary>
    [Fact]
    public void Context_Create_ShortVersionFlag_SetsVersionTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-v"]);

        // Assert: verify expected behavior
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the help flag.
    /// </summary>
    [Fact]
    public void Context_Create_HelpFlag_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--help"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -h.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_H_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-h"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -?.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_Question_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-?"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the silent flag.
    /// </summary>
    [Fact]
    public void Context_Create_SilentFlag_SetsSilentTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--silent"]);

        // Assert: verify expected behavior
        Assert.True(context.Silent);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the validate flag.
    /// </summary>
    [Fact]
    public void Context_Create_ValidateFlag_SetsValidateTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--validate"]);

        // Assert: verify expected behavior
        Assert.True(context.Validate);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the results flag.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_SetsResultsFile()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--results", "test.trx"]);

        // Assert: verify expected behavior
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the log flag.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_OpensLogFile()
    {
        // Arrange: setup test conditions
        var logFile = Path.GetTempFileName();
        try
        {
            // Act: execute the operation being tested
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: verify expected behavior
            // Verify log file was written
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Test message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with an unknown argument throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));
        Assert.Contains("Unsupported argument", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --log flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log"]));
        Assert.Contains("--log", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --results flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results"]));
        Assert.Contains("--results", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the --result alias flag (legacy alias for --results).
    /// </summary>
    [Fact]
    public void Context_Create_ResultAliasFlag_SetsResultsFile()
    {
        // Act: execute the operation using the legacy --result alias
        using var context = Context.Create(["--result", "test.trx"]);

        // Assert: verify --result sets ResultsFile identically to --results
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with --result flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--result"]));
        Assert.Contains("--result", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the depth flag.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_SetsHeadingDepth()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--depth", "3"]);

        // Assert: verify expected behavior
        Assert.Equal(3, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with no depth flag returns default heading depth of 1.
    /// </summary>
    [Fact]
    public void Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify default depth is 1
        Assert.Equal(1, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with --depth flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and non-integer value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "abc"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and zero value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "0"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and value exceeding maximum throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "7"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test WriteLine writes to console output when not silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_NotSilent_WritesToConsole()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteLine("Test message");

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteLine does not write to console when silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_Silent_DoesNotWriteToConsole()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            context.WriteLine("Test message");

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.DoesNotContain("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteError does not write to console when silent.
    /// </summary>
    [Fact]
    public void Context_WriteError_Silent_DoesNotWriteToConsole()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert - error output should be suppressed in silent mode
            var output = errWriter.ToString();
            Assert.DoesNotContain("Test error message", output);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError sets exit code to 1.
    /// </summary>
    [Fact]
    public void Context_WriteError_SetsErrorExitCode()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert: verify expected behavior
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError writes message to console when not silent.
    /// </summary>
    [Fact]
    public void Context_WriteError_NotSilent_WritesToConsole()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert: verify expected behavior
            var output = errWriter.ToString();
            Assert.Contains("Test error message", output);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError writes message to log file when logging is enabled.
    /// </summary>
    [Fact]
    public void Context_WriteError_WritesToLogFile()
    {
        // Arrange: setup test conditions
        var logFile = Path.GetTempFileName();
        try
        {
            // Act - use silent to avoid console output; verify the error still goes to the log
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                context.WriteError("Test error in log");
                Assert.Equal(1, context.ExitCode);
            }

            // Assert - log file should contain the error message
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Test error in log", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with --log flag pointing to an invalid path throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException()
    {
        // Arrange: a path that cannot be opened as a file (directory or invalid characters)
        // Use a directory path so it cannot be opened as a file
        var invalidLogPath = Path.GetTempPath(); // temp directory itself, not a file

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => Context.Create(["--log", invalidLogPath]));
    }

    /// <summary>
    ///     Test creating a context with no arguments returns empty globs and defaults for the new
    ///     linting-related options.
    /// </summary>
    [Fact]
    public void Context_Create_NoArguments_ReturnsLintingDefaults()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify expected behavior
        Assert.Empty(context.Globs);
        Assert.Null(context.ConfigFile);
        Assert.Equal(OutputFormat.Text, context.Format);
        Assert.False(context.Strict);
        Assert.False(context.AllowEmpty);
        Assert.False(context.ListRules);
    }

    /// <summary>
    ///     Test that a positional (non-flag) argument is collected as a glob rather than rejected.
    /// </summary>
    [Fact]
    public void Context_Create_PositionalArgument_CollectedAsGlob()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["docs/**/*.md"]);

        // Assert: verify expected behavior
        Assert.Single(context.Globs);
        Assert.Equal("docs/**/*.md", context.Globs[0]);
    }

    /// <summary>
    ///     Test that multiple positional arguments are collected as globs in order, alongside flags.
    /// </summary>
    [Fact]
    public void Context_Create_MultiplePositionalArguments_CollectedInOrder()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["a/*.md", "--silent", "b/*.md"]);

        // Assert: verify expected behavior
        Assert.Equal(["a/*.md", "b/*.md"], context.Globs);
        Assert.True(context.Silent);
    }

    /// <summary>
    ///     Test creating a context with the config flag.
    /// </summary>
    [Fact]
    public void Context_Create_ConfigFlag_SetsConfigFile()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--config", "custom.yaml"]);

        // Assert: verify expected behavior
        Assert.Equal("custom.yaml", context.ConfigFile);
    }

    /// <summary>
    ///     Test creating a context with --config flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ConfigFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--config"]));
        Assert.Contains("--config", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --format json sets the JSON output format.
    /// </summary>
    [Fact]
    public void Context_Create_FormatFlagJson_SetsJsonFormat()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--format", "json"]);

        // Assert: verify expected behavior
        Assert.Equal(OutputFormat.Json, context.Format);
    }

    /// <summary>
    ///     Test creating a context with --format text sets the text output format.
    /// </summary>
    [Fact]
    public void Context_Create_FormatFlagText_SetsTextFormat()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--format", "text"]);

        // Assert: verify expected behavior
        Assert.Equal(OutputFormat.Text, context.Format);
    }

    /// <summary>
    ///     Test that --format json-detailed selects the detailed JSON format with two context lines.
    /// </summary>
    [Fact]
    public void Context_Create_FormatFlagJsonDetailed_SetsDetailedFormatAndDefaultContext()
    {
        // Act: create a context
        using var context = Context.Create(["--format", "json-detailed"]);

        // Assert: detailed format, default of two context lines, and IsJson is true
        Assert.Equal(OutputFormat.JsonDetailed, context.Format);
        Assert.Equal(2, context.ContextLines);
        Assert.True(context.Format.IsJson());
        Assert.False(OutputFormat.Text.IsJson());
    }

    /// <summary>
    ///     Test that --context-lines accepts the boundary values with json-detailed, in either order.
    /// </summary>
    [Theory]
    [InlineData("0")]
    [InlineData("5")]
    [InlineData("10")]
    public void Context_Create_ContextLines_ValidValue_IsStored(string value)
    {
        // Act: create contexts with the flags in both orders
        using var first = Context.Create(["--format", "json-detailed", "--context-lines", value]);
        using var second = Context.Create(["--context-lines", value, "--format", "json-detailed"]);

        // Assert: the value is stored
        Assert.Equal(int.Parse(value), first.ContextLines);
        Assert.Equal(int.Parse(value), second.ContextLines);
    }

    /// <summary>
    ///     Test that an out-of-range, non-numeric or missing --context-lines value is rejected.
    /// </summary>
    [Theory]
    [InlineData("-1")]
    [InlineData("11")]
    [InlineData("abc")]
    public void Context_Create_ContextLines_InvalidValue_ThrowsArgumentException(string value)
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            Context.Create(["--format", "json-detailed", "--context-lines", value]));
        Assert.Contains("--context-lines", exception.Message);
        Assert.Throws<ArgumentException>(() => Context.Create(["--format", "json-detailed", "--context-lines"]));
    }

    /// <summary>
    ///     Test that --context-lines without json-detailed is an argument error.
    /// </summary>
    [Theory]
    [InlineData("text")]
    [InlineData("json")]
    public void Context_Create_ContextLines_WithoutDetailedFormat_ThrowsArgumentException(string format)
    {
        // Act & Assert: explicit text or json, and the default format
        var exception = Assert.Throws<ArgumentException>(() =>
            Context.Create(["--format", format, "--context-lines", "3"]));
        Assert.Contains("json-detailed", exception.Message);
        Assert.Throws<ArgumentException>(() => Context.Create(["--context-lines", "3"]));
    }

    /// <summary>
    ///     Test creating a context with --format flag and an unsupported value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_FormatFlag_UnsupportedValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--format", "xml"]));
        Assert.Contains("--format", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --format flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_FormatFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--format"]));
        Assert.Contains("--format", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the strict flag.
    /// </summary>
    [Fact]
    public void Context_Create_StrictFlag_SetsStrictTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--strict"]);

        // Assert: verify expected behavior
        Assert.True(context.Strict);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the <c>--allow-empty</c> flag.
    /// </summary>
    [Fact]
    public void Context_Create_AllowEmptyFlag_SetsAllowEmptyTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--allow-empty"]);

        // Assert: verify expected behavior
        Assert.True(context.AllowEmpty);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the <c>--list-rules</c> flag.
    /// </summary>
    [Fact]
    public void Context_Create_ListRulesFlag_SetsListRulesTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--list-rules"]);

        // Assert: verify expected behavior
        Assert.True(context.ListRules);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that Dispose may be called multiple times without throwing.
    /// </summary>
    [Fact]
    public void Context_Dispose_CalledMultipleTimes_DoesNotThrow()
    {
        // Arrange: create a context with an opened log writer to exercise resource disposal
        var logFile = Path.GetTempFileName();
        try
        {
            using var context = Context.Create(["--log", logFile]);

            // Act / Assert: repeated disposal is safe
            context.Dispose();
            var exception = Record.Exception(() => context.Dispose());

            // Assert: verify expected behavior
            Assert.Null(exception);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that MarkFailure sets the exit code to 1 without writing any console output.
    /// </summary>
    [Fact]
    public void Context_MarkFailure_SetsExitCodeWithoutConsoleOutput()
    {
        // Arrange: redirect both console streams to detect any unexpected output
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.MarkFailure();

            // Assert: exit code reflects failure, but no console output was produced
            Assert.Equal(1, context.ExitCode);
            Assert.Equal(string.Empty, outWriter.ToString());
            Assert.Equal(string.Empty, errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that WriteNoFilesMatchedError writes the message to the error console and sets the
    ///     exit code to the distinct <see cref="Context.NoFilesMatchedExitCode"/> (2) rather than
    ///     the ordinary failure exit code (1).
    /// </summary>
    [Fact]
    public void Context_WriteNoFilesMatchedError_SetsNoFilesMatchedExitCode()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteNoFilesMatchedError("No files matched");

            // Assert: verify expected behavior
            Assert.Equal(2, context.ExitCode);
            Assert.Contains("No files matched", errWriter.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that MarkNoFilesMatched sets the distinct exit code 2 without writing any console
    ///     output, mirroring <see cref="Context_MarkFailure_SetsExitCodeWithoutConsoleOutput"/> for
    ///     the JSON-mode zero-files-matched failure path.
    /// </summary>
    [Fact]
    public void Context_MarkNoFilesMatched_SetsExitCodeWithoutConsoleOutput()
    {
        // Arrange: redirect both console streams to detect any unexpected output
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.MarkNoFilesMatched();

            // Assert: exit code reflects the zero-files-matched failure, but no console output
            Assert.Equal(2, context.ExitCode);
            Assert.Equal(string.Empty, outWriter.ToString());
            Assert.Equal(string.Empty, errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Regression guard: when both a reported error and a zero-files-matched condition occur on
    ///     the same context, <see cref="Context.ExitCode"/> must return 1 (the reported-error code),
    ///     never silently masking a genuine error behind the zero-files exit code.
    /// </summary>
    [Fact]
    public void Context_WriteErrorThenMarkNoFilesMatched_ExitCodeRemainsOne()
    {
        // Arrange: redirect the error console so WriteError does not pollute test output
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: report a genuine error first, then mark zero files matched
            context.WriteError("Test error message");
            context.MarkNoFilesMatched();

            // Assert: the reported-error exit code takes precedence
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that an argument error message is exactly the intended text, with no parameter-name suffix.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_MessageHasNoParameterName()
    {
        // Act: parse an unknown argument
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));

        // Assert: the message is the intended text only, as Program prints it to the user
        Assert.Equal("Unsupported argument '--unknown'", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --log value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the log file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log", "--silent"]));

        // Assert: the usual missing-value error is reported instead of taking '--silent' as the file name
        Assert.Equal("--log requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --results value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the results file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results", "--validate"]));

        // Assert: the usual missing-value error is reported
        Assert.Equal("--results requires a results filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --config value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_ConfigFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the configuration file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--config", "--strict"]));

        // Assert: the usual missing-value error is reported instead of taking '--strict' as the file name
        Assert.Equal("--config requires a lint configuration file argument", exception.Message);
    }

    /// <summary>
    ///     Test that a value starting with '-' that is not an option of the tool is still accepted.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile()
    {
        // Act: give a file name that starts with '-' but is not an option name
        using var context = Context.Create(["--results", "-results.trx"]);

        // Assert: the value is taken as the file name
        Assert.Equal("-results.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that --log creates the folder of the log file when it does not exist.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_MissingFolder_CreatesLogFile()
    {
        // Arrange: a log file path below a folder that does not exist
        var rootDir = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}");
        var logFile = Path.Combine(rootDir, "missing", "output.log");
        try
        {
            // Act: open the log and write to it
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
            }

            // Assert: the folder and the log file were created
            Assert.Contains("Test message", File.ReadAllText(logFile));
        }
        finally
        {
            if (Directory.Exists(rootDir))
            {
                Directory.Delete(rootDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that --log reports an InvalidOperationException when the folder of the log file cannot be created.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException()
    {
        // Arrange: a file that stands where the folder of the log file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            // Act & Assert: the usual log-open error is reported
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Create(["--log", Path.Combine(blockingFile, "output.log")]));
            Assert.StartsWith("Failed to open log file", exception.Message);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that without a file-access option the mode is follow, with no roots, and the scope is not contained.
    /// </summary>
    [Fact]
    public void Context_Create_NoFileAccessOptions_FollowsByDefault()
    {
        // Act
        using var context = Context.Create(["docs/*.md"]);

        // Assert: the default of earlier versions
        Assert.Equal(LinkMode.Follow, context.FileAccess.Mode);
        Assert.Empty(context.FileAccess.Roots);
        Assert.False(context.FileAccess.IsContained);
    }

    /// <summary>
    ///     Test that --file-access sets the mode, ignoring case and surrounding white space, and takes a value that
    ///     looks like a glob as the mode.
    /// </summary>
    /// <param name="value">The value as written.</param>
    /// <param name="expected">The mode that it selects.</param>
    [Theory]
    [InlineData("follow", LinkMode.Follow)]
    [InlineData("within", LinkMode.Within)]
    [InlineData("block", LinkMode.Block)]
    [InlineData("  WITHIN ", LinkMode.Within)]
    [InlineData("Block", LinkMode.Block)]
    public void Context_Create_FileAccessValue_SetsMode(string value, LinkMode expected)
    {
        // Act
        using var context = Context.Create(["--file-access", value, "a.md"]);

        // Assert: the mode is set and the glob after it is still a glob
        Assert.Equal(expected, context.FileAccess.Mode);
        Assert.Equal(["a.md"], context.Globs);
    }

    /// <summary>
    ///     Test that --allow-root implies the within mode, records every root in order as written, and can be given
    ///     more than once.
    /// </summary>
    [Fact]
    public void Context_Create_AllowRoot_ImpliesWithinAndRecordsRoots()
    {
        // Act
        using var context = Context.Create(["--allow-root", "docs", "--allow-root", "../shared", "a.md"]);

        // Assert
        Assert.Equal(LinkMode.Within, context.FileAccess.Mode);
        Assert.True(context.FileAccess.IsContained);
        Assert.Equal(["docs", "../shared"], context.FileAccess.Roots);
        Assert.Equal(["a.md"], context.Globs);
    }

    /// <summary>
    ///     Test that a legacy value of --file-access is refused with the shared message that names the replacement.
    /// </summary>
    /// <param name="value">The legacy value.</param>
    /// <param name="message">The exact message of the shared helper.</param>
    [Theory]
    [InlineData("any", "Option value 'any' is not valid; --file-access takes follow, within, or block: write follow instead of any.")]
    [InlineData("roots", "Option value 'roots' is not valid; --file-access takes follow, within, or block: write within instead of roots.")]
    [InlineData("no-symlinks", "Option value 'no-symlinks' is not valid; --file-access takes follow, within, or block: write block instead of no-symlinks (block also keeps files inside the allowed roots).")]
    [InlineData("roots,no-symlinks", "Option value 'roots,no-symlinks' is not valid; --file-access takes follow, within, or block: write block instead of roots,no-symlinks.")]
    [InlineData("no-symlinks,roots", "Option value 'no-symlinks,roots' is not valid; --file-access takes follow, within, or block: write block instead of no-symlinks,roots.")]
    public void Context_Create_FileAccessLegacyValue_ThrowsPathExceptionWithReplacement(string value, string message)
    {
        // Act
        var exception = Assert.Throws<PathException>(() => Context.Create(["--file-access", value]));

        // Assert: an argument error with the exact shared text, which Program prints after 'Error: '
        Assert.IsAssignableFrom<ArgumentException>(exception);
        Assert.Equal(message, exception.Message);
    }

    /// <summary>
    ///     Test that an invalid mode, a missing mode, and a missing root are refused with the shared messages.
    /// </summary>
    [Fact]
    public void Context_Create_FileAccessInvalidOrMissingValue_ThrowsSharedMessages()
    {
        // Act
        var invalid = Assert.Throws<PathException>(() => Context.Create(["--file-access", "bogus"]));
        var missingMode = Assert.Throws<PathException>(() => Context.Create(["--file-access"]));
        var missingRoot = Assert.Throws<PathException>(() => Context.Create(["a.md", "--allow-root"]));

        // Assert
        Assert.Equal("Option value 'bogus' is not valid; --file-access takes follow, within, or block.", invalid.Message);
        Assert.Equal("Option value '--file-access' is not valid; it needs a mode: follow, within, or block.", missingMode.Message);
        Assert.Equal("Option value '--allow-root' is not valid; it needs a folder or file.", missingRoot.Message);
    }

    /// <summary>
    ///     Test that a file-access option in place of the --log value is reported as a missing log value, like any other
    ///     option of the tool.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FollowedByFileAccessOption_ReportsMissingLogValue()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log", "--file-access", "within"]));

        // Assert
        Assert.Equal("--log requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that --allow-root with --file-access follow is a conflict that the shared helper reports when the scope is
    ///     created, in either order, and that the last mode wins.
    /// </summary>
    [Fact]
    public void Context_Create_AllowRootWithFollow_FailsWhenScopeCreated()
    {
        // Arrange: the conflict in both orders, and a last mode that resolves it
        using var rootFirst = Context.Create(["--allow-root", ".", "--file-access", "follow"]);
        using var modeFirst = Context.Create(["--file-access", "follow", "--allow-root", "."]);
        using var resolved = Context.Create(["--allow-root", ".", "--file-access", "follow", "--file-access", "within"]);
        var workingDirectory = Directory.GetCurrentDirectory();

        // Act
        var first = Assert.Throws<PathException>(() => rootFirst.FileAccess.CreateContentScope(workingDirectory, []));
        var second = Assert.Throws<PathException>(() => modeFirst.FileAccess.CreateContentScope(workingDirectory, []));
        using var scope = resolved.FileAccess.CreateContentScope(workingDirectory, []);

        // Assert: the parse accepted both, the scope creation refuses the conflict, and the last mode wins
        Assert.Equal("Option value '--allow-root' is not valid; it cannot be used with --file-access follow.", first.Message);
        Assert.Equal(first.Message, second.Message);
        Assert.True(scope.IsContained);
    }
}
