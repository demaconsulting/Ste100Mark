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
    private const string PerformDictionary = "perform:\n  - pos: verb\n    alternatives: [carry out]\n";
    private const string ZorbixGlossary = "Zorbix: A made-up term.\n";
    private const string OldThingDeprecated = "old thing:\n  use: new thing\n";
    private const string CleanDocument = "# Title\n\nOpen the panel.\n";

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
        Assert.Null(options.Scope);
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
    ///     Test that a contained scope in the options refuses a dictionary, glossary, or deprecated-terms file
    ///     that the configuration names by an absolute path or with <c>..</c> outside the roots, and that the
    ///     error names the path; without the scope the same file is read.
    /// </summary>
    /// <param name="kind">The kind of file: dictionary, glossary, or deprecated.</param>
    /// <param name="form">How the path is written: absolute or parent.</param>
    [Theory]
    [InlineData("dictionary", "absolute")]
    [InlineData("dictionary", "parent")]
    [InlineData("glossary", "absolute")]
    [InlineData("glossary", "parent")]
    [InlineData("deprecated", "absolute")]
    [InlineData("deprecated", "parent")]
    public void Linter_FromYaml_ContainedScopeFileOutsideRoots_ThrowsNamingPath(string kind, string form)
    {
        // Arrange: a file outside the only root, and a contained scope
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        var outside = scratch.WriteText("outside/x.yaml", ContentOf(kind));
        var path = form == "absolute" ? outside : "../outside/x.yaml";
        using var scope = Scope.Contained(root, [root]);

        // Act: create a linter with the scope, and one without
        var ex = Assert.Throws<LintConfigurationException>(
            () => Linter.FromYaml(YamlFor(kind, path), root, new LinterOptions { Scope = scope }));
        var trusted = Linter.FromYaml(YamlFor(kind, path), root);

        // Assert: the scope refused the path and named it; the default access read the file
        Assert.Contains(path, ex.Message, StringComparison.Ordinal);
        Assert.Contains("refused", ex.Message, StringComparison.Ordinal);
        Assert.NotNull(trusted);
    }

    /// <summary>
    ///     Test that a contained scope refuses a glob outside the roots for a glossary or deprecated-terms file,
    ///     written as an absolute path or with <c>..</c>.
    /// </summary>
    /// <param name="kind">The kind of file: glossary or deprecated.</param>
    /// <param name="form">How the glob is written: absolute or parent.</param>
    [Theory]
    [InlineData("glossary", "absolute")]
    [InlineData("glossary", "parent")]
    [InlineData("deprecated", "absolute")]
    [InlineData("deprecated", "parent")]
    public void Linter_FromYaml_ContainedScopeGlobOutsideRoots_ThrowsNamingFolder(string kind, string form)
    {
        // Arrange: a file outside the only root, and a glob that selects it
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        var outsideFile = scratch.WriteText("outside/x.yaml", ContentOf(kind));
        var glob = form == "absolute" ? Path.Combine(Path.GetDirectoryName(outsideFile)!, "*.yaml") : "../outside/*.yaml";
        using var scope = Scope.Contained(root, [root]);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(
            () => Linter.FromYaml(YamlFor(kind, glob), root, new LinterOptions { Scope = scope }));
        var trusted = Linter.FromYaml(YamlFor(kind, glob), root);

        // Assert: the refusal names the outside folder; the default access read the file
        Assert.Contains("outside", ex.Message, StringComparison.Ordinal);
        Assert.NotNull(trusted);
    }

    /// <summary>
    ///     Test that a contained scope refuses a dictionary, glossary, or deprecated-terms file that
    ///     the configuration names through a link to a folder outside the roots, in both contained modes.
    /// </summary>
    /// <param name="kind">The kind of file: dictionary, glossary, or deprecated.</param>
    /// <param name="mode">The link mode of the scope.</param>
    [Theory]
    [InlineData("dictionary", LinkMode.Within)]
    [InlineData("dictionary", LinkMode.Block)]
    [InlineData("glossary", LinkMode.Within)]
    [InlineData("glossary", LinkMode.Block)]
    [InlineData("deprecated", LinkMode.Within)]
    [InlineData("deprecated", LinkMode.Block)]
    public void Linter_FromYaml_ContainedScopeFileThroughFolderLink_ThrowsNamingPath(string kind, LinkMode mode)
    {
        // Arrange: a link inside the root to a folder outside it
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/x.yaml", ContentOf(kind));
        CreateLinkOrSkip(scratch, FolderLinkKind(), "root/lnk", "outside");
        using var scope = Scope.Contained(root, [root], mode);

        // Act: name the file through the link, as a literal path and as a glob
        var literal = Assert.Throws<LintConfigurationException>(
            () => Linter.FromYaml(YamlFor(kind, "lnk/x.yaml"), root, new LinterOptions { Scope = scope }));
        var trusted = Linter.FromYaml(YamlFor(kind, "lnk/x.yaml"), root);

        // Assert: the scope refused the path and named it; the default access followed the link
        Assert.Contains("lnk/x.yaml", literal.Message, StringComparison.Ordinal);
        Assert.NotNull(trusted);
        if (kind != "dictionary")
        {
            Assert.Throws<LintConfigurationException>(
                () => Linter.FromYaml(YamlFor(kind, "lnk/*.yaml"), root, new LinterOptions { Scope = scope }));
        }
    }

    /// <summary>
    ///     Test that a contained scope refuses a dictionary, glossary, or deprecated-terms file that is a hard link,
    ///     although it is inside the roots, because the content can belong to a file outside them.
    /// </summary>
    /// <param name="kind">The kind of file: dictionary, glossary, or deprecated.</param>
    [Theory]
    [InlineData("dictionary")]
    [InlineData("glossary")]
    [InlineData("deprecated")]
    public void Linter_FromYaml_ContainedScopeFileHardLinkedOutside_ThrowsNamingPath(string kind)
    {
        // Arrange: a second name inside the root for a file that is outside it
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/x.yaml", ContentOf(kind));
        CreateLinkOrSkip(scratch, LinkKind.HardLink, "root/hard.yaml", "outside/x.yaml");
        using var scope = Scope.Contained(root, [root]);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(
            () => Linter.FromYaml(YamlFor(kind, "hard.yaml"), root, new LinterOptions { Scope = scope }));
        var trusted = Linter.FromYaml(YamlFor(kind, "hard.yaml"), root);

        // Assert: the scope refused the path and named it; the default access read the file
        Assert.Contains("hard.yaml", ex.Message, StringComparison.Ordinal);
        Assert.NotNull(trusted);
    }

    /// <summary>
    ///     Test that a contained scope refuses a glossary or deprecated-terms file that is a hard link and that a glob
    ///     selects, in both contained modes, and that the refusal names the file.
    /// </summary>
    /// <param name="kind">The kind of file: glossary or deprecated.</param>
    /// <param name="mode">The link mode of the scope.</param>
    [Theory]
    [InlineData("glossary", LinkMode.Within)]
    [InlineData("glossary", LinkMode.Block)]
    [InlineData("deprecated", LinkMode.Within)]
    [InlineData("deprecated", LinkMode.Block)]
    public void Linter_FromYaml_ContainedScopeGlobSelectsHardLinkedFile_ThrowsNamingPath(string kind, LinkMode mode)
    {
        // Arrange: a second name inside the root for a file outside it, which the glob 'hard*.yaml' selects
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/x.yaml", ContentOf(kind));
        CreateLinkOrSkip(scratch, LinkKind.HardLink, "root/hard.yaml", "outside/x.yaml");
        using var scope = Scope.Contained(root, [root], mode);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(
            () => Linter.FromYaml(YamlFor(kind, "hard*.yaml"), root, new LinterOptions { Scope = scope }));
        var trusted = Linter.FromYaml(YamlFor(kind, "hard*.yaml"), root);

        // Assert: the scope refused the selected file and named it; the default access read it
        Assert.Contains("hard.yaml", ex.Message, StringComparison.Ordinal);
        Assert.NotNull(trusted);
    }

    /// <summary>
    ///     Test that the configured include patterns are confined by the scope in the options: a pattern outside
    ///     the roots is refused, and the default access selects the file.
    /// </summary>
    /// <param name="form">How the pattern is written: absolute or parent.</param>
    [Theory]
    [InlineData("absolute")]
    [InlineData("parent")]
    public void Linter_LintConfiguredFiles_ContainedOptionsScopeIncludeOutside_ThrowsNamingFolder(string form)
    {
        // Arrange: a document outside the only root, and an include pattern that names it
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        var outsideDocument = scratch.WriteText("outside/doc.md", CleanDocument);
        var pattern = form == "absolute" ? outsideDocument : "../outside/doc.md";
        var yaml = $"include: ['{pattern}']\n";
        using var scope = Scope.Contained(root, [root]);
        var confined = Linter.FromYaml(yaml, root, new LinterOptions { Scope = scope });
        var trusted = Linter.FromYaml(yaml, root);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(
            () => confined.LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken));
        var result = trusted.LintConfiguredFiles(root, TestContext.Current.CancellationToken);

        // Assert: the refusal names the outside folder; the default access lints the file
        Assert.Contains("outside", ex.Message, StringComparison.Ordinal);
        Assert.Single(result.Files);
    }

    /// <summary>
    ///     Test that the configured include and exclude patterns are relative to the configuration folder when the
    ///     scope has another base folder, and that a contained scope still decides on the roots.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_ScopeBaseNotConfigDirectory_AnchorsPatternsAtConfigDirectory()
    {
        // Arrange: a configuration folder beside the base folder of the scope, with an include and an exclude
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var work = scratch.CreateFolder("work");
        var config = scratch.CreateFolder("config");
        scratch.WriteText("config/docs/a.md", CleanDocument);
        scratch.WriteText("config/docs/skip.md", CleanDocument);
        scratch.WriteText("work/docs/other.md", CleanDocument);
        const string yaml = "include: ['docs/*.md']\nexclude: ['docs/skip.md']\n";
        using var trustedScope = Scope.Trusted(work);
        using var bothRoots = Scope.Contained(work, [work, config]);
        using var workOnly = Scope.Contained(work, [work]);

        // Act
        var trusted = Linter.FromYaml(yaml, config, new LinterOptions { Scope = trustedScope })
            .LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken);
        var allowed = Linter.FromYaml(yaml, config, new LinterOptions { Scope = bothRoots })
            .LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken);
        var viaScope = Linter.FromYaml(yaml, config)
            .LintConfiguredFiles(trustedScope, TestContext.Current.CancellationToken);
        var refused = Assert.Throws<LintConfigurationException>(
            () => Linter.FromYaml(yaml, config, new LinterOptions { Scope = workOnly })
                .LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken));

        // Assert: the file of the configuration folder is selected, not the one of the base folder; a root decides
        Assert.Equal(["../config/docs/a.md"], trusted.Files);
        Assert.Equal(["../config/docs/a.md"], allowed.Files);
        Assert.Equal(["../config/docs/a.md"], viaScope.Files);
        Assert.Contains("config", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a base directory that the caller names wins over the configuration folder for the patterns,
    ///     as it did before.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_NoScopeInOptions_AnchorsPatternsAtBaseDirectory()
    {
        // Arrange: a configuration folder with one document and a base folder with another
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var work = scratch.CreateFolder("work");
        var config = scratch.CreateFolder("config");
        scratch.WriteText("config/docs/a.md", CleanDocument);
        scratch.WriteText("work/docs/b.md", CleanDocument);
        var linter = Linter.FromYaml("include: ['docs/*.md']\n", config);

        // Act
        var result = linter.LintConfiguredFiles(work, TestContext.Current.CancellationToken);

        // Assert: the named base folder anchors the pattern
        Assert.Equal(["docs/b.md"], result.Files);
    }

    /// <summary>
    ///     Test that a base directory that names the base folder of the scope in the options anchors the patterns,
    ///     and that the configuration folder anchors them only when no base directory is given.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_BaseDirectoryEqualToScopeBase_AnchorsPatternsAtBaseDirectory()
    {
        // Arrange: a configuration folder and the base folder of the scope, each with its own document
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var work = scratch.CreateFolder("work");
        var config = scratch.CreateFolder("config");
        scratch.WriteText("config/docs/a.md", CleanDocument);
        scratch.WriteText("work/docs/b.md", CleanDocument);
        using var scope = Scope.Contained(work, [work, config]);
        var linter = Linter.FromYaml("include: ['docs/*.md']\n", config, new LinterOptions { Scope = scope });

        // Act
        var withBase = linter.LintConfiguredFiles(work, TestContext.Current.CancellationToken);
        var withoutBase = linter.LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the base that the caller gave wins; without one the configuration folder anchors
        Assert.Equal(["docs/b.md"], withBase.Files);
        Assert.Equal(["../config/docs/a.md"], withoutBase.Files);
    }

    /// <summary>
    ///     Test that a base directory other than the base folder of the scope in the options is an error, and that
    ///     the scope-less linter anchors at the base directory whatever the configuration folder is.
    /// </summary>
    [Fact]
    public void Linter_LintConfiguredFiles_BaseDirectoryDifferentFromScopeBase_ThrowsOnlyWithScopeInOptions()
    {
        // Arrange: three folders, each with a document
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var work = scratch.CreateFolder("work");
        var config = scratch.CreateFolder("config");
        var other = scratch.CreateFolder("other");
        scratch.WriteText("config/docs/a.md", CleanDocument);
        scratch.WriteText("work/docs/b.md", CleanDocument);
        scratch.WriteText("other/docs/c.md", CleanDocument);
        using var scope = Scope.Contained(work, [work, config, other]);
        var scoped = Linter.FromYaml("include: ['docs/*.md']\n", config, new LinterOptions { Scope = scope });
        var plain = Linter.FromYaml("include: ['docs/*.md']\n", config);

        // Act
        var ex = Assert.Throws<ArgumentException>(
            () => scoped.LintConfiguredFiles(other, TestContext.Current.CancellationToken));
        var result = plain.LintConfiguredFiles(other, TestContext.Current.CancellationToken);

        // Assert: the scope in the options fixes the base; without it the named base anchors the patterns
        Assert.Equal("baseDirectory", ex.ParamName);
        Assert.Equal(["docs/c.md"], result.Files);
    }

    /// <summary>
    ///     Test that the configured include patterns are refused when they select files through a link to a folder
    ///     outside the roots, and when they select a hard-linked document.
    /// </summary>
    /// <param name="mode">The link mode of the scope.</param>
    [Theory]
    [InlineData(LinkMode.Within)]
    [InlineData(LinkMode.Block)]
    public void Linter_LintConfiguredFiles_ContainedOptionsScopeIncludeThroughLinks_Throws(LinkMode mode)
    {
        // Arrange: a folder link and a hard link inside the root, both to content outside it
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/doc.md", CleanDocument);
        CreateLinkOrSkip(scratch, FolderLinkKind(), "root/lnk", "outside");
        CreateLinkOrSkip(scratch, LinkKind.HardLink, "root/hard.md", "outside/doc.md");
        using var scope = Scope.Contained(root, [root], mode);
        var options = new LinterOptions { Scope = scope };

        // Act
        var byLink = Linter.FromYaml("include: ['lnk/*.md']\n", root, options);
        var byHardLink = Linter.FromYaml("include: ['hard.md']\n", root, options);

        // Assert: both runs are refused
        Assert.Throws<LintConfigurationException>(
            () => byLink.LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken));
        Assert.Throws<LintConfigurationException>(
            () => byHardLink.LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Test that the discovery of the configuration file goes through the scope in the options: a folder
    ///     outside the roots is refused, a hard-linked configuration file is refused, and a file inside is loaded.
    /// </summary>
    [Fact]
    public void Linter_FromDirectory_ContainedScope_ConfinesDiscoveryAndLoad()
    {
        // Arrange: a root with a configuration file of its own, a folder outside it, and a hard-linked configuration
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        var other = scratch.CreateFolder("other");
        var outside = scratch.CreateFolder("outside");
        scratch.WriteText("root/.ste100mark.yaml", "dictionary:\n  use-embedded: false\n  file: dict.yaml\n");
        scratch.WriteText("root/dict.yaml", PerformDictionary);
        scratch.WriteText("outside/.ste100mark.yaml", "rules:\n  max-words-procedure: 18\n");
        scratch.WriteText("other/real.yaml", "rules:\n  max-words-procedure: 18\n");
        using var scope = Scope.Contained(root, [root]);
        var options = new LinterOptions { Scope = scope };

        // Act
        var inside = Linter.FromDirectory(root, options);
        var folderOutside = Assert.Throws<LintConfigurationException>(() => Linter.FromDirectory(outside, options));
        var fileOutside = Assert.Throws<LintConfigurationException>(
            () => Linter.FromConfigFile(Path.Combine(other, "real.yaml"), options));
        var trusted = Linter.FromDirectory(outside);

        // Assert: the file inside was discovered and its dictionary read; the others were refused
        Assert.Contains(inside.Lint("We perform the check.").Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
        Assert.Contains("outside", folderOutside.Message, StringComparison.Ordinal);
        Assert.Contains("real.yaml", fileOutside.Message, StringComparison.Ordinal);
        Assert.NotNull(trusted);
    }

    /// <summary>
    ///     Test that a hard-linked configuration file is refused by a contained scope.
    /// </summary>
    [Fact]
    public void Linter_FromDirectory_ContainedScopeConfigHardLinked_Throws()
    {
        // Arrange: a configuration file inside the root that is a second name for a file outside it
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/config.yaml", "rules:\n  max-words-procedure: 18\n");
        CreateLinkOrSkip(scratch, LinkKind.HardLink, "root/.ste100mark.yaml", "outside/config.yaml");
        using var scope = Scope.Contained(root, [root]);

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(
            () => Linter.FromDirectory(root, new LinterOptions { Scope = scope }));
        Assert.Contains(".ste100mark.yaml", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that every file that the configuration names is read when it is inside the roots of a contained
    ///     scope, in both contained modes, and that the documents are linted through the scope.
    /// </summary>
    /// <param name="mode">The link mode of the scope.</param>
    [Theory]
    [InlineData(LinkMode.Within)]
    [InlineData(LinkMode.Block)]
    public void Linter_FromYaml_ContainedScopeInside_LoadsAndLints(LinkMode mode)
    {
        // Arrange: a dictionary, a glossary, a deprecated-terms file, and a document, all inside the root
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("root/dict.yaml", PerformDictionary);
        scratch.WriteText("root/terms/terms.yaml", ZorbixGlossary);
        scratch.WriteText("root/dep.yaml", OldThingDeprecated);
        scratch.WriteText("root/docs/a.md", "# A\n\nWe perform the check on the old thing. Zorbix is fine.\n");
        using var scope = Scope.Contained(root, [root], mode);
        const string yaml = "include: ['docs/*.md']\ndictionary:\n  use-embedded: false\n  file: dict.yaml\n  glossary-file: 'terms/*.yaml'\n  deprecated-file: dep.yaml\n";

        // Act
        var linter = Linter.FromYaml(yaml, root, new LinterOptions { Scope = scope });
        var result = linter.LintConfiguredFiles(cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the document was read and all three files took part
        Assert.Equal(["docs/a.md"], result.Files);
        Assert.Contains(result.Diagnostics, d => d.Message.Contains("perform", StringComparison.Ordinal));
        Assert.Contains(result.Diagnostics, d => d.Message.Contains("old thing", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Diagnostics, d => d.Message.Contains("Zorbix", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that a trusted scope in the options gives the same report as no scope, and that with no scope a path
    ///     outside the configuration folder is still read: the default behavior is unchanged.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_TrustedOptionsScope_GivesSameReportAsNoScope()
    {
        // Arrange: a document with a BOM and findings, and a dictionary file outside the configuration folder
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        var outside = scratch.WriteText("outside/dict.yaml", PerformDictionary);
        File.WriteAllText(
            Path.Combine(root, "bom.md"),
            "# Title\r\n\r\nWe perform the check; close it.\r\n",
            new System.Text.UTF8Encoding(true));
        var yaml = $"dictionary:\n  use-embedded: false\n  file: '{outside}'\n";
        using var scope = Scope.Trusted(root);
        var withScope = Linter.FromYaml(yaml, root, new LinterOptions { Scope = scope });
        var withoutScope = Linter.FromYaml(yaml, root);

        // Act
        var scoped = withScope.LintFiles(["*.md"], cancellationToken: TestContext.Current.CancellationToken);
        var plain = withoutScope.LintFiles(["*.md"], root, TestContext.Current.CancellationToken);

        // Assert: the reports are identical and have both findings
        Assert.Equal(
            DiagnosticReporter.Format(plain, new ReportOptions { Format = OutputFormat.Json }),
            DiagnosticReporter.Format(scoped, new ReportOptions { Format = OutputFormat.Json }));
        Assert.Equal(2, scoped.Diagnostics.Count);
    }

    /// <summary>
    ///     Test that an explicit scope wins over the scope in the options, so a host can read the documents that it
    ///     names itself through a trusted scope, and that a base directory that differs from the base of the scope in
    ///     the options is refused.
    /// </summary>
    [Fact]
    public void Linter_LintFiles_ExplicitTrustedScope_OverridesContainedOptionsScope()
    {
        // Arrange: a linter with a contained scope, and a document outside the root
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        var outsideDocument = scratch.WriteText("outside/doc.md", CleanDocument);
        using var contained = Scope.Contained(root, [root]);
        var linter = new Linter(new LintConfig(), new LinterOptions { Scope = contained });
        using var trusted = Scope.Trusted(root);

        // Act / Assert: the options scope refuses the document; the explicit trusted scope reads it
        Assert.Throws<LintConfigurationException>(
            () => linter.LintFiles([outsideDocument], cancellationToken: TestContext.Current.CancellationToken));
        Assert.Single(linter.LintFiles(trusted, [outsideDocument], TestContext.Current.CancellationToken).Files);

        // Assert: a base directory must be null or the base of the scope in the options
        Assert.Throws<ArgumentException>(
            () => linter.LintFiles(["*.md"], scratch.Path, TestContext.Current.CancellationToken));
        Assert.Throws<ArgumentException>(
            () => linter.LintConfiguredFiles(scratch.Path, TestContext.Current.CancellationToken));
        Assert.Equal(
            LintOutcome.NoFilesMatched,
            linter.LintFiles(["*.md"], root, TestContext.Current.CancellationToken).Outcome);
    }

    /// <summary>
    ///     Test that a <c>${VAR}</c> reference in a glossary path is refused under a contained scope, naming the
    ///     variable, and is expanded by the default access.
    /// </summary>
    [Fact]
    public void Linter_FromYaml_ContainedScopeEnvironmentVariableInGlossaryPath_IsRefused()
    {
        // Arrange: a variable that names a folder with a glossary file inside the root
        const string variable = "STE100MARK_CONFINED_TEST_DIR";
        using var scratch = ScratchDirectory.Create("ste100mark-confined-test-");
        var root = scratch.CreateFolder("root");
        var terms = scratch.CreateFolder("root/terms");
        scratch.WriteText("root/terms/terms.yaml", ZorbixGlossary);
        const string yaml = "dictionary:\n  glossary-file: '${" + variable + "}/terms.yaml'\n";
        using var scope = Scope.Contained(root, [root]);
        var original = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, terms);
        try
        {
            // Act
            var ex = Assert.Throws<LintConfigurationException>(
                () => Linter.FromYaml(yaml, root, new LinterOptions { Scope = scope }));
            var trusted = Linter.FromYaml(yaml, root);

            // Assert: the refusal names the variable, and the default access expanded it
            Assert.Contains(variable, ex.Message, StringComparison.Ordinal);
            Assert.Contains("refused", ex.Message, StringComparison.Ordinal);
            Assert.NotNull(trusted);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
    }

    /// <summary>
    ///     Test that the linter keeps the scope instance of the options in its copy and does not dispose it.
    /// </summary>
    [Fact]
    public void Linter_Options_CopiesScope_ReferenceKept()
    {
        // Arrange
        using var scope = Scope.Trusted(_directory.FullName);

        // Act
        var linter = new Linter(new LintConfig(), new LinterOptions { Scope = scope });
        linter.LintFiles(["*.md"], cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the same instance, still usable
        Assert.Same(scope, linter.Options.Scope);
        Assert.False(scope.IsContained);
        Assert.Equal(_directory.FullName, scope.Resolve("."), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Returns the content of a valid file of a kind.
    /// </summary>
    private static string ContentOf(string kind) => kind switch
    {
        "dictionary" => PerformDictionary,
        "glossary" => ZorbixGlossary,
        _ => OldThingDeprecated
    };

    /// <summary>
    ///     Returns the configuration that names a file of a kind.
    /// </summary>
    private static string YamlFor(string kind, string path) => kind switch
    {
        "dictionary" => $"dictionary:\n  file: '{path}'\n",
        "glossary" => $"dictionary:\n  glossary-file: '{path}'\n",
        _ => $"dictionary:\n  deprecated-file: '{path}'\n"
    };

    /// <summary>
    ///     Returns the kind of link to a folder that the platform creates without a privilege.
    /// </summary>
    private static LinkKind FolderLinkKind() =>
        OperatingSystem.IsWindows() ? LinkKind.Junction : LinkKind.SymbolicLinkFolder;

    /// <summary>
    ///     Creates a link in <paramref name="scratch"/>, or skips the test when the platform or the account cannot.
    /// </summary>
    private static void CreateLinkOrSkip(ScratchDirectory scratch, LinkKind kind, string link, string target)
    {
        var canCreate = scratch.CanCreateLink(kind, out var reason);
        Assert.SkipUnless(canCreate, reason);
        var created = scratch.TryCreateLink(kind, link, target, out _, out var failure);
        Assert.SkipUnless(created, failure);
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
