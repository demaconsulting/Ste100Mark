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
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Loading;
using DemaConsulting.Ste100Mark.Core.Help;
using DemaConsulting.Ste100Mark.Core.Linting;

// The system tests drive the library through a test host that behaves like the command-line host.
using Host = DemaConsulting.Ste100Mark.Core.Tests.Linting.LintRunHost;

namespace DemaConsulting.Ste100Mark.Core.Tests;

using PartOfSpeech = DemaConsulting.Ste100Mark.Core.Linting.PartOfSpeech;

/// <summary>
///     System tests for the Ste100MarkCore system: each test lints real Markdown files in an
///     isolated working directory through the library entry point, as a host application does,
///     and checks the reported findings, report formats, and exit status.
/// </summary>
/// <remarks>
///     Each test runs in a temporary directory made the current directory for the duration of
///     the test, because the library resolves file globs and the default configuration file
///     relative to <see cref="Directory.GetCurrentDirectory"/>. The "Sequential" collection keeps
///     the tests from sharing that process-wide state.
/// </remarks>
[Collection("Sequential")]
public sealed class Ste100MarkCoreTests : IDisposable
{
    /// <summary>
    ///     A configuration whose only dictionary entry disallows the verb "perform".
    /// </summary>
    private const string PerformDictionaryConfig =
        "dictionary:\n  use-embedded: false\n  disallow:\n    perform:\n      - pos: verb\n        alternatives: [carry out]\n";

    private readonly string _originalDirectory;
    private readonly DirectoryInfo _tempDirectory;

    /// <summary>
    ///     Creates an isolated temporary working directory and makes it current for the test.
    /// </summary>
    public Ste100MarkCoreTests()
    {
        _originalDirectory = Directory.GetCurrentDirectory();
        _tempDirectory = Directory.CreateTempSubdirectory("ste100mark-core-system-test-");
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
    ///     Test that a file with a semicolon and a contraction is reported with the rule code,
    ///     the error severity, and the source line of each violation.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_StructuralRules_FileWithViolations_ReportsRuleCodesAndLines()
    {
        // Arrange: a semicolon on line 3 and a contraction on line 5
        WriteFile("doc.md", "# Title\n\nOpen the panel; then close it.\n\nWe can't wait.\n");

        // Act: lint the file with the JSON report
        var (_, output) = RunLinter("doc.md", "--format", "json");

        // Assert: both findings are reported with their rule code, severity, and line
        using var document = JsonDocument.Parse(output);
        var findings = document.RootElement.GetProperty("diagnostics").EnumerateArray().ToList();
        var semicolon = findings.Single(d => d.GetProperty("ruleCode").GetString() == "STE100-8.1");
        var contraction = findings.Single(d => d.GetProperty("ruleCode").GetString() == "STE100-4.2");
        Assert.Equal(3, semicolon.GetProperty("line").GetInt32());
        Assert.Equal("error", semicolon.GetProperty("severity").GetString());
        Assert.Equal(5, contraction.GetProperty("line").GetInt32());
        Assert.Equal("error", contraction.GetProperty("severity").GetString());
    }

    /// <summary>
    ///     Test that a disallowed dictionary term is reported with its approved alternative, and
    ///     that a sentence without it is not reported.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Vocabulary_DisallowedTerm_ReportsFindingWithAlternative()
    {
        // Arrange: a dictionary that disallows "perform", and one sentence that uses it
        WriteFile(".ste100mark.yaml", PerformDictionaryConfig);
        WriteFile("doc.md", "# Title\n\nThe crew will perform the check.\n\nThe crew will do the check.\n");

        // Act: lint the file with the JSON report
        var (_, output) = RunLinter("doc.md", "--format", "json");

        // Assert: one dictionary finding on line 3 that suggests the approved alternative
        using var document = JsonDocument.Parse(output);
        var findings = document.RootElement.GetProperty("diagnostics").EnumerateArray().ToList();
        var finding = Assert.Single(findings);
        Assert.Equal("STE100-DICT", finding.GetProperty("ruleCode").GetString());
        Assert.Equal(3, finding.GetProperty("line").GetInt32());
        Assert.Contains("carry out", finding.GetProperty("suggestion").GetString(), StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an explicit configuration file path selects the configuration that applies.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Configuration_ExplicitConfigFile_AppliesSettings()
    {
        // Arrange: a configuration at a non-default path that disallows "perform"
        WriteFile("custom.yaml", PerformDictionaryConfig);
        WriteFile("doc.md", "# Title\n\nThe crew will perform the check.\n");

        // Act: lint once with the explicit configuration and once without any configuration
        var (withConfigExit, withConfig) = RunLinter("doc.md", "--config", "custom.yaml");
        var (withoutConfigExit, withoutConfig) = RunLinter("doc.md");

        // Assert: only the run with the explicit configuration reports the term
        Assert.Equal(1, withConfigExit);
        Assert.Contains("STE100-DICT", withConfig, StringComparison.Ordinal);
        Assert.Equal(0, withoutConfigExit);
        Assert.DoesNotContain("STE100-DICT", withoutConfig, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a glob-scoped profile applies its writing mode only to the files it matches.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Configuration_ProfileGlob_AppliesModeToMatchingFilesOnly()
    {
        // Arrange: a 22-word sentence in two files, and a procedure-mode profile for one folder
        var sentence = string.Join(' ', Enumerable.Repeat("word", 22)) + ".";
        WriteFile("procedures/step.md", $"# Title\n\n{sentence}\n");
        WriteFile("guides/overview.md", $"# Title\n\n{sentence}\n");
        WriteFile(".ste100mark.yaml", "default-mode: descriptive\nprofiles:\n  - glob: \"procedures/**/*.md\"\n    mode: procedure\n");

        // Act: lint both files with the JSON report
        var (_, output) = RunLinter("procedures/step.md", "guides/overview.md", "--format", "json");

        // Assert: the stricter procedure word limit applies to the profile's file only
        using var document = JsonDocument.Parse(output);
        var findings = document.RootElement.GetProperty("diagnostics").EnumerateArray().ToList();
        var finding = Assert.Single(findings);
        Assert.Equal("STE100-4.1", finding.GetProperty("ruleCode").GetString());
        Assert.Equal("procedures/step.md", finding.GetProperty("file").GetString());
    }

    /// <summary>
    ///     Test that a missing explicit configuration file is reported as a failure.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Configuration_MissingConfigFile_ReportsErrorAndFails()
    {
        // Arrange: a Markdown file and no configuration file
        WriteFile("doc.md", "# Title\n\nOpen the panel.\n");

        // Act: lint with an explicit configuration path that does not exist
        var (exitCode, output) = RunLinter("doc.md", "--config", "missing.yaml");

        // Assert: the run fails and names the missing file
        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yaml", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a positional glob replaces the configured file selection and checks only the
    ///     matching files.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_FileSelection_PositionalGlob_ChecksMatchingFilesOnly()
    {
        // Arrange: two files in a folder, one file elsewhere, and a configuration that selects another file
        WriteFile("docs/a.md", "# Title\n\nOpen the panel.\n");
        WriteFile("docs/b.md", "# Title\n\nClose the panel.\n");
        WriteFile("other.md", "# Title\n\nOpen the panel; then close it.\n");
        WriteFile(".ste100mark.yaml", "include: [\"other.md\"]\n");

        // Act: lint with a positional glob for the folder
        var (exitCode, output) = RunLinter("docs/**/*.md", "--format", "json");

        // Assert: only the two files of the folder were checked, and the other file was not
        using var document = JsonDocument.Parse(output);
        var files = document.RootElement.GetProperty("files").EnumerateArray()
            .Select(f => f.GetProperty("path").GetString())
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(["docs/a.md", "docs/b.md"], files);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that a positional glob that starts with an exclamation mark removes the files it
    ///     matches from the files selected by an earlier positional glob.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_FileSelection_NegatedPositionalGlob_ExcludesMatchingFiles()
    {
        // Arrange: one file in a folder and one file at the top, both clean
        WriteFile("docs/a.md", "# Title\n\nOpen the panel.\n");
        WriteFile("top.md", "# Title\n\nClose the panel.\n");

        // Act: select every Markdown file, then exclude the folder
        var (exitCode, output) = RunLinter("**/*.md", "!docs/**", "--format", "json");

        // Assert: only the file outside the excluded folder was checked
        using var document = JsonDocument.Parse(output);
        var files = document.RootElement.GetProperty("files").EnumerateArray()
            .Select(f => f.GetProperty("path").GetString())
            .ToList();
        Assert.Equal(["top.md"], files);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that a file selection that matches no file ends with the distinct exit code.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_FileSelection_NoMatchingFiles_ReturnsNoFilesMatchedExitCode()
    {
        // Arrange: a glob that matches nothing in the empty working directory

        // Act: lint with the JSON report
        var (exitCode, output) = RunLinter("no-such-file-*.md", "--format", "json");

        // Assert: the distinct exit code, and the report says that no file matched
        Assert.Equal(Host.NoFilesMatchedExitCode, exitCode);
        using var document = JsonDocument.Parse(output);
        Assert.True(document.RootElement.GetProperty("noFilesMatched").GetBoolean());
    }

    /// <summary>
    ///     Test that an empty file selection succeeds when the caller accepts it.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_FileSelection_NoMatchingFilesWithAllowEmpty_Succeeds()
    {
        // Arrange: a glob that matches nothing in the empty working directory

        // Act: lint while accepting an empty file selection
        var (exitCode, _) = RunLinter("no-such-file-*.md", "--allow-empty");

        // Assert: the run succeeds
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that the text report lists each finding with its location and ends with a summary
    ///     line.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Reporting_TextFormat_WritesFindingLinesAndSummary()
    {
        // Arrange: a file with one semicolon violation on line 3
        WriteFile("doc.md", "# Title\n\nOpen the panel; then close it.\n");

        // Act: lint with the default text report
        var (_, output) = RunLinter("doc.md");

        // Assert: the finding line and the summary line
        Assert.Contains("doc.md:3: [ERROR] STE100-8.1", output, StringComparison.Ordinal);
        Assert.Contains("Checked 1 file(s): 1 error(s), 0 warning(s).", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the JSON report is one valid document that lists every checked file.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Reporting_JsonFormat_WritesSingleDocumentListingCheckedFiles()
    {
        // Arrange: two Markdown files, one with a violation
        WriteFile("a.md", "# Title\n\nOpen the panel.\n");
        WriteFile("b.md", "# Title\n\nOpen the panel; then close it.\n");

        // Act: lint both files with the JSON report
        var (_, output) = RunLinter("a.md", "b.md", "--format", "json");

        // Assert: the whole output parses as one document with the counts and the file list
        using var document = JsonDocument.Parse(output);
        Assert.Equal(2, document.RootElement.GetProperty("filesChecked").GetInt32());
        Assert.Equal(1, document.RootElement.GetProperty("errorCount").GetInt32());
        Assert.Equal(2, document.RootElement.GetProperty("files").GetArrayLength());
        Assert.Equal(1, document.RootElement.GetProperty("diagnostics").GetArrayLength());
    }

    /// <summary>
    ///     Test that the detailed JSON report carries a schema identifier and a detail object for
    ///     a dictionary finding.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_DetailedReporting_JsonDetailedFormat_AddsDetailToDictionaryFindings()
    {
        // Arrange: a dictionary term finding
        WriteFile(".ste100mark.yaml", PerformDictionaryConfig);
        WriteFile("doc.md", "# Title\n\nThe crew will perform the check.\n");

        // Act: lint with the detailed JSON report
        var (_, output) = RunLinter("doc.md", "--format", "json-detailed", "--context-lines", "1");

        // Assert: the schema identifier, and the sentence and context of the finding
        using var document = JsonDocument.Parse(output);
        Assert.Equal("ste100mark-detailed/1", document.RootElement.GetProperty("schema").GetString());
        var detail = document.RootElement.GetProperty("diagnostics")[0].GetProperty("detail");
        Assert.Equal("The crew will perform the check.", detail.GetProperty("sentence").GetProperty("text").GetString());
        Assert.Equal(3, detail.GetProperty("context").GetProperty("lines").GetArrayLength());

        // Assert: the match evidence names the flagged text, the term, the form, and the sense with its alternative
        var match = detail.GetProperty("match");
        Assert.Equal("perform", match.GetProperty("surface").GetString());
        Assert.Equal("perform", match.GetProperty("base").GetString());
        Assert.Equal("base", match.GetProperty("formKind").GetString());
        Assert.Equal("verb", match.GetProperty("sensePos").GetString());
        var sense = Assert.Single(match.GetProperty("senses").EnumerateArray());
        Assert.Equal("verb", sense.GetProperty("pos").GetString());
        Assert.Equal(["carry out"], sense.GetProperty("alternatives").EnumerateArray().Select(a => a.GetString()));

        // Assert: the tagger evidence has the tag, the confidence, the threshold, and the outcome
        var tagger = detail.GetProperty("tagger");
        Assert.False(string.IsNullOrEmpty(tagger.GetProperty("tag").GetString()));
        Assert.True(tagger.GetProperty("confidence").GetDouble() > 0);
        Assert.True(tagger.GetProperty("threshold").GetDouble() > 0);
        Assert.Equal(JsonValueKind.True, tagger.GetProperty("thresholdMet").ValueKind);
        Assert.False(string.IsNullOrEmpty(tagger.GetProperty("outcome").GetString()));

        // Assert: the confidence class is one of the three classes, with its reason
        var confidence = detail.GetProperty("confidence");
        Assert.Contains(confidence.GetProperty("class").GetString(), new[] { "certain", "probable", "doubtful" });
        Assert.False(string.IsNullOrEmpty(confidence.GetProperty("reason").GetString()));

        // Assert: the suggestion is the alternative, and the suppression hints have the warning and the allow option
        var suggestion = Assert.Single(detail.GetProperty("suggestions").EnumerateArray());
        Assert.Equal("carry out", suggestion.GetProperty("text").GetString());
        var suppression = detail.GetProperty("suppression");
        Assert.False(string.IsNullOrEmpty(suppression.GetProperty("warning").GetString()));
        var allow = suppression.GetProperty("options").EnumerateArray()
            .Single(o => o.GetProperty("kind").GetString() == "allow");
        Assert.Contains("perform", allow.GetProperty("snippet").GetString(), StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(allow.GetProperty("scope").GetString()));
    }

    /// <summary>
    ///     Test that the default text and JSON reports carry no detail when the detailed format is
    ///     not selected.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_DetailedReporting_DefaultFormats_OmitDetail()
    {
        // Arrange: a dictionary term finding
        WriteFile(".ste100mark.yaml", PerformDictionaryConfig);
        WriteFile("doc.md", "# Title\n\nThe crew will perform the check.\n");

        // Act: lint with the default text report and the default JSON report
        var (_, text) = RunLinter("doc.md");
        var (_, json) = RunLinter("doc.md", "--format", "json");

        // Assert: neither report has a schema identifier or a detail object
        Assert.DoesNotContain("\"detail\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"schema\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"detail\"", json, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an error-severity finding makes the run fail.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_ExitStatus_ErrorFinding_ReturnsFailure()
    {
        // Arrange: a file with an error-severity violation
        WriteFile("doc.md", "# Title\n\nOpen the panel; then close it.\n");

        // Act: lint the file
        var (exitCode, _) = RunLinter("doc.md", "--silent");

        // Assert: the run fails
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test that a warn-severity finding does not make the run fail unless strict mode is on.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_ExitStatus_WarnFindingWithoutStrict_Succeeds()
    {
        // Arrange: a file that has only a warn-severity finding (passive voice)
        WriteFile("doc.md", "# Title\n\nThe report was written by the team.\n");

        // Act: lint the file without strict mode
        var (exitCode, output) = RunLinter("doc.md");

        // Assert: the warning is reported, and the run succeeds
        Assert.Contains("[WARN]", output, StringComparison.Ordinal);
        Assert.Equal(0, exitCode);
    }

    /// <summary>
    ///     Test that strict mode makes a run with a warn-severity finding fail without changing
    ///     the reported severity.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_ExitStatus_WarnFindingWithStrict_ReturnsFailure()
    {
        // Arrange: a file that has only a warn-severity finding (passive voice)
        WriteFile("doc.md", "# Title\n\nThe report was written by the team.\n");

        // Act: lint the file in strict mode
        var (exitCode, output) = RunLinter("doc.md", "--strict");

        // Assert: the run fails, and the finding still shows the warn severity
        Assert.Equal(1, exitCode);
        Assert.Contains("[WARN]", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the rule catalog lists every rule code of the library, once and in order, with its
    ///     title, classification, suggestion kind, and applicable modes, in the objects and in the JSON.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_RuleCatalog_ListsEveryRuleWithItsCompleteMetadata()
    {
        // Arrange: the complete catalog contract: code, title, classification, suggestion kind, modes
        (string Code, string Title, string Classification, string SuggestionKind)[] expected =
        [
            (RuleCodes.SentenceWordLimit, "Sentence word-count limit (Rules 4.1, 8.4-8.7).", "official", "advice"),
            (RuleCodes.NoSemicolons, "No semicolons (Rule 8.1).", "official", "advice"),
            (RuleCodes.NoContractions, "No contractions (Rule 4.2).", "official", "advice"),
            (RuleCodes.Dictionary, "Dictionary/vocabulary enforcement against the effective (default or configured) dictionary.", "mechanical", "citationForm"),
            (RuleCodes.AdvisoryParagraphLength, "Paragraph sentence-count cap (advisory heuristic, not an official STE100 rule).", "advisory", "advice"),
            (RuleCodes.AdvisoryPassiveVoice, "Passive-voice detection (advisory heuristic, not an official STE100 rule).", "advisory", "advice"),
            (RuleCodes.AdvisoryComplexVerb, "Perfect/modal-perfect tense detection (advisory heuristic, not an official STE100 rule).", "advisory", "advice"),
            (RuleCodes.AdvisoryIngForm, "-ing form detection (advisory heuristic, not an official STE100 rule).", "advisory", "advice")
        ];
        string[] expectedCodes =
            ["STE100-4.1", "STE100-8.1", "STE100-4.2", "STE100-DICT", "STE100-ADV-PARA", "STE100-ADV-PASSIVE", "STE100-ADV-COMPLEXVERB", "STE100-ADV-INGFORM"];

        // Act: read the catalog as objects and as JSON
        var entries = RuleCatalog.Entries;
        using var document = JsonDocument.Parse(RuleCatalog.ToJson());

        // Assert: the code strings are the documented codes, and no code is missing or extra
        Assert.Equal(expectedCodes, expected.Select(e => e.Code));
        Assert.Equal(expectedCodes, entries.Select(e => e.Code));

        // Assert: the objects carry the complete metadata, and each rule applies in both modes
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Title, entries[i].Title);
            Assert.Equal(expected[i].Classification, entries[i].Classification);
            Assert.Equal(expected[i].SuggestionKind, entries[i].SuggestionKind);
            Assert.Equal(["procedure", "descriptive"], entries[i].Modes);
        }

        // Assert: the JSON is one array with the same entries and exactly the documented property names
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        var items = document.RootElement.EnumerateArray().ToList();
        Assert.Equal(expected.Length, items.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(
                ["classification", "code", "modes", "suggestionKind", "title"],
                items[i].EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
            Assert.Equal(expected[i].Code, items[i].GetProperty("code").GetString());
            Assert.Equal(expected[i].Title, items[i].GetProperty("title").GetString());
            Assert.Equal(expected[i].Classification, items[i].GetProperty("classification").GetString());
            Assert.Equal(expected[i].SuggestionKind, items[i].GetProperty("suggestionKind").GetString());
            Assert.Equal(["procedure", "descriptive"], items[i].GetProperty("modes").EnumerateArray().Select(m => m.GetString()));
        }
    }

    /// <summary>
    ///     Test that a host application can build the configuration in code, lint a Markdown string,
    ///     and read the findings and the pass or fail decision from the result.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Library_StringLintedWithCodeConfiguration_ReportsFindingsAndOutcome()
    {
        // Arrange: a configuration built in code that disallows "perform"
        var config = new LintConfig();
        config.Dictionary.UseEmbedded = false;
        config.Dictionary.Disallow["perform"] =
            [new DictionarySense { Pos = PartOfSpeech.Verb, Alternatives = ["carry out"] }];
        var linter = new Linter(config, new LinterOptions { Strict = true });

        // Act: lint a document that is held in memory
        var result = linter.Lint("# Title\n\nThe crew will perform the check.\n", "docs/memory.md");

        // Assert: one dictionary finding with its location and alternative, and a failed outcome
        var finding = Assert.Single(result.Diagnostics);
        Assert.Equal("docs/memory.md", finding.File);
        Assert.Equal(3, finding.Line);
        Assert.Equal(RuleCodes.Dictionary, finding.RuleCode);
        Assert.Equal("carry out", finding.Suggestion);
        Assert.Equal(LintOutcome.Failed, result.Outcome);
    }

    /// <summary>
    ///     Test that a host application can load a configuration file, lint the files it selects, and
    ///     write the same JSON report as the command-line tool.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Library_FilesLintedWithYamlConfiguration_ReportsSelectedFilesAsJson()
    {
        // Arrange: a project with a configuration file that selects one folder
        WriteFile(".ste100mark.yaml", "include: [\"docs/**/*.md\"]\n" + PerformDictionaryConfig);
        WriteFile("docs/a.md", "# A\n\nThe crew will perform the check.\n");
        WriteFile("other/b.md", "# B\n\nThe crew will perform the check.\n");

        // Act: create the linter from the folder and write the JSON report
        var linter = Linter.FromDirectory(_tempDirectory.FullName);
        var result = linter.LintConfiguredFiles(_tempDirectory.FullName, TestContext.Current.CancellationToken);
        using var writer = new StringWriter();
        DiagnosticReporter.Write(writer, result, new ReportOptions { Format = OutputFormat.Json });

        // Assert: only the selected file is checked and the report lists it
        using var document = JsonDocument.Parse(writer.ToString());
        Assert.Equal(1, document.RootElement.GetProperty("filesChecked").GetInt32());
        Assert.Equal("docs/a.md", document.RootElement.GetProperty("files")[0].GetProperty("path").GetString());
        Assert.Equal(1, document.RootElement.GetProperty("errorCount").GetInt32());
    }

    /// <summary>
    ///     Test that every problem a user can correct in a configuration raises the one documented
    ///     exception type, so a host catches a single type.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Library_InvalidConfiguration_ThrowsLintConfigurationException()
    {
        // Arrange: a missing file, a malformed file, and a glossary entry without a definition
        WriteFile("broken.yaml", "rules: [broken: - here");
        var invalidEntry = new LintConfig();
        invalidEntry.Dictionary.Glossary["Zorbix"] = new GlossaryEntry();

        // Act / Assert: each failure has the same type
        Assert.Throws<LintConfigurationException>(() => Linter.FromConfigFile(Path.Combine(_tempDirectory.FullName, "missing.yaml")));
        Assert.Throws<LintConfigurationException>(() => Linter.FromConfigFile(Path.Combine(_tempDirectory.FullName, "broken.yaml")));
        Assert.Throws<LintConfigurationException>(() => new Linter(invalidEntry));
    }

    /// <summary>
    ///     Test that one linter built once can be shared by several threads, and that every thread gets
    ///     the report of a single-threaded run.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Library_SharedLinter_ConcurrentCallsGiveTheSameReport()
    {
        // Arrange: one linter and the report of a sequential run
        var config = new LintConfig();
        config.Dictionary.UseEmbedded = false;
        config.Dictionary.Disallow["perform"] =
            [new DictionarySense { Pos = PartOfSpeech.Verb, Alternatives = ["carry out"] }];
        var linter = new Linter(config);
        const string markdown = "# Title\n\nThe crew will perform the check.\n\nThe crew can't wait; it is late.\n";
        var expected = DiagnosticReporter.Format(linter.Lint(markdown, "docs/shared.md"));

        // Act: lint the same document from several threads at once
        var reports = new string[16];
        Parallel.For(0, reports.Length, new ParallelOptions { MaxDegreeOfParallelism = 8 },
            i => reports[i] = DiagnosticReporter.Format(linter.Lint(markdown, "docs/shared.md")));

        // Assert: every thread gave the report of the sequential run
        Assert.All(reports, report => Assert.Equal(expected, report));
    }

    /// <summary>
    ///     Test that the library ships its own help catalog for the linting concepts, with the six required
    ///     topics as its roots, and that a topic of it renders without the host adding anything.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Help_LibraryCatalog_ListsTheLibraryTopicsAndRendersALibraryCard()
    {
        // Arrange: the catalog that the library ships, and the topics that the requirement names
        var catalog = Ste100MarkHelp.Catalog;
        string[] requiredRoots = ["rules", "configuration", "dictionaries", "suppressions", "output", "library"];

        // Act: render the card on library use
        var card = catalog.Find("library");
        var text = catalog.Render(card!);

        // Assert: the six topics are the roots, in order, and the rules topic has its four subtopics
        Assert.Equal(requiredRoots, catalog.Roots.Select(c => c.Id));
        Assert.Equal(
            ["rules/dictionary", "rules/length", "rules/punctuation", "rules/verbs"],
            catalog.Find("rules")!.ChildIds.Order(StringComparer.Ordinal));

        // Assert: the library card renders and names the entry point
        Assert.NotNull(card);
        Assert.Contains("Linter", text, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a host source that imports the library source layers its own topic and an overlay on the
    ///     library topics, while the library catalog stays as it is.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Help_HostSourceImportingLibrarySource_RendersALayeredTopic()
    {
        // Arrange: a host source with an overlay for the rules topic and a topic of its own
        var host = HelpSource.FromFiles(
                new Dictionary<string, string>
                {
                    ["rules.md"] = "---\nextends: rules\n---\n\n## Host rules\n\nThe host adds this text.",
                    ["widgets.md"] = "---\ntitle: Widgets\nsummary: The widgets of the host.\ntags:\n  - reference\n---\n\nThe widgets follow [[rules]]."
                },
                "host")
            .Imports(Ste100MarkHelp.Source);

        // Act: one catalog of the library topics and the host topics, and a render of the layered topic
        var combined = HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(host));
        var layered = combined.Render(combined.Find("rules")!);

        // Assert: the layered topic has the library text and then the host text, and the host topic is a new root
        Assert.Contains("## Host rules", layered, StringComparison.Ordinal);
        Assert.Contains("The host adds this text.", layered, StringComparison.Ordinal);
        Assert.StartsWith(Ste100MarkHelp.Catalog.Find("rules")!.Body, combined.Find("rules")!.Body, StringComparison.Ordinal);
        Assert.Equal(Ste100MarkHelp.RootIds.Append("widgets"), combined.Roots.Select(c => c.Id));

        // Assert: the library catalog is unchanged
        Assert.Null(Ste100MarkHelp.Catalog.Find("widgets"));
        Assert.DoesNotContain("Host rules", Ste100MarkHelp.Catalog.Find("rules")!.Body, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the public surface of the library is exactly the documented set of types, so
    ///     nothing leaves the internal engine by accident.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Library_PublicSurface_ExportsExactlyTheDocumentedTypes()
    {
        // Arrange: the documented public types of the Linting namespace
        string[] documented =
        [
            "Diagnostic", "DiagnosticReporter", "DictionaryCitation", "DictionaryConfig", "DictionaryOverride",
            "DictionarySense", "EvidenceSense", "FindingConfidence", "FindingContext", "FindingDetail",
            "FindingMatch", "FindingRunnerUp", "FindingSentence", "FindingSpan", "FindingSuggestion",
            "FindingSuppression", "FindingTagger", "GlossaryEntry", "GlossaryModeSetting", "GlossaryPartOfSpeech",
            "LintConfig", "LintConfigurationException", "LintMode", "LintOutcome", "LintResult", "Linter",
            "LinterOptions", "OutputFormat", "OutputFormatExtensions", "PartOfSpeech", "Profile", "ReportOptions",
            "RuleCatalog", "RuleCatalogEntry", "RuleCodes", "RulesConfig", "RulesOverride", "Severity",
            "SuppressionOption"
        ];

        // Act: list the exported types of the library assembly
        var exported = typeof(Linter).Assembly.GetExportedTypes()
            .Select(t => t.FullName!)
            .Order(StringComparer.Ordinal)
            .ToList();

        // Assert: the library exports the documented set and nothing else: the Linting types and the two help types
        var expected = documented
            .Select(name => "DemaConsulting.Ste100Mark.Core.Linting." + name)
            .Append("DemaConsulting.Ste100Mark.Core.Help.HelpTags")
            .Append("DemaConsulting.Ste100Mark.Core.Help.Ste100MarkHelp")
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(expected, exported);
    }

    /// <summary>
    ///     Test that a canceled token stops every file method of the library with the documented exception,
    ///     and that the same calls succeed with a token that is not canceled.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Library_CanceledToken_StopsFileRunsWithOperationCanceledException()
    {
        // Arrange: a project with one file, and a token that is already canceled
        WriteFile("a.md", "# A\n\nOpen the panel.\n");
        var linter = new Linter();
        using var scope = Scope.Trusted(_tempDirectory.FullName);
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();

        // Act / Assert: each of the four file methods honors the token
        Assert.Throws<OperationCanceledException>(() => linter.LintFiles(["a.md"], _tempDirectory.FullName, canceled.Token));
        Assert.Throws<OperationCanceledException>(() => linter.LintConfiguredFiles(_tempDirectory.FullName, canceled.Token));
        Assert.Throws<OperationCanceledException>(() => linter.LintFiles(scope, ["a.md"], canceled.Token));
        Assert.Throws<OperationCanceledException>(() => linter.LintConfiguredFiles(scope, canceled.Token));

        // Assert: the same run completes when the token is not canceled
        var result = linter.LintFiles(["a.md"], _tempDirectory.FullName, TestContext.Current.CancellationToken);
        Assert.Equal(["a.md"], result.Files);
        Assert.Equal(LintOutcome.Success, result.Outcome);
    }

    /// <summary>
    ///     Test that a host can pass its own contained file scope: the files inside the scope are linted,
    ///     and a path outside the scope is refused with the documented exception.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Library_CallerSuppliedScope_LintsInsideAndRefusesOutside()
    {
        // Arrange: one file with an error inside the scope folder and one clean file outside it
        WriteFile("inside/a.md", "# A\n\nOpen the panel; close it.\n");
        WriteFile("outside/b.md", "# B\n\nOpen the panel.\n");
        var inside = Path.Combine(_tempDirectory.FullName, "inside");
        var outsideFile = Path.Combine(_tempDirectory.FullName, "outside", "b.md");
        using var scope = Scope.Contained(inside, [inside]);
        var linter = new Linter();

        // Act: lint through the scope, with an explicit selection and with the configured selection
        var selected = linter.LintFiles(scope, ["*.md"], TestContext.Current.CancellationToken);
        var configured = linter.LintConfiguredFiles(scope, TestContext.Current.CancellationToken);

        // Assert: both runs check only the file inside the scope and report its finding
        Assert.Equal(["a.md"], selected.Files);
        Assert.Equal(["a.md"], configured.Files);
        Assert.Equal(RuleCodes.NoSemicolons, Assert.Single(selected.Diagnostics).RuleCode);
        Assert.Equal(LintOutcome.Failed, selected.Outcome);

        // Assert: a path outside the scope is refused, and the file outside is never reported
        Assert.Throws<LintConfigurationException>(
            () => linter.LintFiles(scope, [outsideFile], TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Test that a host can confine the whole run with one scope in the options: the configuration, the
    ///     dictionary, and the documents inside the roots are read, and a dictionary that the configuration names
    ///     outside the roots is refused with an error that names the path; the default access is unchanged.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_ConfinedLinter_OptionsScope_ReadsInsideAndRefusesDictionaryOutside()
    {
        // Arrange: a project folder with a configuration, a dictionary, and a document, and a dictionary outside it
        WriteFile("project/.ste100mark.yaml", "dictionary:\n  use-embedded: false\n  file: dict.yaml\n");
        WriteFile("project/dict.yaml", "perform:\n  - pos: verb\n    alternatives: [carry out]\n");
        WriteFile("project/docs/a.md", "# A\n\nWe perform the check.\n");
        WriteFile("shared/dict.yaml", "perform:\n  - pos: verb\n    alternatives: [carry out]\n");
        WriteFile("project/escape/.ste100mark.yaml", "dictionary:\n  use-embedded: false\n  file: ../../shared/dict.yaml\n");
        var project = Path.Combine(_tempDirectory.FullName, "project");
        var escape = Path.Combine(project, "escape");
        using var scope = Scope.Contained(project, [project]);
        var options = new LinterOptions { Scope = scope };

        // Act: lint inside the roots, try the configuration that names a file outside them, and lint with the default access
        var linter = Linter.FromDirectory(project, options);
        var result = linter.LintFiles(["docs/*.md"], cancellationToken: TestContext.Current.CancellationToken);
        var refused = Assert.Throws<LintConfigurationException>(() => Linter.FromDirectory(escape, options));
        var unconfined = Linter.FromDirectory(escape);

        // Assert: the finding came from the dictionary inside the roots; the outside file was refused by name, and
        // the linter without a scope read it
        Assert.Equal(RuleCodes.Dictionary, Assert.Single(result.Diagnostics).RuleCode);
        Assert.Contains("refused", refused.Message, StringComparison.Ordinal);
        Assert.Contains("../../shared/dict.yaml", refused.Message, StringComparison.Ordinal);
        Assert.Contains(unconfined.Lint("We perform the check.").Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
    }

    /// <summary>
    ///     Test that the configuration built in code, the YAML text, and the YAML file give the same
    ///     diagnostics for the same settings.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Configuration_CodeYamlTextAndYamlFile_GiveTheSameDiagnostics()
    {
        // Arrange: the same settings in three forms: procedure mode, a short word limit, semicolons allowed,
        // passive voice as an error, and a dictionary that disallows "perform"
        const string yaml =
            "default-mode: procedure\nrules:\n  max-words-procedure: 8\n  allow-semicolons: true\n  passive-voice: error\n" +
            "dictionary:\n  use-embedded: false\n  disallow:\n    perform:\n      - pos: verb\n        alternatives: [carry out]\n";
        var code = new LintConfig { DefaultMode = LintMode.Procedure };
        code.Rules.MaxWordsProcedure = 8;
        code.Rules.AllowSemicolons = true;
        code.Rules.PassiveVoice = Severity.Error;
        code.Dictionary.UseEmbedded = false;
        code.Dictionary.Disallow["perform"] = [new DictionarySense { Pos = PartOfSpeech.Verb, Alternatives = ["carry out"] }];
        WriteFile("settings.yaml", yaml);
        const string markdown =
            "# Title\n\nThe crew will perform the check; then stop.\n\nThe report was written by the team.\n\nOpen the panel and check all of the valves now please.\n";

        // Act: lint the same document with the three linters and write the JSON report of each
        var reports = new[]
        {
            new Linter(code),
            new Linter(LintConfig.FromYaml(yaml)),
            Linter.FromConfigFile(Path.Combine(_tempDirectory.FullName, "settings.yaml"))
        }.Select(linter => DiagnosticReporter.Format(
            linter.Lint(markdown, "docs/doc.md"), new ReportOptions { Format = OutputFormat.Json })).ToList();

        // Assert: the three reports are identical, and they show the settings at work
        Assert.Equal(reports[0], reports[1]);
        Assert.Equal(reports[0], reports[2]);
        using var document = JsonDocument.Parse(reports[0]);
        var codes = document.RootElement.GetProperty("diagnostics").EnumerateArray()
            .Select(d => d.GetProperty("ruleCode").GetString())
            .ToList();
        Assert.Contains(RuleCodes.Dictionary, codes);
        Assert.Contains(RuleCodes.SentenceWordLimit, codes);
        Assert.Contains(RuleCodes.AdvisoryPassiveVoice, codes);
        Assert.DoesNotContain(RuleCodes.NoSemicolons, codes);
        var passive = document.RootElement.GetProperty("diagnostics").EnumerateArray()
            .Single(d => d.GetProperty("ruleCode").GetString() == RuleCodes.AdvisoryPassiveVoice);
        Assert.Equal("error", passive.GetProperty("severity").GetString());
    }

    /// <summary>
    ///     Test that a malformed file pattern, a malformed configured pattern, and a malformed profile glob
    ///     are each reported with the documented exception, naming the pattern.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_FileSelection_MalformedPattern_ThrowsLintConfigurationException()
    {
        // Arrange: a linter, and configurations with a malformed include pattern and a malformed profile glob
        var linter = new Linter();
        var configured = Linter.FromYaml("include: [\"docs/**x/*.md\"]\n", _tempDirectory.FullName);

        // Act / Assert: a positional pattern with a double star inside a name
        var positional = Assert.Throws<LintConfigurationException>(
            () => linter.LintFiles(["docs/**x/*.md"], _tempDirectory.FullName, TestContext.Current.CancellationToken));
        Assert.Contains("docs/**x/*.md", positional.Message, StringComparison.Ordinal);

        // Act / Assert: the same pattern in the include list of the configuration
        var include = Assert.Throws<LintConfigurationException>(
            () => configured.LintConfiguredFiles(_tempDirectory.FullName, TestContext.Current.CancellationToken));
        Assert.Contains("docs/**x/*.md", include.Message, StringComparison.Ordinal);

        // Act / Assert: the same pattern as a profile glob
        var profile = Assert.Throws<LintConfigurationException>(
            () => LintConfig.FromYaml("profiles:\n  - glob: 'docs/**x/*.md'\n    mode: procedure\n"));
        Assert.Contains("docs/**x/*.md", profile.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the main configuration errors raise the documented exception with the file they are
    ///     tied to: a missing file, an invalid value, and a glossary term with an empty definition.
    /// </summary>
    [Fact]
    public void Ste100MarkCore_Configuration_MainErrorPaths_ReportTheFileAndTheProblem()
    {
        // Arrange: a missing file, a file with a value of the wrong kind, and two glossaries with an empty definition
        var missing = Path.Combine(_tempDirectory.FullName, "missing.yaml");
        WriteFile("invalid-value.yaml", "default-mode: nonsense\n");
        WriteFile("inline-glossary.yaml", "dictionary:\n  glossary:\n    Zorbix: \"\"\n");
        WriteFile("terms.yaml", "Zorbix: \"\"\n");
        WriteFile("file-glossary.yaml", "dictionary:\n  glossary-file: terms.yaml\n");

        // Act / Assert: the missing file is named in the metadata and the message
        var notFound = Assert.Throws<LintConfigurationException>(() => Linter.FromConfigFile(missing));
        Assert.Equal(missing, notFound.FilePath);
        Assert.Contains("missing.yaml", notFound.Message, StringComparison.Ordinal);

        // Act / Assert: the invalid value is named in the message, and the file in the metadata
        var invalidPath = Path.Combine(_tempDirectory.FullName, "invalid-value.yaml");
        var invalid = Assert.Throws<LintConfigurationException>(() => Linter.FromConfigFile(invalidPath));
        Assert.Equal(invalidPath, invalid.FilePath);
        Assert.Contains("nonsense", invalid.Message, StringComparison.Ordinal);

        // Act / Assert: an inline glossary term without a definition names the term and the configuration file
        var inlinePath = Path.Combine(_tempDirectory.FullName, "inline-glossary.yaml");
        var inline = Assert.Throws<LintConfigurationException>(() => Linter.FromConfigFile(inlinePath));
        Assert.Equal(inlinePath, inline.FilePath);
        Assert.Contains("Zorbix", inline.Message, StringComparison.Ordinal);
        Assert.Contains("definition", inline.Message, StringComparison.Ordinal);

        // Act / Assert: a glossary file term without a definition names the term and the glossary file
        var glossaryPath = Path.Combine(_tempDirectory.FullName, "terms.yaml");
        var fromFile = Assert.Throws<LintConfigurationException>(
            () => Linter.FromConfigFile(Path.Combine(_tempDirectory.FullName, "file-glossary.yaml")));
        Assert.Equal(glossaryPath, fromFile.FilePath);
        Assert.Contains("Zorbix", fromFile.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Runs the library with the given arguments and returns the exit code and the combined output.
    /// </summary>
    /// <param name="args">Command-line style arguments for the test host.</param>
    /// <returns>The exit code and the combined standard output and error output.</returns>
    private static (int ExitCode, string Output) RunLinter(params string[] args)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var writer = new StringWriter();
            Console.SetOut(writer);
            Console.SetError(writer);
            using var context = Host.Create(args);
            context.Run();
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
    /// <param name="relative">Path relative to the working directory.</param>
    /// <param name="content">File content.</param>
    private void WriteFile(string relative, string content)
    {
        var path = Path.Combine(_tempDirectory.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
