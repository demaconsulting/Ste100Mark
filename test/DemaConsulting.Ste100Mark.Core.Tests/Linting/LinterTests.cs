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

using System.Text.RegularExpressions;
using DemaConsulting.FileScope;
using DemaConsulting.Ste100Mark.Core.Linting;

// The linting tests drive the linter through a test host that behaves like the command-line host:
// "Context" is the host and "Linter.Run(context)" runs it the way the command-line tool does,
// through the public Linter API. The public API itself is covered by LinterLibraryTests.
using Context = DemaConsulting.Ste100Mark.Core.Tests.Linting.LintRunHost;
using Linter = DemaConsulting.Ste100Mark.Core.Tests.Linting.LintRunner;

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

/// <summary>
///     Unit tests for the Linter orchestrator class.
/// </summary>
/// <remarks>
///     Each test runs against an isolated temporary directory made the current directory for the
///     duration of the test, since <see cref="Linter"/> resolves globs and the default
///     <c>.ste100mark.yaml</c> path relative to <see cref="Directory.GetCurrentDirectory"/>. Tests
///     are sequential (shared process-wide current directory) via the "Sequential" collection.
/// </remarks>
[Collection("Sequential")]
public sealed class LinterTests : IDisposable
{
    private readonly string _originalDirectory;
    private readonly DirectoryInfo _tempDirectory;

    /// <summary>
    ///     Creates an isolated temporary working directory and makes it current for the test.
    /// </summary>
    public LinterTests()
    {
        _originalDirectory = Directory.GetCurrentDirectory();
        _tempDirectory = Directory.CreateTempSubdirectory("ste100mark-linter-test-");
        Directory.SetCurrentDirectory(_tempDirectory.FullName);
    }

    /// <summary>
    ///     Restores the original current directory and removes the temporary directory.
    /// </summary>
    public void Dispose()
    {
        Directory.SetCurrentDirectory(_originalDirectory);
        _tempDirectory.Delete(true);
    }

    /// <summary>
    ///     Test that linting a clean Markdown file (no violations) produces exit code 0.
    /// </summary>
    [Fact]
    public void Run_CleanMarkdownFile_ProducesSuccessExitCode()
    {
        // Arrange: a short, compliant Markdown file
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["clean.md", "--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: verify expected behavior
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that linting a Markdown file with a semicolon produces a non-zero exit code.
    /// </summary>
    [Fact]
    public void Run_FileWithSemicolon_ProducesFailureExitCode()
    {
        // Arrange: a Markdown file violating the no-semicolons rule
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "bad.md"), "# Title\n\nOpen the panel; then close it.\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["bad.md", "--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: verify expected behavior
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a warn-only finding (passive voice) does not fail the build without --strict.
    /// </summary>
    [Fact]
    public void Run_WarnOnlyFinding_WithoutStrict_ProducesSuccessExitCode()
    {
        // Arrange: a Markdown file matching only the advisory passive-voice heuristic
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "passive.md"), "# Title\n\nThe report was written by the team.\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["passive.md", "--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: verify expected behavior
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that --strict promotes a warn-only finding to a failure exit code.
    /// </summary>
    [Fact]
    public void Run_WarnOnlyFinding_WithStrict_ProducesFailureExitCode()
    {
        // Arrange: the same advisory-only file, this time with --strict
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "passive.md"), "# Title\n\nThe report was written by the team.\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["passive.md", "--strict", "--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: verify expected behavior
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that positional glob arguments override the configuration file's include/exclude
    ///     patterns.
    /// </summary>
    [Fact]
    public void Run_PositionalGlobs_OverrideConfigInclude()
    {
        // Arrange: a config that would only include "other.md", but a positional glob for "clean.md"
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"), "include: [\"other.md\"]\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["clean.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the explicitly-globbed file was checked, not the (non-existent) configured one
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a positional glob matching zero files produces the distinct
    ///     <see cref="Context.NoFilesMatchedExitCode"/> (2) rather than a silent clean pass.
    /// </summary>
    [Fact]
    public void Run_NoFilesMatchViaGlobs_ProducesNoFilesMatchedExitCode()
    {
        // Arrange: a positional glob that matches nothing in the empty temp directory
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["no-such-file-*.md", "--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: verify expected behavior
            Assert.Equal(Context.NoFilesMatchedExitCode, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a configured <c>include</c> pattern matching zero files (with no positional
    ///     globs supplied) produces the same distinct exit code as the CLI-glob case above.
    /// </summary>
    [Fact]
    public void Run_NoFilesMatchViaConfigInclude_ProducesNoFilesMatchedExitCode()
    {
        // Arrange: a config include pattern that matches no files on disk
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"), "include: [\"no-such-file.md\"]\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: verify expected behavior
            Assert.Equal(Context.NoFilesMatchedExitCode, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a configured <c>exclude</c> pattern that subtracts every file matched by
    ///     <c>include</c> produces the same distinct exit code as the empty-include case above,
    ///     exercising the branch of <c>ResolveFiles</c> that subtracts a matching exclude set down
    ///     to zero rather than merely matching an empty include set.
    /// </summary>
    [Fact]
    public void Run_NoFilesMatchViaConfigIncludeExcludeSubtraction_ProducesNoFilesMatchedExitCode()
    {
        // Arrange: one file matched by include, then removed entirely by exclude
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "excluded.md"), "# Title\n\nOpen the panel.\n");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            "include: [\"excluded.md\"]\nexclude: [\"excluded.md\"]\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the include match was fully subtracted by exclude, leaving zero files
            Assert.Equal(Context.NoFilesMatchedExitCode, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that <c>--allow-empty</c> opts a zero-matched glob selection back into the ordinary
    ///     success exit code (0), for legitimate scenarios where an empty selection is expected.
    /// </summary>
    [Fact]
    public void Run_NoFilesMatchWithAllowEmpty_ProducesSuccessExitCode()
    {
        // Arrange: the same zero-match glob as above, plus --allow-empty
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["no-such-file-*.md", "--allow-empty", "--silent"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: verify expected behavior
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a relative glob pattern (e.g. <c>docs/**/*.md</c>) matches files nested under a
    ///     subdirectory, as a regression baseline for the absolute-glob equivalent below.
    /// </summary>
    [Fact]
    public void Run_RelativeGlobPattern_MatchesConfiguredFiles()
    {
        // Arrange: a nested Markdown file matched only via a recursive relative glob
        Directory.CreateDirectory(Path.Combine(_tempDirectory.FullName, "docs"));
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "docs", "clean.md"), "# Title\n\nOpen the panel.\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["docs/**/*.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the nested file was found via the relative glob
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that an absolute glob pattern (rooted at the temp directory's own absolute path)
    ///     matches the same nested files a relative glob would, proving absolute glob patterns are
    ///     no longer silently ignored.
    /// </summary>
    [Fact]
    public void Run_AbsoluteGlobPattern_MatchesConfiguredFiles()
    {
        // Arrange: a nested Markdown file matched via an absolute recursive glob
        Directory.CreateDirectory(Path.Combine(_tempDirectory.FullName, "docs"));
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "docs", "clean.md"), "# Title\n\nOpen the panel.\n");
        var absoluteGlob = Path.Combine(_tempDirectory.FullName, "docs", "**", "*.md");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([absoluteGlob]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the nested file was found via the absolute glob
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a relative literal file path (no glob metacharacters) matches exactly one
    ///     file, as a regression baseline for the absolute-literal-path equivalent below.
    /// </summary>
    [Fact]
    public void Run_RelativeLiteralFilePath_MatchesSingleFile()
    {
        // Arrange: a single Markdown file referenced by its relative literal path
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["clean.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the file was found via its relative literal path
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that an absolute literal file path (no glob metacharacters) matches exactly one
    ///     file, proving absolute literal paths are no longer silently ignored.
    /// </summary>
    [Fact]
    public void Run_AbsoluteLiteralFilePath_MatchesSingleFile()
    {
        // Arrange: a single Markdown file referenced by its absolute literal path
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        var absolutePath = Path.Combine(_tempDirectory.FullName, "clean.md");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([absolutePath]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the file was found via its absolute literal path
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that an absolute include pattern combined with a relative exclude pattern (from
    ///     configuration) correctly excludes the matched file, proving include and exclude
    ///     patterns resolve correctly even when rooted differently.
    /// </summary>
    [Fact]
    public void Run_AbsoluteIncludeWithRelativeExclude_ExcludesMatchedFile()
    {
        // Arrange: two files matched by an absolute include glob, one excluded by a relative
        // exclude pattern from configuration
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "excluded.md"), "# Title\n\nOpen the panel.\n");
        var absoluteInclude = Path.Combine(Directory.GetCurrentDirectory(), "*.md");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            $"include: [\"{absoluteInclude.Replace("\\", "\\\\")}\"]\nexclude: [\"excluded.md\"]\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: only the non-excluded file was checked
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that an absolute include pattern whose directory portion is spelled with different
    ///     casing than the current directory still selects the files and still has a relative
    ///     exclude pattern applied. The literal directory prefix of a pattern follows the case
    ///     rule of the operating system, so the test is skipped on Linux, where it is case
    ///     sensitive.
    /// </summary>
    [Fact]
    public void Run_AbsoluteIncludeWithMismatchedCasingAndRelativeExclude_ExcludesMatchedFile()
    {
        // Arrange: two files matched by an absolute include glob whose directory portion is
        // spelled in a different case than the actual directory, with one file excluded by a
        // relative exclude pattern
        Assert.SkipWhen(OperatingSystem.IsLinux(), "The literal directory prefix of a pattern is case sensitive on Linux.");
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "excluded.md"), "# Title\n\nOpen the panel.\n");
        var mismatchedCaseDirectory = Directory.GetCurrentDirectory().ToUpperInvariant();
        var absoluteInclude = Path.Combine(mismatchedCaseDirectory, "*.md");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            $"include: [\"{absoluteInclude.Replace("\\", "\\\\")}\"]\nexclude: [\"excluded.md\"]\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: only the non-excluded file was checked, proving the mismatched-case
            // include root and the true-cased exclude root were recognized as the same directory
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that an absolute include pattern combined with an absolute exclude pattern (from
    ///     configuration) correctly excludes the matched file, proving include and exclude
    ///     patterns resolve independently by absolute path even when both are rooted.
    /// </summary>
    [Fact]
    public void Run_AbsoluteIncludeWithAbsoluteExclude_ExcludesMatchedFile()
    {
        // Arrange: two files matched by an absolute include glob, one excluded by an absolute
        // exclude pattern from configuration
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "excluded.md"), "# Title\n\nOpen the panel.\n");
        var absoluteInclude = Path.Combine(_tempDirectory.FullName, "*.md");
        var absoluteExclude = Path.Combine(_tempDirectory.FullName, "excluded.md");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            $"include: [\"{absoluteInclude.Replace("\\", "\\\\")}\"]\n" +
            $"exclude: [\"{absoluteExclude.Replace("\\", "\\\\")}\"]\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: only the non-excluded file was checked
            var output = outWriter.ToString();
            Assert.Contains("Checked 1 file(s)", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that JSON-format output includes a <c>files</c> array listing every checked file's
    ///     relative path and <c>"checked"</c> status, and that an excluded file does not appear in
    ///     it, proving a JSON consumer can learn exactly which files the effective file selection
    ///     resolved to without reimplementing the tool's glob/include/exclude resolution.
    /// </summary>
    [Fact]
    public void Run_JsonFormat_FilesArrayListsCheckedFilesAndOmitsExcludedFiles()
    {
        // Arrange: two files matched by include, one subtracted by exclude
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "clean.md"), "# Title\n\nOpen the panel.\n");
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "excluded.md"), "# Title\n\nOpen the panel.\n");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            "include: [\"*.md\"]\nexclude: [\"excluded.md\"]\n");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--format", "json"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the files array contains exactly the one non-excluded file, checked
            using var document = System.Text.Json.JsonDocument.Parse(outWriter.ToString());
            var files = document.RootElement.GetProperty("files");
            Assert.Equal(1, files.GetArrayLength());
            Assert.Equal("clean.md", files[0].GetProperty("path").GetString());
            Assert.Equal("checked", files[0].GetProperty("status").GetString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that detailed JSON output reports the right location, context kind, sentence and
    ///     context for dictionary findings in a heading, a table cell, a list item and a paragraph,
    ///     and that structural findings carry no detail.
    /// </summary>
    [Fact]
    public void Run_JsonDetailed_ReportsDetailForEachBlockKind()
    {
        // Arrange: a dictionary entry and one finding in each block kind plus a semicolon finding
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n  use-embedded: false\n  disallow:\n    perform:\n      - pos: verb\n        alternatives: [carry out]\n");
        WriteFile(
            "doc.md",
            "# We perform tests\n\nThe crew will perform the check; the valve opens.\n\n- We perform the test.\n\n| Item | Note |\n| --- | --- |\n| Valve | We perform it. |\n");

        // Act: run with detailed output and one context line
        var (exitCode, output) = RunLinter("doc.md", "--format", "json-detailed", "--context-lines", "1");

        // Assert: parse the document and check each finding
        Assert.NotEqual(0, exitCode);
        using var document = System.Text.Json.JsonDocument.Parse(output);
        Assert.Equal("ste100mark-detailed/1", document.RootElement.GetProperty("schema").GetString());
        var diagnostics = document.RootElement.GetProperty("diagnostics").EnumerateArray().ToList();
        var dict = diagnostics.Where(d => d.GetProperty("ruleCode").GetString() == "STE100-DICT").ToList();
        Assert.Equal(4, dict.Count);
        var kinds = dict.Select(d => d.GetProperty("detail").GetProperty("contextKind").GetString()).ToList();
        Assert.Equal(["heading", "paragraph", "list-item", "table-cell"], kinds);

        var paragraph = dict[1].GetProperty("detail");
        Assert.Equal(3, paragraph.GetProperty("span").GetProperty("startLine").GetInt32());
        Assert.Equal(
            "The crew will perform the check; the valve opens.",
            paragraph.GetProperty("sentence").GetProperty("text").GetString());
        Assert.Equal(2, paragraph.GetProperty("context").GetProperty("startLine").GetInt32());
        Assert.Equal(3, paragraph.GetProperty("context").GetProperty("lines").GetArrayLength());
        Assert.Equal(15, paragraph.GetProperty("span").GetProperty("startColumn").GetInt32());

        var structural = diagnostics.First(d => d.GetProperty("ruleCode").GetString() == "STE100-8.1");
        Assert.False(structural.TryGetProperty("detail", out _));
    }

    /// <summary>
    ///     Test that detailed output with zero context lines omits the context, and that default
    ///     text and JSON output of the same input are not affected by the detailed option.
    /// </summary>
    [Fact]
    public void Run_JsonDetailed_ZeroContextOmitsContext_DefaultFormatsHaveNoDetail()
    {
        // Arrange: a dictionary entry and one finding
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n  use-embedded: false\n  disallow:\n    perform:\n      - pos: verb\n        alternatives: [carry out]\n");
        WriteFile("doc.md", "# Title\n\nThe crew will perform the check.\n");

        // Act: run detailed with zero context, plain JSON, and text
        var (_, detailed) = RunLinter("doc.md", "--format", "json-detailed", "--context-lines", "0");
        var (_, json) = RunLinter("doc.md", "--format", "json");
        var (_, text) = RunLinter("doc.md", "--silent");

        // Assert: no context on the detailed finding; no schema or detail in the default JSON
        using var detailedDocument = System.Text.Json.JsonDocument.Parse(detailed);
        var detail = detailedDocument.RootElement.GetProperty("diagnostics")[0].GetProperty("detail");
        Assert.False(detail.TryGetProperty("context", out _));
        Assert.Equal(0, detailedDocument.RootElement.GetProperty("contextLines").GetInt32());
        Assert.DoesNotContain("\"schema\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"detail\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"detail\"", text, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an explicit --config pointing at a missing file reports an error rather than
    ///     throwing out of Run.
    /// </summary>
    [Fact]
    public void Run_MissingExplicitConfigFile_ReportsErrorWithoutThrowing()
    {
        // Arrange: (none additional — no config file created)
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create(["--config", "missing.yaml", "--silent"]);

            // Act: execute the operation being tested; this must not throw
            var exception = Record.Exception(() => Linter.Run(context));

            // Assert: verify expected behavior
            Assert.Null(exception);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that the procedure mode override glob in configuration is honored, flagging a
    ///     sentence that exceeds the 20-word procedure limit but not the 25-word descriptive limit.
    /// </summary>
    [Fact]
    public void Run_ProcedureModeOverride_AppliesStricterWordLimit()
    {
        // Arrange: a 22-word sentence, under a procedure-mode override for the "procedures" folder
        Directory.CreateDirectory(Path.Combine(_tempDirectory.FullName, "procedures"));
        var sentence = string.Join(' ', Enumerable.Repeat("word", 22)) + ".";
        File.WriteAllText(Path.Combine(_tempDirectory.FullName, "procedures", "step.md"), $"# Title\n\n{sentence}\n");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            "default-mode: descriptive\nprofiles:\n  - glob: \"procedures/**/*.md\"\n    mode: procedure\n");

        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["procedures/step.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the word-limit rule fired because procedure mode (20-word limit) applied
            var output = outWriter.ToString();
            Assert.Contains("STE100-4.1", output);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a profile's dictionary allow-list delta permits a term for files matching its
    ///     glob (a requirements-documents profile allowing "shall"), while the same term is still
    ///     flagged for a file outside that profile - proving the allowance is scoped to the profile,
    ///     not applied globally.
    /// </summary>
    [Fact]
    public void Run_ProfileDictionaryAllowList_PermitsTermOnlyWithinProfileGlob()
    {
        // Arrange: a project-wide disallowed "shall" term, allowed only under docs/requirements/
        Directory.CreateDirectory(Path.Combine(_tempDirectory.FullName, "requirements"));
        Directory.CreateDirectory(Path.Combine(_tempDirectory.FullName, "docs"));
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, "requirements", "spec.md"),
            "# Title\n\nThe system shall report every error.\n");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, "docs", "overview.md"),
            "# Title\n\nThe system shall not be used here.\n");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            """
            dictionary:
              disallow:
                shall:
                  - pos: verb
                    alternatives: [will]
            profiles:
              - glob: "requirements/**/*.md"
                dictionary:
                  allow: [shall]
            """);

        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["requirements/spec.md", "docs/overview.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: "shall" is not flagged in the requirements profile, but is flagged elsewhere
            var output = outWriter.ToString();
            Assert.Contains("docs/overview.md", output);
            Assert.DoesNotContain("requirements/spec.md", output);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that <c>dictionary.enabled: false</c> disables the dictionary/vocabulary check
    ///     entirely, while structural/mechanical checks (here, the semicolon rule) still run.
    /// </summary>
    [Fact]
    public void Run_DictionaryDisabled_SuppressesDictionaryFindingsButKeepsStructuralChecks()
    {
        // Arrange: a file that violates both the embedded dictionary ("utilize") and the
        // structural semicolon rule, with the dictionary check disabled via configuration.
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, "doc.md"),
            "# Title\n\nPlease utilize the tool; then store it.\n");
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, ".ste100mark.yaml"),
            """
            dictionary:
              enabled: false
            """);

        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["doc.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the dictionary finding is suppressed, but the semicolon finding still fires
            var output = outWriter.ToString();
            Assert.DoesNotContain("STE100-DICT", output, StringComparison.Ordinal);
            Assert.Contains("STE100-8.1", output, StringComparison.Ordinal);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a leading YAML front matter block is excluded from linting, so a disallowed
    ///     dictionary term appearing only in front matter metadata (for example an <c>author</c>
    ///     field) is never flagged, while the same term appearing in the document body still is.
    /// </summary>
    [Fact]
    public void Run_FrontMatter_ExcludedFromDictionaryCheck()
    {
        // Arrange: front matter metadata containing "utilize", and a body sentence also using it
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, "doc.md"),
            "---\ntitle: How to utilize the tool\n---\n\n# Title\n\nPlease utilize the tool.\n");

        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["doc.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: exactly one STE100-DICT finding is reported, for the body occurrence only
            var output = outWriter.ToString();
            var occurrences = System.Text.RegularExpressions.Regex.Matches(output, "STE100-DICT").Count;
            Assert.Equal(1, occurrences);
            Assert.Contains(":7:", output, StringComparison.Ordinal);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that the dictionary check runs by default (<c>dictionary.enabled</c> defaults to
    ///     <see langword="true"/>) when no <c>dictionary:</c> section is present at all.
    /// </summary>
    [Fact]
    public void Run_NoDictionaryConfigSection_DictionaryCheckRunsByDefault()
    {
        // Arrange: a file violating the embedded dictionary, with no dictionary configuration
        File.WriteAllText(
            Path.Combine(_tempDirectory.FullName, "doc.md"),
            "# Title\n\nPlease utilize the tool.\n");

        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["doc.md"]);

            // Act: execute the operation being tested
            Linter.Run(context);

            // Assert: the dictionary finding still fires
            var output = outWriter.ToString();
            Assert.Contains("STE100-DICT", output, StringComparison.Ordinal);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that a glob written in capitals selects a file whose name is in lower case.
    /// </summary>
    [Fact]
    public void Run_UppercaseGlobExtension_MatchesLowercaseFile()
    {
        // Arrange: one Markdown file with a lower-case name
        WriteFile("a.md", CleanMarkdown);

        // Act: select it with an upper-case extension
        var (exitCode, files) = ListCheckedFiles("**/*.MD");

        // Assert: the file was selected
        Assert.Equal(["a.md"], files);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that the question mark and the character classes are wildcards in a glob.
    /// </summary>
    [Theory]
    [InlineData("a?.md", "a1.md,a2.md,a3.md,ab.md")]
    [InlineData("a[12].md", "a1.md,a2.md")]
    [InlineData("a[1-2].md", "a1.md,a2.md")]
    [InlineData("a[!1].md", "a2.md,a3.md,ab.md")]
    public void Run_QuestionMarkAndCharacterClassGlobs_SelectMatchingFiles(string glob, string expected)
    {
        // Arrange: four files whose names differ in the second character
        foreach (var name in new[] { "a1.md", "a2.md", "a3.md", "ab.md", "abc.md" })
        {
            WriteFile(name, CleanMarkdown);
        }

        // Act: select files with the glob
        var (_, files) = ListCheckedFiles(glob);

        // Assert: only the files that match the wildcard were selected
        Assert.Equal(expected.Split(','), files);
    }

    /// <summary>
    ///     Test that a file name with square brackets is selected by a glob that writes the
    ///     opening bracket as a one-character class.
    /// </summary>
    [Fact]
    public void Run_BracketedFileNameWrittenAsClassEscape_SelectsLiteralName()
    {
        // Arrange: a file with brackets in its name, and a file the unescaped class would select
        WriteFile("file[1].md", CleanMarkdown);
        WriteFile("file1.md", CleanMarkdown);

        // Act: select the file with the escaped opening bracket
        var (_, files) = ListCheckedFiles("file[[]1].md");

        // Assert: only the file with brackets in its name was selected
        Assert.Equal(["file[1].md"], files);
    }

    /// <summary>
    ///     Test that a positional glob that starts with an exclamation mark removes the files it
    ///     matches from the files that the earlier globs selected.
    /// </summary>
    [Fact]
    public void Run_NegatedPositionalGlob_ExcludesMatchingFiles()
    {
        // Arrange: one file in a folder and one file at the top
        WriteFile("docs/a.md", CleanMarkdown);
        WriteFile("b.md", CleanMarkdown);

        // Act: select all files, then exclude the folder
        var (_, files) = ListCheckedFiles("**/*.md", "!docs/**");

        // Assert: only the file outside the folder was selected
        Assert.Equal(["b.md"], files);
    }

    /// <summary>
    ///     Test that globs apply in order, so that a later glob selects again a file that an
    ///     earlier negated glob excluded.
    /// </summary>
    [Fact]
    public void Run_NegatedPositionalGlobs_AreOrdered_LaterIncludeRestoresFile()
    {
        // Arrange: two files in a folder and one file at the top
        WriteFile("docs/drop.md", CleanMarkdown);
        WriteFile("docs/keep.md", CleanMarkdown);
        WriteFile("b.md", CleanMarkdown);

        // Act: select all files, exclude the folder, then select one file of the folder again
        var (_, files) = ListCheckedFiles("**/*.md", "!docs/**", "docs/keep.md");

        // Assert: the file that the last glob names is back in the selection
        Assert.Equal(["b.md", "docs/keep.md"], files);
    }

    /// <summary>
    ///     Test that each configured exclude pattern removes its files from the files that every
    ///     include pattern selected.
    /// </summary>
    [Fact]
    public void Run_ConfigExclude_RemovesFilesMatchedByEveryInclude()
    {
        // Arrange: two include patterns that both reach a file that the exclude pattern names
        WriteFile("a/keep.md", CleanMarkdown);
        WriteFile("a/skip.md", CleanMarkdown);
        WriteFile("b/skip.md", CleanMarkdown);
        WriteFile(".ste100mark.yaml", "include: [\"a/*.md\", \"b/*.md\"]\nexclude: [\"**/skip.md\"]\n");

        // Act: select the files with the configuration
        var (_, files) = ListCheckedFiles();

        // Assert: both files that the exclude pattern names are gone
        Assert.Equal(["a/keep.md"], files);
    }

    /// <summary>
    ///     Test that an include entry that starts with an exclamation mark is an ordered
    ///     exclusion in the configuration, and that a configured exclude pattern still wins.
    /// </summary>
    [Fact]
    public void Run_ConfigIncludeWithNegatedEntry_ExcludesMatchingFiles()
    {
        // Arrange: files in two folders, and a configuration with a negated include entry
        WriteFile("docs/a.md", CleanMarkdown);
        WriteFile("docs/b.md", CleanMarkdown);
        WriteFile("top.md", CleanMarkdown);
        WriteFile(".ste100mark.yaml", "include: [\"**/*.md\", \"!docs/a.md\"]\nexclude: [\"top.md\"]\n");

        // Act: select the files with the configuration
        var (_, files) = ListCheckedFiles();

        // Assert: the negated entry and the exclude pattern both removed their file
        Assert.Equal(["docs/b.md"], files);
    }

    /// <summary>
    ///     Test that a configured exclude pattern that starts with an exclamation mark is a
    ///     configuration error.
    /// </summary>
    [Fact]
    public void Run_ConfigExcludeStartingWithBang_ReportsConfigurationError()
    {
        // Arrange: a file and a configuration with a negated exclude entry
        WriteFile("a.md", CleanMarkdown);
        WriteFile(".ste100mark.yaml", "exclude: [\"!docs/**\"]\n");

        // Act: run the linter
        var (exitCode, output) = RunLinter();

        // Assert: the run failed and the message names the entry
        Assert.Equal(1, exitCode);
        Assert.Contains("The exclude pattern '!docs/**' starts with '!'", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a malformed glob is reported as an error that names the pattern, and that no
    ///     exception leaves the run.
    /// </summary>
    [Fact]
    public void Run_MalformedGlob_ReportsErrorAndFails()
    {
        // Arrange: a file, and a glob with a double star inside a name
        WriteFile("a.md", CleanMarkdown);

        // Act: run the linter with the malformed glob
        var (exitCode, output) = RunLinter("**x/*.md");

        // Assert: the run failed with an error that names the pattern
        Assert.Equal(1, exitCode);
        Assert.Contains("**x/*.md", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a wildcard selects files and folders whose names start with a dot.
    /// </summary>
    [Fact]
    public void Run_DotFilesAndDotFolders_AreMatchedByWildcards()
    {
        // Arrange: a dot file, a file in a dot folder, and an ordinary file
        WriteFile(".hidden.md", CleanMarkdown);
        WriteFile(".dot/d.md", CleanMarkdown);
        WriteFile("v.md", CleanMarkdown);

        // Act: select every Markdown file
        var (_, files) = ListCheckedFiles("**/*.md");

        // Assert: all three files were selected
        Assert.Equal([".dot/d.md", ".hidden.md", "v.md"], files);
    }

    /// <summary>
    ///     Test that a glob with a trailing slash selects no file, and that the folder wildcard
    ///     selects the files below the folder.
    /// </summary>
    [Fact]
    public void Run_TrailingSlashGlob_SelectsNoFiles_FolderStarStarSelectsFiles()
    {
        // Arrange: one file in a folder
        WriteFile("docs/a.md", CleanMarkdown);

        // Act: select with the trailing slash and with the folder wildcard
        var (_, trailingSlash) = ListCheckedFiles("docs/");
        var (_, folderWildcard) = ListCheckedFiles("docs/**");

        // Assert: only the folder wildcard selected the file
        Assert.Empty(trailingSlash);
        Assert.Equal(["docs/a.md"], folderWildcard);
    }

    /// <summary>
    ///     Test that a link to a folder inside the working directory is not entered by a wildcard,
    ///     so the files below it are listed only once, under their real folder.
    /// </summary>
    [Fact]
    public void Run_LinkedFolderBelowBase_IsNotEntered()
    {
        // Arrange: a folder with a file, and a link to that folder
        using var scratch = ScratchDirectory.Create("ste100mark-link-test-");
        scratch.WriteText("real/r.md", CleanMarkdown);
        CreateFolderLinkOrSkip(scratch, "link", "real");

        // Act: select every Markdown file from the folder that holds the link
        var (_, files) = ListCheckedFilesIn(scratch.Path, "**/*.md");

        // Assert: only the file under the real folder was selected
        Assert.Equal(["real/r.md"], files);
    }

    /// <summary>
    ///     Test that a link to a folder is entered when the glob names the link.
    /// </summary>
    [Fact]
    public void Run_LinkedFolderNamedInPattern_IsEntered()
    {
        // Arrange: a folder with a file, and a link to that folder
        using var scratch = ScratchDirectory.Create("ste100mark-link-test-");
        scratch.WriteText("real/r.md", CleanMarkdown);
        CreateFolderLinkOrSkip(scratch, "link", "real");

        // Act: select the files below the link by name
        var (_, files) = ListCheckedFilesIn(scratch.Path, "link/*.md");

        // Assert: the file below the link was selected
        Assert.Equal(["link/r.md"], files);
    }

    /// <summary>
    ///     Test that an absolute glob below a folder that does not exist selects no file and is not
    ///     an error, so the run ends with the exit code for an empty selection.
    /// </summary>
    [Fact]
    public void Run_AbsoluteGlobUnderMissingFolder_ReportsNoFilesMatched()
    {
        // Arrange: an absolute glob below a folder that does not exist
        var glob = Path.Combine(Directory.GetCurrentDirectory(), "missing", "**", "*.md");

        // Act: run the linter
        var (exitCode, _) = RunLinter(glob, "--silent");

        // Assert: the run ended with the exit code for an empty selection
        Assert.Equal(Context.NoFilesMatchedExitCode, exitCode);
    }

    /// <summary>
    ///     Test that a glob that starts with a slash is a configuration error on Windows, where it
    ///     is relative to the root of the current drive.
    /// </summary>
    [Fact]
    public void Run_RootRelativeGlob_ReportsConfigurationError()
    {
        // Arrange: a root-relative glob
        Assert.SkipUnless(OperatingSystem.IsWindows(), "A leading slash is a root-relative path on Windows only.");

        // Act: run the linter
        var (exitCode, output) = RunLinter("/docs/*.md");

        // Assert: the run failed with an error that names the pattern
        Assert.Equal(1, exitCode);
        Assert.Contains("/docs/*.md", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a glob on a network share that cannot be reached is reported as an error and
    ///     not as an empty selection.
    /// </summary>
    [Fact]
    public void Run_UncGlobUnreachableHost_ReportsError()
    {
        // Arrange: a glob on a host that does not exist
        Assert.SkipUnless(OperatingSystem.IsWindows(), "UNC paths are a Windows concept.");

        // Act: run the linter
        var (exitCode, output) = RunLinter(@"\\ste100mark-no-such-host\share\**\*.md");

        // Assert: the run failed with an error that names the host
        Assert.Equal(1, exitCode);
        Assert.Contains("ste100mark-no-such-host", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the selected files are in ordinal order of their relative path with forward
    ///     slashes, whatever the operating system.
    /// </summary>
    [Fact]
    public void Run_ResultOrder_IsOrdinalOnRelativePath()
    {
        // Arrange: names that sort differently with a backslash than with a forward slash
        WriteFile("a.md", CleanMarkdown);
        WriteFile("a/b.md", CleanMarkdown);
        WriteFile("a0.md", CleanMarkdown);
        WriteFile("B.md", CleanMarkdown);

        // Act: select every Markdown file
        var (_, files) = ListCheckedFiles("**/*.md");

        // Assert: the order is ordinal on the forward-slash relative path
        Assert.Equal(["B.md", "a.md", "a/b.md", "a0.md"], files);
    }

    /// <summary>
    ///     Markdown text without any finding.
    /// </summary>
    private const string CleanMarkdown = "# Title\n\nOpen the panel.\n";

    /// <summary>
    ///     Runs the linter in the working directory with the JSON report and returns the exit code
    ///     and the relative paths of the checked files in the reported order. An empty selection
    ///     is allowed.
    /// </summary>
    private static (int ExitCode, List<string> Files) ListCheckedFiles(params string[] args)
    {
        var (exitCode, output) = RunLinter([.. args, "--format", "json", "--allow-empty"]);
        using var document = System.Text.Json.JsonDocument.Parse(output);
        var files = document.RootElement.GetProperty("files").EnumerateArray()
            .Select(f => f.GetProperty("path").GetString()!)
            .ToList();
        return (exitCode, files);
    }

    /// <summary>
    ///     Runs <see cref="ListCheckedFiles"/> with <paramref name="directory"/> as the working
    ///     directory, and restores the working directory of the test before it returns.
    /// </summary>
    private (int ExitCode, List<string> Files) ListCheckedFilesIn(string directory, params string[] args)
    {
        Directory.SetCurrentDirectory(directory);
        try
        {
            return ListCheckedFiles(args);
        }
        finally
        {
            Directory.SetCurrentDirectory(_tempDirectory.FullName);
        }
    }

    /// <summary>
    ///     Creates a link to a folder in <paramref name="scratch"/>, or skips the test when the
    ///     platform or the account cannot create one: a junction on Windows and a symbolic link
    ///     elsewhere.
    /// </summary>
    private static void CreateFolderLinkOrSkip(ScratchDirectory scratch, string link, string target)
    {
        var kind = OperatingSystem.IsWindows() ? LinkKind.Junction : LinkKind.SymbolicLinkFolder;
        var canCreate = scratch.CanCreateLink(kind, out var reason);
        Assert.SkipUnless(canCreate, reason);
        var created = scratch.TryCreateLink(kind, link, target, out _, out var failure);
        Assert.SkipUnless(created, failure);
    }

    /// <summary>
    ///     Runs the linter with the given arguments and returns the exit code and the combined output.
    /// </summary>
    private static (int ExitCode, string Output) RunLinter(params string[] args)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var writer = new StringWriter();
            Console.SetOut(writer);
            Console.SetError(writer);
            using var context = Context.Create(args);
            Linter.Run(context);
            return (context.ExitCode, writer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Writes a file under the temporary working directory.
    /// </summary>
    private void WriteFile(string relative, string content)
    {
        var path = Path.Combine(_tempDirectory.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    /// <summary>
    ///     Configuration whose dictionary has a two-sense "process" entry (verb and adjective
    ///     only), so a noun use is legal only when the tagger confidently says noun.
    /// </summary>
    private const string ProcessDictionary =
        "  use-embedded: false\n  disallow:\n    process:\n      - pos: verb\n        alternatives: [do]\n      - pos: adjective\n        alternatives: [automatic]\n";

    /// <summary>
    ///     Test that a sentence with an ambiguous dictionary word is reported without a glossary.
    /// </summary>
    [Fact]
    public void Run_NoGlossary_AmbiguousTermIsReported()
    {
        // Arrange
        WriteFile(".ste100mark.yaml", "dictionary:\n" + ProcessDictionary);
        WriteFile("doc.md", "# Title\n\nProcess control is easy.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.Contains("STE100-DICT", output);
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test that a glossary term changes the tag decision so the dictionary finding disappears.
    /// </summary>
    [Fact]
    public void Run_GlossaryChangesSenseDecision_ReportsConfidentSense()
    {
        // Arrange: the glossary names "process control" as a noun term
        WriteFile(".ste100mark.yaml", "dictionary:\n" + ProcessDictionary + "  glossary:\n    Process Control: A control loop.\n");
        WriteFile("doc.md", "# Title\n\nProcess control is easy.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert: the noun tag from the glossary rules out both senses
        Assert.DoesNotContain("STE100-DICT", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that a glossary term itself is not flagged.
    /// </summary>
    [Fact]
    public void Run_GlossaryTerm_IsNotFlagged()
    {
        // Arrange: the glossary file approves the term "Zorbix Mode"; nothing in the document may be flagged
        WriteFile("glossary/terms.yaml", "Zorbix Mode: A made-up mode.\n");
        WriteFile(".ste100mark.yaml", "dictionary:\n  use-embedded: false\n  glossary-file: glossary/*.yaml\n");
        WriteFile("doc.md", "# Title\n\nOpen the Zorbix Mode panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.DoesNotContain("STE100-DICT", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that a deprecated term is reported with the replacement.
    /// </summary>
    [Fact]
    public void Run_DeprecatedTerm_ReportsUseReplacement()
    {
        // Arrange
        WriteFile("deprecated.yaml", "Product A:\n  use: Product B\n  where: Old pages\n");
        WriteFile(".ste100mark.yaml", "dictionary:\n  use-embedded: false\n  deprecated-file: deprecated.yaml\n");
        WriteFile("doc.md", "# Title\n\nOpen Product A now.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.Contains("STE100-DICT", output);
        Assert.Contains("use 'Product B' instead", output);
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test that a missing glossary file is reported as an error with a failing exit code.
    /// </summary>
    [Fact]
    public void Run_GlossaryFileMissing_ReportsErrorAndFails()
    {
        // Arrange
        WriteFile(".ste100mark.yaml", "dictionary:\n  glossary-file: missing.yaml\n");
        WriteFile("doc.md", "# Title\n\nOpen the panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.Contains("missing.yaml", output);
        Assert.Contains("not found", output);
        Assert.NotEqual(0, exitCode);
    }

    /// <summary>
    ///     Test that word-form matching flags an inflected spelling by default and not when
    ///     dictionary.match-word-forms is false.
    /// </summary>
    [Fact]
    public void Run_MatchWordFormsSwitch_ControlsInflectedMatches()
    {
        // Arrange: a verb entry and a document using an inflected form
        const string entry = "  use-embedded: false\n  disallow:\n    perform:\n      - pos: verb\n        alternatives: [start]\n";
        WriteFile("doc.md", "# Title\n\nThe crew performed the task.\n");
        WriteFile(".ste100mark.yaml", "dictionary:\n" + entry);

        // Act: default configuration
        var (defaultExit, defaultOutput) = RunLinter("doc.md");
        WriteFile(".ste100mark.yaml", "dictionary:\n" + entry + "  match-word-forms: false\n");
        var (offExit, offOutput) = RunLinter("doc.md");

        // Assert: flagged by default, silent when the switch is off
        Assert.Contains("a form of 'perform'", defaultOutput);
        Assert.Equal(1, defaultExit);
        Assert.DoesNotContain("STE100-DICT", offOutput);
        Assert.Equal(0, offExit);
    }

    /// <summary>
    ///     Test that a glossary-approved variant that equals an inflected spelling wins over the
    ///     generated form.
    /// </summary>
    [Fact]
    public void Run_GlossaryVariantEqualsInflectedSpelling_NotFlagged()
    {
        // Arrange: the glossary approves "performed" as a variant of a defined term
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n  use-embedded: false\n  disallow:\n    perform:\n      - pos: verb\n        alternatives: [start]\n" +
            "  glossary:\n    Performing:\n      definition: A timed run.\n      variants: [performed]\n");
        WriteFile("doc.md", "# Title\n\nThe crew performed the task.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert: the approved spelling is not flagged
        Assert.DoesNotContain("a form of 'perform'", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that a glossary term that is also a dictionary key reports an error naming the term.
    /// </summary>
    [Fact]
    public void Run_GlossaryConflictsWithDictionaryKey_ReportsErrorNamingTerm()
    {
        // Arrange: "utilize" is an embedded dictionary entry
        WriteFile(".ste100mark.yaml", "dictionary:\n  glossary:\n    utilize: A made-up meaning.\n");
        WriteFile("doc.md", "# Title\n\nOpen the panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.Contains("'utilize'", output);
        Assert.Contains("dictionary entry", output);
        Assert.NotEqual(0, exitCode);
    }

    /// <summary>
    ///     Test that a bad glossary path is not diagnosed when the dictionary check is disabled.
    /// </summary>
    [Fact]
    public void Run_DictionaryDisabled_DoesNotLoadGlossary()
    {
        // Arrange
        WriteFile(".ste100mark.yaml", "dictionary:\n  enabled: false\n  glossary-file: missing.yaml\n");
        WriteFile("doc.md", "# Title\n\nOpen the panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.DoesNotContain("missing.yaml", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>Dictionary that disallows the generic word "test" (any role).</summary>
    private const string TestWordDictionary =
        "  use-embedded: false\n  disallow:\n    test:\n      - pos: any\n        alternatives: [check]\n";

    /// <summary>
    ///     Test that a dictionary word inside an approved multi-word glossary term is not reported.
    /// </summary>
    [Fact]
    public void Run_GlossaryTermContainsDisallowedWord_NotFlaggedInsideTerm()
    {
        // Arrange
        WriteFile(".ste100mark.yaml", "dictionary:\n" + TestWordDictionary + "  glossary:\n    Test Mode: A made-up mode.\n");
        WriteFile("doc.md", "# Title\n\nOpen the Test Mode panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.DoesNotContain("STE100-DICT", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that the same word outside the approved term is still reported.
    /// </summary>
    [Fact]
    public void Run_GlossaryTermContainsDisallowedWord_StillFlaggedElsewhere()
    {
        // Arrange
        WriteFile(".ste100mark.yaml", "dictionary:\n" + TestWordDictionary + "  glossary:\n    Test Mode: A made-up mode.\n");
        WriteFile("doc.md", "# Title\n\nOpen the Test Mode panel and do a test now.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.Single(Regex.Matches(output, "STE100-DICT"));
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test that a glossary variant is also an implicit allowed phrase.
    /// </summary>
    [Fact]
    public void Run_GlossaryVariantContainsDisallowedWord_NotFlagged()
    {
        // Arrange
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n" + TestWordDictionary +
            "  glossary:\n    Zorbix Mode:\n      definition: A made-up mode.\n      variants: [Test Mode]\n");
        WriteFile("doc.md", "# Title\n\nOpen the Test Mode panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.DoesNotContain("STE100-DICT", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that a term with visible false still suppresses a contained dictionary word.
    /// </summary>
    [Fact]
    public void Run_GlossaryVisibleFalseTerm_SuppressesContainedWord()
    {
        // Arrange
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n" + TestWordDictionary +
            "  glossary:\n    Test Mode:\n      definition: A made-up mode.\n      visible: false\n");
        WriteFile("doc.md", "# Title\n\nOpen the Test Mode panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.DoesNotContain("STE100-DICT", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that the implicit allowance is case-insensitive.
    /// </summary>
    [Fact]
    public void Run_GlossaryTermDifferentCasing_SuppressesContainedWord()
    {
        // Arrange
        WriteFile(".ste100mark.yaml", "dictionary:\n" + TestWordDictionary + "  glossary:\n    Test Mode: A made-up mode.\n");
        WriteFile("doc.md", "# Title\n\nOpen the TEST MODE panel, then the test mode panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.DoesNotContain("STE100-DICT", output);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that a disallowed phrase only partly overlapping an approved term is still reported.
    /// </summary>
    [Fact]
    public void Run_GlossaryTermPartialOverlap_StillFlagged()
    {
        // Arrange
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n  use-embedded: false\n  disallow:\n    mode zorbix:\n      - pos: any\n        alternatives: [panel]\n" +
            "  glossary:\n    Test Mode: A made-up mode.\n");
        WriteFile("doc.md", "# Title\n\nOpen Test Mode Zorbix now.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.Contains("STE100-DICT", output);
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test that a longer deprecated term that contains an approved term is still reported.
    /// </summary>
    [Fact]
    public void Run_DeprecatedLongerTermContainingApprovedTerm_StillFlagged()
    {
        // Arrange
        WriteFile("deprecated.yaml", "Test Mode Old:\n  use: Test Mode\n");
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n  use-embedded: false\n  deprecated-file: deprecated.yaml\n  glossary:\n    Test Mode: A made-up mode.\n");
        WriteFile("doc.md", "# Title\n\nOpen Test Mode Old now.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.Contains("STE100-DICT", output);
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test that a deprecated term inside an approved term is not reported there, but is alone.
    /// </summary>
    [Fact]
    public void Run_DeprecatedFileEntryInsideApprovedTerm_NotFlagged()
    {
        // Arrange
        WriteFile("deprecated.yaml", "Product A:\n  use: Product B\n");
        WriteFile(
            ".ste100mark.yaml",
            "dictionary:\n  use-embedded: false\n  deprecated-file: deprecated.yaml\n  glossary:\n    Product A Console: A made-up console.\n");
        WriteFile("inside.md", "# Title\n\nOpen the Product A Console now.\n");
        WriteFile("alone.md", "# Title\n\nOpen Product A now.\n");

        // Act
        var (insideExit, insideOutput) = RunLinter("inside.md");
        var (aloneExit, aloneOutput) = RunLinter("alone.md");

        // Assert
        Assert.DoesNotContain("STE100-DICT", insideOutput);
        Assert.Equal(0, insideExit);
        Assert.Contains("STE100-DICT", aloneOutput);
        Assert.Equal(1, aloneExit);
    }

    /// <summary>
    ///     Test that explicit allow-in-phrase entries from different profiles are isolated per file,
    ///     and that files sharing the same set of sources all honor it.
    /// </summary>
    [Fact]
    public void Run_ProfileAllowInPhrase_IsolatedPerProfileAndSharedAcrossFiles()
    {
        // Arrange: global phrase plus one phrase per profile; every file uses all three phrases
        WriteFile(
            ".ste100mark.yaml",
            """
            dictionary:
              use-embedded: false
              disallow:
                test:
                  - pos: any
                    alternatives: [check]
              allow-in-phrase:
                - Acme Test
            profiles:
              - glob: "a/*.md"
                dictionary:
                  allow-in-phrase: [Zorbix Test]
              - glob: "b/*.md"
                dictionary:
                  allow-in-phrase: [Product A Test]
            """);
        const string body = "# Title\n\nUse Acme Test, Zorbix Test and Product A Test now.\n";
        WriteFile("a/one.md", body);
        WriteFile("a/two.md", body);
        WriteFile("b/one.md", body);
        WriteFile("c/one.md", body);

        // Act
        var (_, output) = RunLinter("a/one.md", "a/two.md", "b/one.md", "c/one.md");

        // Assert: each file reports exactly the occurrences its own phrase set does not cover
        var lines = output.Split('\n');
        Assert.Equal(1, lines.Count(l => l.Contains("a/one.md")));
        Assert.Equal(1, lines.Count(l => l.Contains("a/two.md")));
        Assert.Equal(1, lines.Count(l => l.Contains("b/one.md")));
        Assert.Equal(2, lines.Count(l => l.Contains("c/one.md")));
    }

    /// <summary>
    ///     Test that glossary phrases have no effect when the dictionary check is disabled.
    /// </summary>
    [Fact]
    public void Run_DictionaryDisabled_GlossaryPhrasesHaveNoEffect()
    {
        // Arrange
        WriteFile(".ste100mark.yaml", "dictionary:\n  enabled: false\n  glossary:\n    Test Mode: A made-up mode.\n");
        WriteFile("doc.md", "# Title\n\nOpen the Test Mode panel.\n");

        // Act
        var (exitCode, output) = RunLinter("doc.md");

        // Assert
        Assert.DoesNotContain("STE100-DICT", output);
        Assert.Equal(0, exitCode);
    }
}
