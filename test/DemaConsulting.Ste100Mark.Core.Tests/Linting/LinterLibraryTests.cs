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

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

/// <summary>
///     Unit tests for the public Linter API: linting strings and files, options, the outcome,
///     cancellation, the documented exceptions, and reuse across threads.
/// </summary>
/// <remarks>
///     Every test names its base directory explicitly, so none of them depends on the process
///     working directory; the "Sequential" collection only keeps them away from the tests that change it.
/// </remarks>
[Collection("Sequential")]
public sealed class LinterLibraryTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("ste100mark-library-test-");

    /// <summary>
    ///     Removes the temporary directory.
    /// </summary>
    public void Dispose()
    {
        _directory.Delete(true);
    }

    /// <summary>
    ///     Test that a clean string passes with the default display path and no findings.
    /// </summary>
    [Fact]
    public void Linter_Lint_CleanString_ReturnsSuccessWithoutDiagnostics()
    {
        // Arrange: a default linter
        var linter = new Linter();

        // Act: lint a clean document
        var result = linter.Lint("# Title\n\nOpen the panel.\n");

        // Assert: success, one checked document under the default name
        Assert.Empty(result.Diagnostics);
        Assert.Equal(["document.md"], result.Files);
        Assert.Equal(LintOutcome.Success, result.Outcome);
        Assert.True(result.IsSuccess);
        Assert.False(result.NoFilesMatched);
    }

    /// <summary>
    ///     Test that findings in a string carry the rule code, severity, line, and display path.
    /// </summary>
    [Fact]
    public void Linter_Lint_StringWithViolations_ReportsRuleCodeSeverityLineAndDisplayPath()
    {
        // Arrange: a semicolon on line 3
        var linter = new Linter();

        // Act: lint with a display path that uses backslashes
        var result = linter.Lint("# Title\n\nOpen the panel; then close it.\n", @"docs\guide.md");

        // Assert: the finding is complete and the path is normalized
        var finding = Assert.Single(result.Diagnostics);
        Assert.Equal("docs/guide.md", finding.File);
        Assert.Equal(3, finding.Line);
        Assert.Equal(RuleCodes.NoSemicolons, finding.RuleCode);
        Assert.Equal(Severity.Error, finding.Severity);
        Assert.Equal(1, result.ErrorCount);
        Assert.Equal(LintOutcome.Failed, result.Outcome);
        Assert.Equal(["docs/guide.md"], result.Files);
    }

    /// <summary>
    ///     Test that the display path is matched against the profile globs of the configuration.
    /// </summary>
    [Fact]
    public void Linter_Lint_DisplayPathMatchingProfileGlob_AppliesProfileMode()
    {
        // Arrange: a procedure-mode profile for one folder, and a 23-word sentence
        var config = new LintConfig();
        config.Profiles.Add(new Profile { Glob = "procedures/**/*.md", Mode = LintMode.Procedure });
        var linter = new Linter(config);
        const string text = "# Title\n\nOpen the first panel and then remove the second cover from the main unit before you start the check on the left side.\n";

        // Act: lint the same text under two display paths
        var procedure = linter.Lint(text, "procedures/install.md");
        var descriptive = linter.Lint(text, "docs/install.md");

        // Assert: the 20-word procedure limit applies to the first only
        Assert.Contains(procedure.Diagnostics, d => d.RuleCode == RuleCodes.SentenceWordLimit);
        Assert.DoesNotContain(descriptive.Diagnostics, d => d.RuleCode == RuleCodes.SentenceWordLimit);
    }

    /// <summary>
    ///     Test that the argument contracts of Lint are enforced.
    /// </summary>
    [Fact]
    public void Linter_Lint_InvalidArguments_ThrowArgumentExceptions()
    {
        // Arrange: a default linter
        var linter = new Linter();

        // Act / Assert: null text and an empty display path are refused; an empty text is valid
        Assert.Throws<ArgumentNullException>(() => linter.Lint(null!));
        Assert.Throws<ArgumentException>(() => linter.Lint("text", " "));
        Assert.True(linter.Lint(string.Empty).IsSuccess);
    }

    /// <summary>
    ///     Test that linting a string and linting a file with the same content give the same report.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_FileWithSameContentAsString_GivesSameReportAsLint()
    {
        // Arrange: a document with a dictionary finding and a semicolon, in a file and in memory
        const string text = "# Title\n\nPlease utilize the tool; then stop.\n";
        File.WriteAllText(Path.Combine(_directory.FullName, "doc.md"), text);
        var linter = new Linter();

        // Act: lint both ways under the same display path
        var fromString = linter.Lint(text, "doc.md");
        var fromFile = linter.LintFiles(["doc.md"], _directory.FullName, TestContext.Current.CancellationToken);

        // Assert: the same findings, in the same report
        Assert.NotEmpty(fromString.Diagnostics);
        Assert.Equal(fromString.Files, fromFile.Files);
        Assert.Equal(DiagnosticReporter.Format(fromString), DiagnosticReporter.Format(fromFile));
        var json = new ReportOptions { Format = OutputFormat.Json };
        Assert.Equal(DiagnosticReporter.Format(fromString, json), DiagnosticReporter.Format(fromFile, json));
    }

    /// <summary>
    ///     Test that a glob is anchored at the base directory and that display paths are relative to it.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_GlobWithBaseDirectory_ChecksMatchingFilesWithRelativeDisplayPaths()
    {
        // Arrange: two files in a sub folder and one outside the glob
        WriteFile("docs/a.md", "# A\n\nOpen the panel.\n");
        WriteFile("docs/sub/b.md", "# B\n\nOpen the panel; close it.\n");
        WriteFile("other.md", "# C\n\nOpen the panel.\n");
        var linter = new Linter();

        // Act: lint the glob
        var result = linter.LintFiles(["docs/**/*.md"], _directory.FullName, TestContext.Current.CancellationToken);

        // Assert: the files in the glob, in order, with relative forward-slash paths
        Assert.Equal(["docs/a.md", "docs/sub/b.md"], result.Files);
        var finding = Assert.Single(result.Diagnostics);
        Assert.Equal("docs/sub/b.md", finding.File);
    }

    /// <summary>
    ///     Test that explicit file paths, negated patterns, and absolute paths select files.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_ExplicitPathsAndNegation_SelectFiles()
    {
        // Arrange: three files
        WriteFile("a.md", "# A\n\nOpen the panel.\n");
        WriteFile("b.md", "# B\n\nOpen the panel.\n");
        WriteFile("c.md", "# C\n\nOpen the panel.\n");
        var linter = new Linter();

        // Act: an explicit path, a glob with a negation, and an absolute path
        var explicitPath = linter.LintFiles(["b.md"], _directory.FullName, TestContext.Current.CancellationToken);
        var negated = linter.LintFiles(["*.md", "!b.md"], _directory.FullName, TestContext.Current.CancellationToken);
        var absolute = linter.LintFiles(
            [Path.Combine(_directory.FullName, "c.md")], _directory.FullName, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["b.md"], explicitPath.Files);
        Assert.Equal(["a.md", "c.md"], negated.Files);
        Assert.Equal(["c.md"], absolute.Files);
    }

    /// <summary>
    ///     Test that the configured include and exclude lists select files relative to the base directory.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_IncludeAndExclude_SelectFilesRelativeToBaseDirectory()
    {
        // Arrange: a configuration that includes a folder and excludes one file of it
        WriteFile("docs/a.md", "# A\n\nOpen the panel.\n");
        WriteFile("docs/skip.md", "# B\n\nOpen the panel; close it.\n");
        WriteFile("root.md", "# C\n\nOpen the panel.\n");
        var linter = Linter.FromYaml("include: [\"docs/**\"]\nexclude: [\"docs/skip.md\"]\n", _directory.FullName);

        // Act: lint the configured files
        var result = linter.LintConfiguredFiles(_directory.FullName, TestContext.Current.CancellationToken);
        Assert.Equal(["docs/a.md"], result.Files);
        Assert.True(result.IsSuccess);
    }

    /// <summary>
    ///     Test that an empty include list means every Markdown file below the base directory.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_EmptyIncludeList_ChecksAllMarkdownFiles()
    {
        // Arrange: Markdown files at two depths and a non-Markdown file
        WriteFile("a.md", "# A\n\nOpen the panel.\n");
        WriteFile("deep/b.md", "# B\n\nOpen the panel.\n");
        WriteFile("note.txt", "Open the panel; close it.\n");

        // Act: lint with the default configuration
        var result = new Linter().LintConfiguredFiles(_directory.FullName, TestContext.Current.CancellationToken);

        // Assert: both Markdown files and nothing else
        Assert.Equal(["a.md", "deep/b.md"], result.Files);
    }

    /// <summary>
    ///     Test that an exclude pattern that starts with an exclamation mark is rejected with the
    ///     documented exception.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_ExcludeStartingWithBang_ThrowsLintConfigurationException()
    {
        // Arrange: a configuration with an invalid exclude entry
        var config = new LintConfig { Exclude = ["!docs/**"] };
        var linter = new Linter(config);

        // Act / Assert: the error names the pattern
        var ex = Assert.Throws<LintConfigurationException>(
            () => linter.LintConfiguredFiles(_directory.FullName, TestContext.Current.CancellationToken));
        Assert.Contains("!docs/**", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a selection that matches no file fails unless an empty selection is allowed.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_NoMatchingFiles_ReportsNoFilesMatchedUnlessAllowed()
    {
        // Arrange: strict and lenient linters
        var failing = new Linter();
        var accepting = new Linter(new LintConfig(), new LinterOptions { AllowEmptySelection = true });

        // Act: select nothing
        var failed = failing.LintFiles(["nothing-*.md"], _directory.FullName, TestContext.Current.CancellationToken);
        var accepted = accepting.LintFiles(["nothing-*.md"], _directory.FullName, TestContext.Current.CancellationToken);

        // Assert: the outcome differs, the files list is empty in both
        Assert.True(failed.NoFilesMatched);
        Assert.Equal(LintOutcome.NoFilesMatched, failed.Outcome);
        Assert.Equal(2, (int)failed.Outcome);
        Assert.Empty(failed.Files);
        Assert.False(accepted.NoFilesMatched);
        Assert.Equal(LintOutcome.Success, accepted.Outcome);
    }

    /// <summary>
    ///     Test the outcome matrix: warnings pass unless strict, errors always fail.
    /// </summary>
    [Theory]
    [InlineData(false, "The report was written by the team.", 0, 1, LintOutcome.Success)]
    [InlineData(true, "The report was written by the team.", 0, 1, LintOutcome.Failed)]
    [InlineData(false, "Open the panel; then close it.", 1, 0, LintOutcome.Failed)]
    [InlineData(true, "Open the panel; then close it.", 1, 0, LintOutcome.Failed)]
    [InlineData(true, "Open the panel.", 0, 0, LintOutcome.Success)]
    public void Linter_Lint_StrictAndSeverity_GiveTheDocumentedOutcome(
        bool strict, string text, int errors, int warnings, LintOutcome expected)
    {
        // Arrange: a linter with the given strictness
        var linter = new Linter(new LintConfig(), new LinterOptions { Strict = strict });

        // Act: lint one sentence
        var result = linter.Lint("# Title\n\n" + text + "\n");

        // Assert: counts, outcome, and the unchanged severity of a promoted warning
        Assert.Equal(errors, result.ErrorCount);
        Assert.Equal(warnings, result.WarningCount);
        Assert.Equal(expected, result.Outcome);
        Assert.Equal(strict, result.Strict);
        Assert.Equal(warnings, result.Diagnostics.Count(d => d.Severity == Severity.Warn));
    }

    /// <summary>
    ///     Test that a pre-canceled token stops a file run with the documented exception.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a file and an already canceled token
        WriteFile("a.md", "# A\n\nOpen the panel.\n");
        using var source = new CancellationTokenSource();
        source.Cancel();
        var linter = new Linter();

        // Act / Assert: both file methods honor the token
        Assert.Throws<OperationCanceledException>(() => linter.LintFiles(["a.md"], _directory.FullName, source.Token));
        Assert.Throws<OperationCanceledException>(() => linter.LintConfiguredFiles(_directory.FullName, source.Token));
    }

    /// <summary>
    ///     Test that the argument contracts of the file methods are enforced.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_InvalidArguments_ThrowArgumentExceptions()
    {
        // Arrange: a default linter
        var linter = new Linter();

        // Act / Assert
        var token = TestContext.Current.CancellationToken;
        Assert.Throws<ArgumentNullException>(() => linter.LintFiles((IEnumerable<string>)null!, null, token));
        Assert.Throws<ArgumentException>(() => linter.LintFiles([], null, token));
        Assert.Throws<ArgumentException>(() => linter.LintFiles([" "], null, token));
        Assert.Throws<ArgumentNullException>(() => linter.LintFiles((Scope)null!, ["a.md"], token));
        Assert.Throws<ArgumentNullException>(() => linter.LintConfiguredFiles((Scope)null!, token));
    }

    /// <summary>
    ///     Test that a malformed pattern is reported with the documented exception.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_MalformedPattern_ThrowsLintConfigurationException()
    {
        // Arrange: a default linter and a pattern with a double star inside a name
        var linter = new Linter();

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(
            () => linter.LintFiles(["docs/**x/*.md"], _directory.FullName, TestContext.Current.CancellationToken));
        Assert.Contains("docs/**x/*.md", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a caller-supplied contained scope sandboxes the run: files inside are linted, a
    ///     pattern outside is refused with the documented exception.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_ContainedScope_LintsInsideAndRefusesOutside()
    {
        // Arrange: a file inside the contained folder and one outside it
        WriteFile("inside/a.md", "# A\n\nOpen the panel; close it.\n");
        WriteFile("outside/b.md", "# B\n\nOpen the panel.\n");
        var inside = Path.Combine(_directory.FullName, "inside");
        using var scope = Scope.Contained(inside, [inside]);
        var linter = new Linter();

        // Act: lint inside the scope
        var result = linter.LintFiles(scope, ["*.md"], TestContext.Current.CancellationToken);

        // Assert: the inside file was read through the scope; an outside path is refused
        Assert.Equal(["a.md"], result.Files);
        Assert.Single(result.Diagnostics);
        var outsidePath = Path.Combine(_directory.FullName, "outside", "b.md");
        Assert.Throws<LintConfigurationException>(
            () => linter.LintFiles(scope, [outsidePath], TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Test that a trusted scope supplied by the caller gives the same result as the default access.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_TrustedScope_GivesSameResultAsDefaultAccess()
    {
        // Arrange: a document with a BOM, CRLF line ends, and a finding
        File.WriteAllText(
            Path.Combine(_directory.FullName, "bom.md"),
            "# Title\r\n\r\nOpen the panel; close it.\r\n",
            new System.Text.UTF8Encoding(true));
        var linter = new Linter();
        using var scope = Scope.Trusted(_directory.FullName);

        // Act: lint with the default access and with a caller-supplied trusted scope
        var byDefault = linter.LintConfiguredFiles(_directory.FullName, TestContext.Current.CancellationToken);
        var byScope = linter.LintConfiguredFiles(scope, TestContext.Current.CancellationToken);

        // Assert: the reports are identical
        Assert.Equal(
            DiagnosticReporter.Format(byDefault, new ReportOptions { Format = OutputFormat.Json }),
            DiagnosticReporter.Format(byScope, new ReportOptions { Format = OutputFormat.Json }));
        Assert.Single(byScope.Diagnostics);
    }

    /// <summary>
    ///     Test that the detailed findings option fills the detail of dictionary findings and that the
    ///     context line count is validated and reported.
    /// </summary>
    [Fact]
    public void Linter_Lint_DetailedFindings_FillsDetailForDictionaryFindingsOnly()
    {
        // Arrange: a linter with detailed findings and one context line
        var options = new LinterOptions { DetailedFindings = true, ContextLines = 1 };
        var detailed = new Linter(new LintConfig(), options);
        var plain = new Linter();
        const string text = "# Title\n\nPlease utilize the tool; then stop.\n";

        // Act: lint with both
        var withDetail = detailed.Lint(text);
        var without = plain.Lint(text);

        // Assert: only the dictionary finding of the detailed run carries a detail
        Assert.All(without.Diagnostics, d => Assert.Null(d.Detail));
        var dictionary = Assert.Single(withDetail.Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
        Assert.NotNull(dictionary.Detail);
        Assert.Equal("utilize", dictionary.Detail.Match.Surface);
        Assert.Equal(1, withDetail.ContextLines);
        Assert.Null(withDetail.Diagnostics.Single(d => d.RuleCode == RuleCodes.NoSemicolons).Detail);
    }

    /// <summary>
    ///     Test that the context line count must be within its documented range.
    /// </summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void LinterOptions_ContextLines_OutOfRange_ThrowsArgumentOutOfRangeException(int value)
    {
        // Act / Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new LinterOptions { ContextLines = value });
    }

    /// <summary>
    ///     Test that the default option values match the documented defaults.
    /// </summary>
    [Fact]
    public void LinterOptions_Defaults_MatchDocumentedValues()
    {
        // Act
        var options = new LinterOptions();

        // Assert
        Assert.False(options.Strict);
        Assert.False(options.AllowEmptySelection);
        Assert.False(options.DetailedFindings);
        Assert.Null(options.ConfigDirectory);
        Assert.Equal(LinterOptions.DefaultContextLines, options.ContextLines);
        Assert.Equal(2, LinterOptions.DefaultContextLines);
        Assert.Equal(10, LinterOptions.MaxContextLines);
    }

    /// <summary>
    ///     Test that a linter keeps its own copy of the options.
    /// </summary>
    [Fact]
    public void Linter_Options_ReflectsEffectiveOptionsAndIsNotTheCallersInstance()
    {
        // Arrange: options with some values set
        var options = new LinterOptions { Strict = true, ContextLines = 4, ConfigDirectory = _directory.FullName };

        // Act
        var linter = new Linter(new LintConfig(), options);

        // Assert: equal values, a different object
        Assert.NotSame(options, linter.Options);
        Assert.True(linter.Options.Strict);
        Assert.Equal(4, linter.Options.ContextLines);
        Assert.Equal(_directory.FullName, linter.Options.ConfigDirectory);
    }

    /// <summary>
    ///     Test that a missing configuration file, malformed YAML, a missing dictionary file, a
    ///     glossary conflict, an invalid profile glob, and an undefined variable all raise the one
    ///     documented exception type, with the file where it is known.
    /// </summary>
    [Fact]
    public void Linter_Creation_ConfigurationProblems_ThrowLintConfigurationException()
    {
        // Arrange: the files for each problem
        var missing = Path.Combine(_directory.FullName, "missing.yaml");
        WriteFile("malformed.yaml", "rules: [broken: - here");
        WriteFile("words.yaml", "perform:\n  - pos: verb\n    alternatives: [carry out]\n");
        WriteFile("conflict.yaml", "dictionary:\n  use-embedded: false\n  file: words.yaml\n  glossary:\n    perform: A made-up meaning.\n");
        WriteFile("bad-glob.yaml", "profiles:\n  - glob: 'docs/**x/*.md'\n    mode: procedure\n");
        WriteFile("no-dictionary.yaml", "dictionary:\n  file: no-such-dictionary.yaml\n");
        WriteFile("envvar.yaml", "dictionary:\n  glossary-file: ${STE100MARK_LIBRARY_TEST_UNDEFINED}/terms.yaml\n");

        // Act / Assert: each is the documented type, and the file is reported where known
        var notFound = Assert.Throws<LintConfigurationException>(() => Linter.FromConfigFile(missing));
        Assert.Equal(missing, notFound.FilePath);
        var malformed = Assert.Throws<LintConfigurationException>(
            () => Linter.FromConfigFile(Path.Combine(_directory.FullName, "malformed.yaml")));
        Assert.NotNull(malformed.Line);
        var conflict = Assert.Throws<LintConfigurationException>(
            () => Linter.FromConfigFile(Path.Combine(_directory.FullName, "conflict.yaml")));
        Assert.Contains("perform", conflict.Message, StringComparison.Ordinal);
        var badGlob = Assert.Throws<LintConfigurationException>(
            () => Linter.FromConfigFile(Path.Combine(_directory.FullName, "bad-glob.yaml")));
        Assert.Contains("docs/**x/*.md", badGlob.Message, StringComparison.Ordinal);
        var noDictionary = Assert.Throws<LintConfigurationException>(
            () => Linter.FromConfigFile(Path.Combine(_directory.FullName, "no-dictionary.yaml")));
        Assert.EndsWith("no-such-dictionary.yaml", noDictionary.FilePath, StringComparison.Ordinal);
        var envVar = Assert.Throws<LintConfigurationException>(
            () => Linter.FromConfigFile(Path.Combine(_directory.FullName, "envvar.yaml")));
        Assert.Contains("STE100MARK_LIBRARY_TEST_UNDEFINED", envVar.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an invalid profile glob in a configuration built in code is reported when the
    ///     linter is created, not on first use.
    /// </summary>
    [Fact]
    public void Linter_Constructor_InvalidProfileGlobBuiltInCode_ThrowsAtCreation()
    {
        // Arrange: a profile with an empty glob
        var config = new LintConfig();
        config.Profiles.Add(new Profile { Mode = LintMode.Procedure });

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => new Linter(config));
        Assert.Contains("glob is missing or empty", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that one linter can be shared by many threads: concurrent runs over the same
    ///     documents give exactly the results of a sequential run. This checks behavior only.
    /// </summary>
    [Fact]
    public void Linter_Lint_SharedAcrossThreads_GivesSameResultsAsSequentialRun()
    {
        // Arrange: one linter with a glossary and a profile, and a set of documents
        var config = new LintConfig();
        config.Profiles.Add(new Profile { Glob = "procedures/**/*.md", Mode = LintMode.Procedure });
        config.Dictionary.AllowInPhrase.Add("trail mix");
        config.Dictionary.Glossary["Zorbix"] = new GlossaryEntry("A made-up term.");
        var linter = new Linter(config, new LinterOptions { DetailedFindings = true });
        var documents = Enumerable.Range(0, 12)
            .Select(i => (Path: i % 2 == 0 ? $"docs/doc{i}.md" : $"procedures/doc{i}.md",
                Text: $"# Title {i}\n\nPlease utilize the Zorbix tool {i}; then perform the check. The report was written by the team.\n" +
                      "Open the first panel and then remove the second cover from the main unit before you start.\n"))
            .ToList();
        var json = new ReportOptions { Format = OutputFormat.JsonDetailed };
        var expected = documents.Select(d => DiagnosticReporter.Format(linter.Lint(d.Text, d.Path), json)).ToList();

        // Act: lint every document many times from many threads
        var actual = new string[documents.Count * 8];
        Parallel.For(
            0,
            actual.Length,
            new ParallelOptions { MaxDegreeOfParallelism = 8 },
            index =>
            {
                var document = documents[index % documents.Count];
                actual[index] = DiagnosticReporter.Format(linter.Lint(document.Text, document.Path), json);
            });

        // Assert: every concurrent result equals the sequential one
        for (var index = 0; index < actual.Length; index++)
        {
            Assert.Equal(expected[index % documents.Count], actual[index]);
        }
    }

    /// <summary>
    ///     Test that concurrent file runs on one linter give the same results as a sequential run.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_SharedAcrossThreads_GivesSameResultsAsSequentialRun()
    {
        // Arrange: a folder of files and one shared linter
        for (var i = 0; i < 6; i++)
        {
            WriteFile($"docs/doc{i}.md", $"# Title {i}\n\nPlease utilize the tool {i}; then stop.\n");
        }

        var linter = new Linter();
        var token = TestContext.Current.CancellationToken;
        var expected = DiagnosticReporter.Format(linter.LintFiles(["docs/*.md"], _directory.FullName, token));

        // Act: run the same selection from several threads
        var results = new string[16];
        Parallel.For(
            0,
            results.Length,
            new ParallelOptions { MaxDegreeOfParallelism = 8 },
            index => results[index] = DiagnosticReporter.Format(linter.LintFiles(["docs/*.md"], _directory.FullName, token)));

        // Assert
        Assert.All(results, r => Assert.Equal(expected, r));
    }

    /// <summary>
    ///     Writes a file under the temporary directory.
    /// </summary>
    /// <param name="relative">Path relative to the temporary directory, with forward slashes.</param>
    /// <param name="content">File content.</param>
    private void WriteFile(string relative, string content)
    {
        var path = Path.Combine(_directory.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
