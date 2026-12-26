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

using System.Globalization;
using System.Text.RegularExpressions;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Integration;
using DemaConsulting.HelpCards.Testing;
using DemaConsulting.Ste100Mark.Cli;
using DemaConsulting.Ste100Mark.Core.Help;

namespace DemaConsulting.Ste100Mark.Tests.Cli;

/// <summary>
///     Unit tests for the HelpCommand class.
/// </summary>
public class HelpCommandTests
{
    /// <summary>
    ///     The widest line a printed help card may have.
    /// </summary>
    private const int MaxLineWidth = 120;

    /// <summary>
    ///     The terminal width at which the prose of every printed help card must fit.
    /// </summary>
    private const int TerminalWidth = 80;

    /// <summary>
    ///     The version the width test prints for the <c>{{version}}</c> token: a long prerelease version
    ///     with a commit hash, fixed so that the measured width does not depend on how the build stamps the
    ///     tool (a local build prints <c>0.0.0+hash</c>, a CI build <c>0.0.0-run.N+hash</c>).
    /// </summary>
    private const string RepresentativeVersion = "10.0.0-preview.123+0123456789abcdef0123456789abcdef01234567";

    /// <summary>
    ///     Test that the help verb alone prints the topic index and exits with code 0.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: run the help verb
        var answered = command.TryRun(["help"], out var exitCode);

        // Assert: the command answered, succeeded, printed the index header, and listed every root
        // topic as an id followed by its description
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        HelpIndexAssert.ContainsTopicIndex(output.ToString());
    }

    /// <summary>
    ///     Test that the topics that existed before the library cards moved to Core are all still answered,
    ///     together with the new <c>library</c> topic, and that the library topics are listed before the tool
    ///     topics.
    /// </summary>
    [Fact]
    public void HelpCommand_RootCardIds_AreTheLibraryRootsThenTheToolRoots()
    {
        // Arrange: the ten topics of the tool before the split
        string[] previous =
        [
            "getting-started", "command-line", "rules", "configuration", "dictionaries", "suppressions", "output",
            "ci", "self-validation", "troubleshooting"
        ];

        // Act: the roots of the shipped catalog
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var roots = catalog.Roots.Select(card => card.Id).ToList();

        // Assert: the library roots come first, then the tool roots, and every previous topic is still a root
        Assert.Equal(HelpCommand.RootCardIds, roots);
        Assert.Equal(Ste100MarkHelp.RootIds, roots.Take(Ste100MarkHelp.RootIds.Count));
        Assert.Equal(
            ["getting-started", "command-line", "ci", "self-validation", "troubleshooting"],
            roots.Skip(Ste100MarkHelp.RootIds.Count));
        Assert.All(previous, topic => Assert.Contains(topic, roots));
        Assert.Contains("library", roots);
    }

    /// <summary>
    ///     Test that each topic that moved to Core prints the library text and the command-line text that the tool
    ///     adds, and keeps the command examples of the tool: the overlay of the tool extends the library card.
    /// </summary>
    /// <param name="topic">The topic.</param>
    /// <param name="libraryText">A sentence that comes from the library card.</param>
    /// <param name="toolText">A sentence that comes from the overlay of the tool.</param>
    /// <param name="example">The name of a command example of the overlay.</param>
    [Theory]
    [InlineData("rules", "Official rules are ASD-STE100 rules", "--list-rules", "list")]
    [InlineData("rules/dictionary", "STE100-DICT reports a word", "Run the tool on a file", "word")]
    [InlineData("rules/length", "STE100-4.1 reports a sentence", "exits 1", "long-sentence")]
    [InlineData("rules/punctuation", "STE100-8.1 reports a semicolon", "Fix them all before you run the tool", "fixed")]
    [InlineData("rules/verbs", "heuristics of Ste100Mark", "only with --strict", "strict")]
    [InlineData("configuration", "A configuration is the `.ste100mark.yaml` file", "from the current folder only", "procedure")]
    [InlineData("dictionaries", "The dictionary lists the words to avoid", "Name the configuration of the sample", "check")]
    [InlineData("suppressions", "no inline suppression comments", "Globs on the command line replace", "snippets")]
    [InlineData("output", "One class, `DiagnosticReporter`", "The text report starts with a banner", "json")]
    public void HelpCommand_TryRun_MovedTopic_HasLibraryTextToolTextAndCommandExample(
        string topic,
        string libraryText,
        string toolText,
        string example)
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: print the topic, then list its examples
        var answered = command.TryRun(["help", .. topic.Split('/')], out var exitCode);
        var text = Regex.Replace(output.ToString(), @"\s+", " ");
        using var examplesOutput = new StringWriter();
        var examplesAnswered = HelpCommand.Create(examplesOutput, error).TryRun(["help", .. topic.Split('/'), "--examples"], out var examplesExitCode);

        // Assert: both sources contributed, the topic has no unresolved token, and the command example is there
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.True(examplesAnswered);
        Assert.Equal(0, examplesExitCode);
        Assert.Contains(libraryText, text, StringComparison.Ordinal);
        Assert.Contains(toolText, text, StringComparison.Ordinal);
        Assert.Contains($"## {example}", examplesOutput.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("{{", text, StringComparison.Ordinal);
        Assert.Equal(string.Empty, error.ToString());
    }

    /// <summary>
    ///     Test that the <c>library</c> topic that Core adds is printed by the tool, with the library text and
    ///     without an unresolved token.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_LibraryTopic_PrintsTheLibraryCard()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: print the library topic
        var answered = command.TryRun(["help", "library"], out var exitCode);

        // Assert: the topic answered with the card of the library
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains("DemaConsulting.Ste100Mark.Core", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("LintConfigurationException", output.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("{{", output.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a help request for a topic that does not exist is answered with a non-zero exit code and an
    ///     error message that names the topic, and that nothing is written to the output.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_UnknownTopic_ReturnsNonZeroAndWritesErrorToErrorStream()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: ask for a topic that does not exist
        var answered = command.TryRun(["help", "no-such-topic"], out var exitCode);

        // Assert: the help command answered the request, failed, and wrote the error and no topic text
        Assert.True(answered);
        Assert.Equal(2, exitCode);
        Assert.Contains("no-such-topic", error.ToString(), StringComparison.Ordinal);
        Assert.Equal(string.Empty, output.ToString());
    }

    /// <summary>
    ///     Test that malformed help arguments (an option that does not exist, a width that is not a number) are
    ///     answered with a non-zero exit code and an error message, and that no topic text is written.
    /// </summary>
    /// <param name="argument">The malformed argument or option.</param>
    /// <param name="value">The value of the option, or <see langword="null"/> when it has none.</param>
    [Theory]
    [InlineData("--no-such-option", null)]
    [InlineData("--width", "not-a-number")]
    public void HelpCommand_TryRun_MalformedHelpArguments_ReturnsNonZeroAndWritesErrorToErrorStream(string argument, string? value)
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);
        string[] args = value is null ? ["help", "rules", argument] : ["help", "rules", argument, value];

        // Act: run the help verb with the malformed argument
        var answered = command.TryRun(args, out var exitCode);

        // Assert: the help command answered the request, failed, and wrote an error and no topic text
        Assert.True(answered);
        Assert.Equal(2, exitCode);
        Assert.NotEqual(string.Empty, error.ToString());
        Assert.Equal(string.Empty, output.ToString());
    }

    /// <summary>
    ///     Test that arguments that are not a help request are not answered: the command returns
    ///     <see langword="false"/>, leaves the exit code at 0, and writes nothing, so the caller continues with
    ///     the option parser.
    /// </summary>
    /// <param name="args">The arguments of a run that is not a help request.</param>
    [Theory]
    [InlineData("--version")]
    [InlineData("docs/**/*.md")]
    [InlineData("--help")]
    public void HelpCommand_TryRun_NotAHelpRequest_ReturnsFalseAndWritesNothing(string args)
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: offer the arguments to the help command
        var answered = command.TryRun([args], out var exitCode);

        // Assert: not answered, no exit code set, and nothing written
        Assert.False(answered);
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, output.ToString());
        Assert.Equal(string.Empty, error.ToString());
    }

    /// <summary>
    ///     Test that the shipped catalog passes validation with warnings treated as errors; the
    ///     validation covers the expected topics, the purpose tags, and the command examples.
    /// </summary>
    [Fact]
    public void HelpCommand_CreateOptions_ShippedCatalog_PassesValidation()
    {
        // Arrange: validate exactly the composition the tool ships, with warnings as errors
        var configuration = HelpCommand.CreateOptions().GetCatalogConfiguration();
        var options = new HelpValidationOptions { WarningsAreErrors = true };

        // Act: validate the catalog; the validator throws an exception that lists every defect
        var exception = Record.Exception(() => HelpCardValidator.AssertValid(configuration, options));

        // Assert: no defect was found
        Assert.Null(exception);
    }

    /// <summary>
    ///     Test that every card prints in lines no wider than the maximum line width.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth()
    {
        // Arrange: the cards the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: print every card with the shipped options but a fixed version, with its links and tokens
        // expanded, and measure its widest line
        var widths = catalog.Cards.Select(card =>
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var shipped = HelpCommand.CreateOptions(output, error);
            var cli = HelpCli.Create(new HelpCliOptions
            {
                ToolName = shipped.ToolName,
                Version = RepresentativeVersion,
                ConfigureCatalog = shipped.ConfigureCatalog,
                CommandTemplate = shipped.CommandTemplate,
                DefaultWidth = shipped.DefaultWidth,
                Output = output,
                Error = error
            });
            var answered = cli.TryRun(["help", card.Id], out var exitCode);
            return (card.Id, Answered: answered, ExitCode: exitCode, Width: output.ToString().Split('\n').Max(line => line.TrimEnd('\r').Length));
        }).ToList();

        // Assert: every card was answered with exit code 0, and none has a line wider than the maximum
        Assert.NotEmpty(widths);
        Assert.All(widths, width =>
        {
            Assert.True(width.Answered, $"Card '{width.Id}' was not answered.");
            Assert.Equal(0, width.ExitCode);
            Assert.True(
                width.Width <= MaxLineWidth,
                $"Card '{width.Id}' has a line of {width.Width} characters; the maximum is {MaxLineWidth}.");
        });
    }

    /// <summary>
    ///     Test that every card printed at the terminal width of 80 columns has no prose line wider than 80
    ///     columns; lines inside fenced code blocks keep their breaks and are left to the 120-column test.
    /// </summary>
    [Fact]
    public void HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth()
    {
        // Arrange: the cards the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: print every card in text format at the terminal width with a fixed version, and collect
        // the lines outside fenced code blocks that are wider than the terminal
        var results = catalog.Cards.Select(card =>
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var shipped = HelpCommand.CreateOptions(output, error);
            var cli = HelpCli.Create(new HelpCliOptions
            {
                ToolName = shipped.ToolName,
                Version = RepresentativeVersion,
                ConfigureCatalog = shipped.ConfigureCatalog,
                CommandTemplate = shipped.CommandTemplate,
                DefaultWidth = shipped.DefaultWidth,
                Output = output,
                Error = error
            });
            var answered = cli.TryRun(
                ["help", card.Id, "--width", TerminalWidth.ToString(CultureInfo.InvariantCulture)],
                out var exitCode);
            return (card.Id, Answered: answered, ExitCode: exitCode, WideLines: FindWideProseLines(output.ToString()));
        }).ToList();

        // Assert: every card was answered with exit code 0, and none has a prose line wider than the terminal
        Assert.NotEmpty(results);
        Assert.All(results, result =>
        {
            Assert.True(result.Answered, $"Card '{result.Id}' was not answered.");
            Assert.Equal(0, result.ExitCode);
            Assert.True(
                result.WideLines.Count == 0,
                $"Card '{result.Id}' has prose lines wider than {TerminalWidth} columns:\n"
                + string.Join("\n", result.WideLines));
        });
    }

    /// <summary>
    ///     Finds the lines of printed help text that are outside fenced code blocks and wider than the
    ///     terminal width.
    /// </summary>
    /// <param name="text">The printed help text.</param>
    /// <returns>The wide prose lines, in order.</returns>
    private static List<string> FindWideProseLines(string text)
    {
        var wideLines = new List<string>();
        var inFence = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
                continue;
            }

            if (!inFence && line.Length > TerminalWidth)
            {
                wideLines.Add(line);
            }
        }

        return wideLines;
    }
}
