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

using PartOfSpeech = DemaConsulting.Ste100Mark.Core.Linting.PartOfSpeech;

/// <summary>
///     Tests that show a configuration built in code behaves exactly like the equivalent
///     <c>.ste100mark.yaml</c>, and that a linter keeps its own copy of the configuration.
/// </summary>
/// <remarks>
///     The tests of this class cross the boundary of two units on purpose, because they need the same
///     fixtures. The <c>LintConfig_*</c> tests that only load and bind a configuration verify the
///     LintConfig unit. The <c>Linter_*</c> tests (creation from a file, a folder, YAML text, or code) and
///     the two <c>LintConfig_*</c> tests that lint through a <see cref="Linter"/> verify the Linter unit.
///     The file is therefore in the review sets of both units, and each requirement links the tests of
///     its own unit.
/// </remarks>
[Collection("Sequential")]
public sealed class LintConfigApiTests : IDisposable
{
    /// <summary>
    ///     A configuration that uses every section of the YAML model.
    /// </summary>
    private const string FullYaml = """
        include: ["docs/**/*.md"]
        exclude: ["docs/skip/**"]
        default-mode: Procedure
        profiles:
          - glob: "docs/ref/**/*.md"
            mode: Descriptive
            rules:
              max-words-descriptive: 30
              passive-voice: error
            dictionary:
              allow: [utilize]
        rules:
          max-sentences-paragraph: 3
          allow-contractions: true
        dictionary:
          use-embedded: false
          match-word-forms: true
          disallow:
            perform:
              - pos: verb
                alternatives: [carry out]
                note: Use the plain verb.
            utilize:
              - alternatives: [use]
          allow-in-phrase: ["trail mix"]
          glossary-file: terms.yaml
          deprecated-file: dep.yaml
          glossary-mode: soft
          glossary:
            Zorbix:
              definition: A made-up term.
              pos: [noun, verb]
              variants: [Zorbixes]
              visible: false
        """;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("ste100mark-config-api-test-");

    /// <summary>
    ///     Removes the temporary directory.
    /// </summary>
    public void Dispose()
    {
        _directory.Delete(true);
    }

    /// <summary>
    ///     Test that a linter built from YAML text and one built from the equivalent configuration in
    ///     code give identical reports for the same files, and that the report is not empty.
    /// </summary>
    [Fact]
    public void LintConfig_CodeAndYaml_EquivalentConfigurations_GiveIdenticalReports()
    {
        // Arrange: the same documents and dictionary data, and both forms of the configuration
        WriteProject();
        var options = new LinterOptions { ConfigDirectory = _directory.FullName };
        var fromYaml = Linter.FromYaml(FullYaml, _directory.FullName);
        var fromCode = new Linter(CreateCodeConfig(), options);

        // Act: lint the configured files with both
        var yamlResult = fromYaml.LintConfiguredFiles(_directory.FullName, TestContext.Current.CancellationToken);
        var codeResult = fromCode.LintConfiguredFiles(_directory.FullName, TestContext.Current.CancellationToken);

        // Assert: identical files and byte-identical reports, with real findings in them
        Assert.Equal(["docs/a.md", "docs/ref/b.md"], yamlResult.Files);
        Assert.Equal(yamlResult.Files, codeResult.Files);
        var jsonOptions = new ReportOptions { Format = OutputFormat.Json };
        var yamlReport = DiagnosticReporter.Format(yamlResult, jsonOptions);
        Assert.Equal(yamlReport, DiagnosticReporter.Format(codeResult, jsonOptions));
        Assert.Equal(DiagnosticReporter.Format(yamlResult), DiagnosticReporter.Format(codeResult));
        var codes = yamlResult.Diagnostics.Select(d => d.RuleCode).ToList();
        Assert.Contains(RuleCodes.Dictionary, codes);
        Assert.Contains(RuleCodes.NoSemicolons, codes);
        Assert.Contains(RuleCodes.SentenceWordLimit, codes);
    }

    /// <summary>
    ///     Test that the glossary, deprecated-terms, profile, and phrase settings of the full
    ///     configuration have the documented effect, so the equivalence test compares real behavior.
    /// </summary>
    [Fact]
    public void LintConfig_FullConfiguration_AppliesGlossaryDeprecatedProfileAndPhraseSettings()
    {
        // Arrange: documents that exercise each setting
        WriteProject();
        var linter = Linter.FromYaml(FullYaml, _directory.FullName);

        // Act: lint the configured files
        var result = linter.LintConfiguredFiles(_directory.FullName, TestContext.Current.CancellationToken);

        // Assert: the approved term is not flagged, the deprecated term is flagged with its
        // replacement, "utilize" is allowed only in the profile folder, and the excluded folder is skipped
        var messages = result.Diagnostics.Where(d => d.RuleCode == RuleCodes.Dictionary).ToList();
        Assert.DoesNotContain(messages, d => d.Message.Contains("Zorbix", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(messages, d => d.File == "docs/a.md" && d.Suggestion == "new thing");
        Assert.Contains(messages, d => d.File == "docs/a.md" && d.Suggestion == "use");
        Assert.DoesNotContain(messages, d => d.File == "docs/ref/b.md" && d.Suggestion == "use");
        Assert.DoesNotContain(result.Files, f => f.StartsWith("docs/skip/", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that every YAML key the file format knows has a counterpart in the code model that
    ///     loads to the same values.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_FullConfiguration_BindsEverySection()
    {
        // Act: load the full YAML text
        var config = LintConfig.FromYaml(FullYaml);

        // Assert: each section is bound to its code-model member
        Assert.Equal(["docs/**/*.md"], config.Include);
        Assert.Equal(["docs/skip/**"], config.Exclude);
        Assert.Equal(LintMode.Procedure, config.DefaultMode);
        var profile = Assert.Single(config.Profiles);
        Assert.Equal("docs/ref/**/*.md", profile.Glob);
        Assert.Equal(LintMode.Descriptive, profile.Mode);
        Assert.Equal(30, profile.Rules!.MaxWordsDescriptive);
        Assert.Equal(Severity.Error, profile.Rules.PassiveVoice);
        Assert.Equal(["utilize"], profile.Dictionary!.Allow);
        Assert.Equal(3, config.Rules.MaxSentencesParagraph);
        Assert.True(config.Rules.AllowContractions);
        Assert.False(config.Dictionary.UseEmbedded);
        Assert.Equal("carry out", Assert.Single(config.Dictionary.Disallow["perform"]).Alternatives[0]);
        Assert.Equal(["trail mix"], config.Dictionary.AllowInPhrase);
        Assert.Equal(["terms.yaml"], config.Dictionary.GlossaryFiles);
        Assert.Equal(["dep.yaml"], config.Dictionary.DeprecatedFiles);
        Assert.Equal(GlossaryModeSetting.Soft, config.Dictionary.GlossaryMode);
        var entry = config.Dictionary.Glossary["Zorbix"];
        Assert.Equal("A made-up term.", entry.Definition);
        Assert.Equal([GlossaryPartOfSpeech.Noun, GlossaryPartOfSpeech.Verb], entry.PartsOfSpeech);
        Assert.Equal(["Zorbixes"], entry.Variants);
        Assert.False(entry.Visible);
    }

    /// <summary>
    ///     Test that a configuration file loaded with FromFile equals the same text loaded with FromYaml.
    /// </summary>
    [Fact]
    public void LintConfig_FromFile_SameTextAsFromYaml_BindsTheSameValues()
    {
        // Arrange: the YAML text on disk
        var path = Path.Combine(_directory.FullName, LintConfig.DefaultFileName);
        File.WriteAllText(path, FullYaml);

        // Act: load both ways
        var fromFile = LintConfig.FromFile(path);
        var fromYaml = LintConfig.FromYaml(FullYaml);

        // Assert: the same sections are bound
        Assert.Equal(fromYaml.Include, fromFile.Include);
        Assert.Equal(fromYaml.Exclude, fromFile.Exclude);
        Assert.Equal(fromYaml.DefaultMode, fromFile.DefaultMode);
        Assert.Equal(fromYaml.Profiles.Count, fromFile.Profiles.Count);
        Assert.Equal(fromYaml.Dictionary.GlossaryFiles, fromFile.Dictionary.GlossaryFiles);
        Assert.Equal(fromYaml.Dictionary.Glossary.Keys, fromFile.Dictionary.Glossary.Keys);
    }

    /// <summary>
    ///     Test that empty YAML gives the defaults of the code model.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_EmptyText_GivesDefaults()
    {
        // Act: load an empty document and a comment-only document
        var empty = LintConfig.FromYaml(string.Empty);
        var comment = LintConfig.FromYaml("# nothing here\n");

        // Assert: both equal a configuration created in code
        foreach (var config in new[] { empty, comment })
        {
            Assert.Empty(config.Include);
            Assert.Empty(config.Exclude);
            Assert.Equal(LintMode.Descriptive, config.DefaultMode);
            Assert.Empty(config.Profiles);
            Assert.Equal(20, config.Rules.MaxWordsProcedure);
            Assert.True(config.Dictionary.Enabled);
            Assert.True(config.Dictionary.UseEmbedded);
            Assert.True(config.Dictionary.MatchWordForms);
        }
    }

    /// <summary>
    ///     Test that FromFile and FromYaml reject a null argument and that FromFile rejects an empty path.
    /// </summary>
    [Fact]
    public void LintConfig_FromFileAndFromYaml_InvalidArguments_ThrowArgumentExceptions()
    {
        // Act / Assert: the argument contracts are enforced before any I/O
        Assert.Throws<ArgumentNullException>(() => LintConfig.FromFile(null!));
        Assert.Throws<ArgumentException>(() => LintConfig.FromFile(" "));
        Assert.Throws<ArgumentNullException>(() => LintConfig.FromYaml(null!));
    }

    /// <summary>
    ///     Test that a YAML parse error names the source and carries the position.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_MalformedText_ThrowsWithSourceNameAndPosition()
    {
        // Act: parse broken YAML with a source name
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LintConfig.FromYaml("rules: [this is not a mapping: - broken", "inline.yaml"));

        // Assert: the exception carries what the caller needs to point at the problem
        Assert.Equal("inline.yaml", ex.FilePath);
        Assert.NotNull(ex.Line);
        Assert.NotNull(ex.Column);
        Assert.Contains("inline.yaml", ex.Message, StringComparison.Ordinal);
        Assert.NotNull(ex.InnerException);
    }

    /// <summary>
    ///     Test that a linter keeps its own copy of the configuration, so editing the configuration
    ///     object afterwards does not change an existing linter.
    /// </summary>
    [Fact]
    public void Linter_Constructor_ConfigurationEditedAfterwards_DoesNotAffectLinter()
    {
        // Arrange: a configuration that flags "perform", and a linter created from it
        var config = new LintConfig();
        config.Dictionary.UseEmbedded = false;
        config.Dictionary.Disallow["perform"] = [new DictionarySense { Pos = PartOfSpeech.Verb, Alternatives = ["carry out"] }];
        var linter = new Linter(config, new LinterOptions { ConfigDirectory = _directory.FullName });

        // Act: edit the configuration so that nothing is flagged, then lint with the old linter
        config.Dictionary.Disallow.Clear();
        config.Dictionary.Enabled = false;
        config.Rules.MaxWordsDescriptive = 1;
        var result = linter.Lint("We perform the check now.");

        // Assert: the finding comes from the configuration at creation time
        var finding = Assert.Single(result.Diagnostics);
        Assert.Equal(RuleCodes.Dictionary, finding.RuleCode);
    }

    /// <summary>
    ///     Test that a null collection or section in a configuration built in code is treated as empty
    ///     or as the defaults.
    /// </summary>
    [Fact]
    public void Linter_Constructor_NullCollectionsAndSections_AreTreatedAsDefaults()
    {
        // Arrange: a configuration with null members
        var config = new LintConfig
        {
            Include = null!,
            Exclude = null!,
            Profiles = null!,
            Rules = null!,
            Dictionary = null!
        };

        // Act: create a linter and lint a clean string
        var result = new Linter(config, new LinterOptions { ConfigDirectory = _directory.FullName }).Lint("Open the panel.");

        // Assert: the defaults apply
        Assert.True(result.IsSuccess);
    }

    /// <summary>
    ///     Test that a null configuration is rejected.
    /// </summary>
    [Fact]
    public void Linter_Constructor_NullConfiguration_ThrowsArgumentNullException()
    {
        // Act / Assert
        Assert.Throws<ArgumentNullException>(() => new Linter(null!));
    }

    /// <summary>
    ///     Test that FromDirectory loads the default file of a folder, and uses the defaults for a
    ///     folder without one.
    /// </summary>
    [Fact]
    public void Linter_FromDirectory_WithAndWithoutConfigurationFile_UsesFileOrDefaults()
    {
        // Arrange: a folder with a configuration that disables the dictionary check, and an empty folder
        File.WriteAllText(Path.Combine(_directory.FullName, LintConfig.DefaultFileName), "dictionary:\n  enabled: false\n");
        var empty = Directory.CreateDirectory(Path.Combine(_directory.FullName, "empty"));

        // Act: lint a dictionary violation with each linter
        var configured = Linter.FromDirectory(_directory.FullName).Lint("Please utilize the tool.");
        var defaults = Linter.FromDirectory(empty.FullName).Lint("Please utilize the tool.");

        // Assert: only the default configuration reports the dictionary finding
        Assert.DoesNotContain(configured.Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
        Assert.Contains(defaults.Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
    }

    /// <summary>
    ///     Test that FromConfigFile resolves relative dictionary paths against the folder of the file.
    /// </summary>
    [Fact]
    public void Linter_FromConfigFile_RelativeDictionaryPath_ResolvesAgainstFileFolder()
    {
        // Arrange: a configuration in a sub folder that names a dictionary next to it
        var folder = Directory.CreateDirectory(Path.Combine(_directory.FullName, "cfg"));
        File.WriteAllText(
            Path.Combine(folder.FullName, "words.yaml"),
            "perform:\n  - pos: verb\n    alternatives: [carry out]\n");
        var configPath = Path.Combine(folder.FullName, "custom.yaml");
        File.WriteAllText(configPath, "dictionary:\n  use-embedded: false\n  file: words.yaml\n");

        // Act: create the linter from the file and lint a violation
        var linter = Linter.FromConfigFile(configPath);
        var result = linter.Lint("We perform the check now.");

        // Assert: the dictionary was found, and the effective options record the folder
        var finding = Assert.Single(result.Diagnostics);
        Assert.Equal("carry out", finding.Suggestion);
        Assert.Equal(folder.FullName, linter.Options.ConfigDirectory);
    }

    /// <summary>
    ///     Test that FromYaml resolves relative paths against the supplied base directory.
    /// </summary>
    [Fact]
    public void Linter_FromYaml_RelativeGlossaryPath_ResolvesAgainstBaseDirectory()
    {
        // Arrange: a glossary file in the base directory that approves a phrase that contains "utilize"
        File.WriteAllText(Path.Combine(_directory.FullName, "terms.yaml"), "utilize pump: A made-up pump.\n");
        var yaml = "dictionary:\n  glossary-file: terms.yaml\n";

        // Act: the approved phrase is not flagged, while a linter without the glossary flags the word
        var withGlossary = Linter.FromYaml(yaml, _directory.FullName).Lint("Start the utilize pump now.");
        var without = Linter.FromYaml(string.Empty, _directory.FullName).Lint("Start the utilize pump now.");

        // Assert
        Assert.DoesNotContain(withGlossary.Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
        Assert.Contains(without.Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
    }

    /// <summary>
    ///     Test that an inline glossary entry built in code approves the term and rejects an entry
    ///     without a definition with the documented exception.
    /// </summary>
    [Fact]
    public void Linter_Constructor_CodeBuiltGlossary_ApprovesTermAndValidatesDefinition()
    {
        // Arrange: one valid and one invalid inline entry
        var valid = new LintConfig();
        valid.Dictionary.Glossary["utilize pump"] = new GlossaryEntry("A made-up pump.");
        var invalid = new LintConfig();
        invalid.Dictionary.Glossary["Zorbix"] = new GlossaryEntry();
        var options = new LinterOptions { ConfigDirectory = _directory.FullName };

        // Act / Assert: the valid entry approves the phrase; the invalid one names the term
        var result = new Linter(valid, options).Lint("Start the utilize pump now.");
        Assert.DoesNotContain(result.Diagnostics, d => d.RuleCode == RuleCodes.Dictionary);
        var ex = Assert.Throws<LintConfigurationException>(() => new Linter(invalid, options));
        Assert.Contains("Zorbix", ex.Message, StringComparison.Ordinal);
        Assert.Contains("definition", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that loading a configuration file through a scope reads the same values as the path overload, with a
    ///     relative path taken against the base folder of the scope.
    /// </summary>
    [Fact]
    public void LintConfig_FromFile_ScopeOverload_SameValuesAsPathOverload()
    {
        // Arrange: a configuration file below the scope base
        File.WriteAllText(Path.Combine(_directory.FullName, "sub.yaml"), FullYaml);
        using var scope = Scope.Trusted(_directory.FullName);

        // Act
        var byScope = LintConfig.FromFile(scope, "sub.yaml");
        var byPath = LintConfig.FromFile(Path.Combine(_directory.FullName, "sub.yaml"));

        // Assert
        Assert.Equal(byPath.Include, byScope.Include);
        Assert.Equal(byPath.DefaultMode, byScope.DefaultMode);
        Assert.Equal(byPath.Dictionary.GlossaryFiles, byScope.Dictionary.GlossaryFiles);
        Assert.Equal("sub.yaml", byScope.SourcePath);
    }

    /// <summary>
    ///     Test that a contained scope refuses a configuration file outside its roots (absolute, with <c>..</c>) and a
    ///     missing file is reported as not found inside them.
    /// </summary>
    [Fact]
    public void LintConfig_FromFile_ContainedScope_RefusesOutsideAndReportsMissingInside()
    {
        // Arrange: a configuration file outside the only root
        using var scratch = ScratchDirectory.Create("ste100mark-config-confined-");
        var root = scratch.CreateFolder("root");
        var outside = scratch.WriteText("outside/config.yaml", "rules:\n  max-words-procedure: 18\n");
        scratch.WriteText("root/config.yaml", "rules:\n  max-words-procedure: 18\n");
        using var scope = Scope.Contained(root, [root]);

        // Act
        var absolute = Assert.Throws<LintConfigurationException>(() => LintConfig.FromFile(scope, outside));
        var parent = Assert.Throws<LintConfigurationException>(() => LintConfig.FromFile(scope, "../outside/config.yaml"));
        var missing = Assert.Throws<LintConfigurationException>(() => LintConfig.FromFile(scope, "missing.yaml"));
        var inside = LintConfig.FromFile(scope, "config.yaml");

        // Assert
        Assert.Contains("refused", absolute.Message, StringComparison.Ordinal);
        Assert.Equal(outside, absolute.FilePath);
        Assert.Contains("../outside/config.yaml", parent.Message, StringComparison.Ordinal);
        Assert.Contains("not found", missing.Message, StringComparison.Ordinal);
        Assert.Equal(18, inside.Rules.MaxWordsProcedure);
    }

    /// <summary>
    ///     Test that a contained scope refuses a hard-linked configuration file.
    /// </summary>
    [Fact]
    public void LintConfig_FromFile_ContainedScopeHardLinked_Throws()
    {
        // Arrange: a second name inside the root for a file outside it
        using var scratch = ScratchDirectory.Create("ste100mark-config-confined-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/config.yaml", "rules:\n  max-words-procedure: 18\n");
        Assert.SkipUnless(scratch.CanCreateLink(LinkKind.HardLink, out var reason), reason);
        var created = scratch.TryCreateLink(LinkKind.HardLink, "root/hard.yaml", "outside/config.yaml", out _, out var failure);
        Assert.SkipUnless(created, failure);
        using var scope = Scope.Contained(root, [root]);

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.FromFile(scope, "hard.yaml"));
        Assert.Contains("hard.yaml", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the scope overload checks its arguments.
    /// </summary>
    [Fact]
    public void LintConfig_FromFile_ScopeOverloadInvalidArguments_ThrowArgumentExceptions()
    {
        // Arrange
        using var scope = Scope.Trusted(_directory.FullName);

        // Act / Assert
        Assert.Throws<ArgumentNullException>(() => LintConfig.FromFile((Scope)null!, "a.yaml"));
        Assert.Throws<ArgumentNullException>(() => LintConfig.FromFile(scope, null!));
        Assert.Throws<ArgumentException>(() => LintConfig.FromFile(scope, " "));
    }

    /// <summary>
    ///     Creates the code-built equivalent of <see cref="FullYaml"/>.
    /// </summary>
    /// <returns>The configuration.</returns>
    private static LintConfig CreateCodeConfig()
    {
        var config = new LintConfig
        {
            Include = ["docs/**/*.md"],
            Exclude = ["docs/skip/**"],
            DefaultMode = LintMode.Procedure
        };
        config.Profiles.Add(new Profile
        {
            Glob = "docs/ref/**/*.md",
            Mode = LintMode.Descriptive,
            Rules = new RulesOverride { MaxWordsDescriptive = 30, PassiveVoice = Severity.Error },
            Dictionary = new DictionaryOverride { Allow = ["utilize"] }
        });
        config.Rules.MaxSentencesParagraph = 3;
        config.Rules.AllowContractions = true;

        var dictionary = config.Dictionary;
        dictionary.UseEmbedded = false;
        dictionary.MatchWordForms = true;
        dictionary.Disallow["perform"] =
            [new DictionarySense { Pos = PartOfSpeech.Verb, Alternatives = ["carry out"], Note = "Use the plain verb." }];
        dictionary.Disallow["utilize"] = [new DictionarySense { Alternatives = ["use"] }];
        dictionary.AllowInPhrase.Add("trail mix");
        dictionary.GlossaryFiles.Add("terms.yaml");
        dictionary.DeprecatedFiles.Add("dep.yaml");
        dictionary.GlossaryMode = GlossaryModeSetting.Soft;
        var entry = new GlossaryEntry("A made-up term.") { Visible = false };
        entry.PartsOfSpeech.Add(GlossaryPartOfSpeech.Noun);
        entry.PartsOfSpeech.Add(GlossaryPartOfSpeech.Verb);
        entry.Variants.Add("Zorbixes");
        dictionary.Glossary["Zorbix"] = entry;
        return config;
    }

    /// <summary>
    ///     Writes the documents and dictionary data that the equivalence tests lint.
    /// </summary>
    private void WriteProject()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "terms.yaml"), "Gadget: A device.\n");
        File.WriteAllText(Path.Combine(_directory.FullName, "dep.yaml"), "old thing:\n  use: new thing\n");
        Directory.CreateDirectory(Path.Combine(_directory.FullName, "docs", "ref"));
        Directory.CreateDirectory(Path.Combine(_directory.FullName, "docs", "skip"));
        File.WriteAllText(
            Path.Combine(_directory.FullName, "docs", "a.md"),
            "# A\n\nWe perform the check; then we utilize the old thing. Zorbix is fine.\n\n" +
            "Open the first panel and then remove the second cover from the main unit before you start the check on the left side.\n");
        File.WriteAllText(
            Path.Combine(_directory.FullName, "docs", "ref", "b.md"),
            "# B\n\nPlease utilize the tool. Open the first panel and then remove the second cover from the main unit before you start the check on the left side.\n");
        File.WriteAllText(
            Path.Combine(_directory.FullName, "docs", "skip", "c.md"),
            "# C\n\nWe perform the check; always.\n");
    }
}
