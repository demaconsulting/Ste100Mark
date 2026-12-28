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

using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

/// <summary>
///     Unit tests for the LintConfig class.
/// </summary>
[Collection("Sequential")]
public class LintConfigTests
{
    /// <summary>
    ///     Test that Load with a null path returns an all-defaults configuration.
    /// </summary>
    [Fact]
    public void Load_NullPath_ReturnsDefaultConfiguration()
    {
        // Act: execute the operation being tested
        var config = LintConfig.Load(null);

        // Assert: verify expected behavior
        Assert.Empty(config.Include);
        Assert.Empty(config.Exclude);
        Assert.Equal(LintMode.Descriptive, config.DefaultMode);
        Assert.Equal(20, config.Rules.MaxWordsProcedure);
        Assert.Equal(25, config.Rules.MaxWordsDescriptive);
    }

    /// <summary>
    ///     Test that Load with a non-existent explicit path throws LintConfigurationException that names the file.
    /// </summary>
    [Fact]
    public void Load_NonExistentPath_ThrowsLintConfigurationException()
    {
        // Act & Assert
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.Load("does-not-exist.yaml"));
        Assert.Equal("does-not-exist.yaml", ex.FilePath);
    }

    /// <summary>
    ///     Test that Load parses a full configuration file per the documented schema.
    /// </summary>
    [Fact]
    public void Load_FullConfigurationFile_ParsesAllSections()
    {
        // Arrange: a representative configuration file covering every top-level section
        var tempFile = Path.Combine(Path.GetTempPath(), $"ste100mark-config-{Guid.NewGuid()}.yaml");
        File.WriteAllText(tempFile, """
            include: ["docs/**/*.md", "README.md"]
            exclude: ["**/generated/**"]
            default-mode: descriptive
            profiles:
              - glob: "docs/user_guide/procedures/**/*.md"
                mode: procedure
            rules:
              max-words-procedure: 18
              max-words-descriptive: 22
              allow-semicolons: true
              allow-contractions: true
              max-sentences-paragraph: 4
              passive-voice: error
            dictionary:
              disallow:
                utilize:
                  - pos: verb
                    alternatives: [use]
              allow: [abrasive]
              ignore: [SomeProductName]
            """);

        try
        {
            // Act: execute the operation being tested
            var config = LintConfig.Load(tempFile);

            // Assert: verify expected behavior
            Assert.Equal(["docs/**/*.md", "README.md"], config.Include);
            Assert.Equal(["**/generated/**"], config.Exclude);
            Assert.Equal(LintMode.Descriptive, config.DefaultMode);
            Assert.Single(config.Profiles);
            Assert.Equal("docs/user_guide/procedures/**/*.md", config.Profiles[0].Glob);
            Assert.Equal(LintMode.Procedure, config.Profiles[0].Mode);
            Assert.Equal(18, config.Rules.MaxWordsProcedure);
            Assert.Equal(22, config.Rules.MaxWordsDescriptive);
            Assert.True(config.Rules.AllowSemicolons);
            Assert.True(config.Rules.AllowContractions);
            Assert.Equal(4, config.Rules.MaxSentencesParagraph);
            Assert.Equal(Severity.Error, config.Rules.PassiveVoice);
            Assert.NotNull(config.Dictionary);
            Assert.Contains("utilize", config.Dictionary.Disallow.Keys);
            Assert.Contains("use", config.Dictionary.Disallow["utilize"][0].Alternatives);
            Assert.Equal(["abrasive"], config.Dictionary.Allow);
            Assert.Equal(["SomeProductName"], config.Dictionary.Ignore);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that Load with malformed YAML throws LintConfigurationException with the YAML position.
    /// </summary>
    [Fact]
    public void Load_MalformedYaml_ThrowsLintConfigurationException()
    {
        // Arrange: a file containing invalid YAML
        var tempFile = Path.Combine(Path.GetTempPath(), $"ste100mark-config-{Guid.NewGuid()}.yaml");
        File.WriteAllText(tempFile, "rules: [this is not a mapping: - broken");

        try
        {
            // Act & Assert: the failure names the file and carries the position of the parse error
            var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.Load(tempFile));
            Assert.Equal(tempFile, ex.FilePath);
            Assert.NotNull(ex.Line);
            Assert.NotNull(ex.Column);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that ResolveMode returns the default mode when no profile matches.
    /// </summary>
    [Fact]
    public void ResolveMode_NoMatchingProfile_ReturnsDefaultMode()
    {
        // Arrange: a config with a default mode and one unrelated profile
        var config = new LintConfig
        {
            DefaultMode = LintMode.Descriptive,
            Profiles = [new Profile { Glob = "procedures/**/*.md", Mode = LintMode.Procedure }]
        };

        // Act: execute the operation being tested
        var mode = config.ResolveMode("docs/overview.md");

        // Assert: verify expected behavior
        Assert.Equal(LintMode.Descriptive, mode);
    }

    /// <summary>
    ///     Test that ResolveMode returns the overridden mode for a file matching a profile glob.
    /// </summary>
    [Fact]
    public void ResolveMode_MatchingProfileGlob_ReturnsOverriddenMode()
    {
        // Arrange: a config with a procedure-mode profile for a specific folder
        var config = new LintConfig
        {
            DefaultMode = LintMode.Descriptive,
            Profiles = [new Profile { Glob = "procedures/**/*.md", Mode = LintMode.Procedure }]
        };

        // Act: execute the operation being tested
        var mode = config.ResolveMode("procedures/install.md");

        // Assert: verify expected behavior
        Assert.Equal(LintMode.Procedure, mode);
    }

    /// <summary>
    ///     Test that ResolveMode uses the first matching profile that specifies a mode when
    ///     multiple profiles are present.
    /// </summary>
    [Fact]
    public void ResolveMode_MultipleProfiles_UsesFirstMatch()
    {
        // Arrange: two profiles that could both match; the first declared should win
        var config = new LintConfig
        {
            DefaultMode = LintMode.Descriptive,
            Profiles =
            [
                new Profile { Glob = "procedures/**/*.md", Mode = LintMode.Procedure },
                new Profile { Glob = "**/*.md", Mode = LintMode.Descriptive }
            ]
        };

        // Act: execute the operation being tested
        var mode = config.ResolveMode("procedures/install.md");

        // Assert: verify expected behavior
        Assert.Equal(LintMode.Procedure, mode);
    }

    /// <summary>
    ///     Test that ResolveMode skips a matching profile that carries only rule/dictionary deltas
    ///     (a null Mode), falling through to the default mode or a later matching profile.
    /// </summary>
    [Fact]
    public void ResolveMode_MatchingProfileWithNullMode_FallsThroughToDefault()
    {
        // Arrange: a requirements profile with no Mode set, only a Rules delta
        var config = new LintConfig
        {
            DefaultMode = LintMode.Descriptive,
            Profiles = [new Profile { Glob = "docs/requirements/**/*.md", Rules = new RulesOverride { PassiveVoice = Severity.Off } }]
        };

        // Act: execute the operation being tested
        var mode = config.ResolveMode("docs/requirements/spec.md");

        // Assert: the profile matches but has no Mode, so the default mode applies
        Assert.Equal(LintMode.Descriptive, mode);
    }

    /// <summary>
    ///     Test that ResolveRules returns the unmodified global rules when no profile matches.
    /// </summary>
    [Fact]
    public void ResolveRules_NoMatchingProfile_ReturnsGlobalRules()
    {
        // Arrange: a config with global rules and one unrelated profile
        var config = new LintConfig
        {
            Rules = new RulesConfig { PassiveVoice = Severity.Warn },
            Profiles = [new Profile { Glob = "procedures/**/*.md", Rules = new RulesOverride { PassiveVoice = Severity.Off } }]
        };

        // Act: execute the operation being tested
        var rules = config.ResolveRules("docs/overview.md");

        // Assert: verify expected behavior
        Assert.Equal(Severity.Warn, rules.PassiveVoice);
    }

    /// <summary>
    ///     Test that ResolveRules layers a single matching profile's rule delta on top of the
    ///     global rules, leaving unspecified knobs at their global value.
    /// </summary>
    [Fact]
    public void ResolveRules_MatchingProfile_LayersDeltaOverGlobalRules()
    {
        // Arrange: a requirements profile that only disables the passive-voice heuristic
        var config = new LintConfig
        {
            Rules = new RulesConfig { PassiveVoice = Severity.Warn, MaxWordsDescriptive = 25 },
            Profiles = [new Profile { Glob = "docs/requirements/**/*.md", Rules = new RulesOverride { PassiveVoice = Severity.Off } }]
        };

        // Act: execute the operation being tested
        var rules = config.ResolveRules("docs/requirements/spec.md");

        // Assert: the specified knob is overridden; the unspecified knob keeps its global value
        Assert.Equal(Severity.Off, rules.PassiveVoice);
        Assert.Equal(25, rules.MaxWordsDescriptive);
    }

    /// <summary>
    ///     Test that ResolveRules layers every matching profile's delta in declaration order, so a
    ///     file matching two profiles picks up both, with the later profile winning on conflicts.
    /// </summary>
    [Fact]
    public void ResolveRules_MultipleMatchingProfiles_LayersAllDeltasInOrder()
    {
        // Arrange: two profiles that both match "docs/requirements/spec.md"
        var config = new LintConfig
        {
            Rules = new RulesConfig { PassiveVoice = Severity.Warn, MaxSentencesParagraph = 6 },
            Profiles =
            [
                new Profile { Glob = "docs/requirements/**/*.md", Rules = new RulesOverride { PassiveVoice = Severity.Off } },
                new Profile { Glob = "**/*.md", Rules = new RulesOverride { MaxSentencesParagraph = 10, PassiveVoice = Severity.Error } }
            ]
        };

        // Act: execute the operation being tested
        var rules = config.ResolveRules("docs/requirements/spec.md");

        // Assert: both deltas apply; the later profile's PassiveVoice value wins
        Assert.Equal(Severity.Error, rules.PassiveVoice);
        Assert.Equal(10, rules.MaxSentencesParagraph);
    }

    /// <summary>
    ///     Test that ResolveAllowedTerms returns only the global allow/ignore terms when no
    ///     profile matches.
    /// </summary>
    [Fact]
    public void ResolveAllowedTerms_NoMatchingProfile_ReturnsGlobalTermsOnly()
    {
        // Arrange: a global allow list plus one unrelated profile
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { Allow = ["ste100mark"] },
            Profiles = [new Profile { Glob = "docs/requirements/**/*.md", Dictionary = new DictionaryOverride { Allow = ["shall"] } }]
        };

        // Act: execute the operation being tested
        var allowed = config.ResolveAllowedTerms("docs/overview.md");

        // Assert: verify expected behavior
        Assert.Equal(["ste100mark"], allowed);
    }

    /// <summary>
    ///     Test that ResolveAllowedTerms unions a matching profile's dictionary allowance with the
    ///     global allow list, case-insensitively - the "shall" for requirements documents scenario.
    /// </summary>
    [Fact]
    public void ResolveAllowedTerms_MatchingProfile_UnionsWithGlobalAllowList()
    {
        // Arrange: a global allow list plus a requirements profile allowing "shall"
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { Allow = ["ste100mark"] },
            Profiles = [new Profile { Glob = "docs/requirements/**/*.md", Dictionary = new DictionaryOverride { Allow = ["shall"] } }]
        };

        // Act: execute the operation being tested
        var allowed = config.ResolveAllowedTerms("docs/requirements/spec.md");

        // Assert: both the global and profile-specific terms are allowed
        Assert.Contains("ste100mark", allowed);
        Assert.Contains("Shall", allowed, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(2, allowed.Count);
    }

    /// <summary>
    ///     Test that ResolveAllowedPhrases returns only the global allow-in-phrase list when no
    ///     profile matches.
    /// </summary>
    [Fact]
    public void ResolveAllowedPhrases_NoMatchingProfile_ReturnsGlobalPhrasesOnly()
    {
        // Arrange: a global allow-in-phrase list plus one unrelated profile
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { AllowInPhrase = ["trail mix"] },
            Profiles =
            [
                new Profile
                {
                    Glob = "docs/requirements/**/*.md",
                    Dictionary = new DictionaryOverride { AllowInPhrase = ["duty cycle"] }
                }
            ]
        };

        // Act: execute the operation being tested
        var allowed = config.ResolveAllowedPhrases("docs/overview.md");

        // Assert: verify expected behavior
        Assert.Equal(["trail mix"], allowed);
    }

    /// <summary>
    ///     Test that ResolveAllowedPhrases unions a matching profile's phrase allowance with the
    ///     global allow-in-phrase list, case-insensitively.
    /// </summary>
    [Fact]
    public void ResolveAllowedPhrases_MatchingProfile_UnionsWithGlobalPhraseList()
    {
        // Arrange: a global allow-in-phrase list plus a requirements profile allowing an
        // additional phrase
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { AllowInPhrase = ["trail mix"] },
            Profiles =
            [
                new Profile
                {
                    Glob = "docs/requirements/**/*.md",
                    Dictionary = new DictionaryOverride { AllowInPhrase = ["duty cycle"] }
                }
            ]
        };

        // Act: execute the operation being tested
        var allowed = config.ResolveAllowedPhrases("docs/requirements/spec.md");

        // Assert: both the global and profile-specific phrases are allowed
        Assert.Contains("trail mix", allowed);
        Assert.Contains("Duty Cycle", allowed, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(2, allowed.Count);
    }

    /// <summary>
    ///     Test that ResolveAllowedPhraseKey identifies the contributing profiles, so files with the
    ///     same sources share a key and files with different sources do not.
    /// </summary>
    [Fact]
    public void ResolveAllowedPhraseKey_DependsOnlyOnContributingProfiles()
    {
        // Arrange
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { AllowInPhrase = ["trail mix"] },
            Profiles =
            [
                new Profile { Glob = "a/*.md", Dictionary = new DictionaryOverride { AllowInPhrase = ["duty cycle"] } },
                new Profile { Glob = "b/*.md", Dictionary = new DictionaryOverride { Allow = ["shall"] } },
                new Profile { Glob = "**/*.md", Dictionary = new DictionaryOverride { AllowInPhrase = ["power supply"] } }
            ]
        };

        // Act / Assert
        Assert.Equal("0,2", config.ResolveAllowedPhraseKey("a/one.md"));
        Assert.Equal("0,2", config.ResolveAllowedPhraseKey("a/two.md"));
        Assert.Equal("2", config.ResolveAllowedPhraseKey("b/one.md"));
        Assert.Equal("2", config.ResolveAllowedPhraseKey("c/one.md"));
    }

    /// <summary>
    ///     Test that dictionary.match-word-forms defaults to true and binds false from YAML.
    /// </summary>
    [Fact]
    public void Load_MatchWordForms_DefaultsTrueAndBindsFalse()
    {
        // Arrange / Act: load a config without the key and one with it set to false
        var defaulted = LoadText("dictionary:\n  use-embedded: false\n");
        var disabled = LoadText("dictionary:\n  match-word-forms: false\n");

        // Assert: default is on, explicit false binds
        Assert.True(defaulted.Dictionary.MatchWordForms);
        Assert.False(disabled.Dictionary.MatchWordForms);
        Assert.True(new DictionaryConfig().MatchWordForms);
    }

    /// <summary>
    ///     Test that a profile glob written in a different case than the file name still matches.
    /// </summary>
    [Fact]
    public void ResolveMode_ProfileGlobDifferentCase_MatchesCaseInsensitively()
    {
        // Arrange: a profile whose folder and extension are in capitals
        var config = new LintConfig
        {
            Profiles = [new Profile { Glob = "**/PROCEDURES/*.MD", Mode = LintMode.Procedure }]
        };

        // Act: resolve the mode of a file with a lower-case path
        var mode = config.ResolveMode("docs/procedures/install.md");

        // Assert: the profile matched
        Assert.Equal(LintMode.Procedure, mode);
    }

    /// <summary>
    ///     Test that a profile glob with a character class matches the files that the class names.
    /// </summary>
    [Fact]
    public void ResolveMode_ProfileGlobWithCharacterClass_MatchesFile()
    {
        // Arrange: a profile for numbered chapters one and two
        var config = new LintConfig
        {
            Profiles = [new Profile { Glob = "chapters/ch[12].md", Mode = LintMode.Procedure }]
        };

        // Act: resolve the mode of a matching file and of a file that the class does not name
        var inClass = config.ResolveMode("chapters/ch1.md");
        var outsideClass = config.ResolveMode("chapters/ch3.md");

        // Assert: only the file in the class matched
        Assert.Equal(LintMode.Procedure, inClass);
        Assert.Equal(LintMode.Descriptive, outsideClass);
    }

    /// <summary>
    ///     Test that a profile glob can start with parent-folder segments, so it matches a file
    ///     outside the working directory.
    /// </summary>
    [Fact]
    public void ResolveMode_ProfileGlobWithParentSegment_MatchesFileOutsideBase()
    {
        // Arrange: a profile for the folder next to the working directory
        var config = new LintConfig
        {
            Profiles = [new Profile { Glob = "../**/*.md", Mode = LintMode.Procedure }]
        };

        // Act: resolve the mode of a file in the parent folder
        var mode = config.ResolveMode("../x.md");

        // Assert: the profile matched
        Assert.Equal(LintMode.Procedure, mode);
    }

    /// <summary>
    ///     Test that a malformed profile glob is an error at load time that names the glob and the
    ///     configuration file.
    /// </summary>
    [Fact]
    public void Load_ProfileGlobMalformed_ThrowsLintConfigurationExceptionNamingGlobAndFile()
    {
        // Arrange: a configuration file with a profile glob that has a double star inside a name
        var tempFile = Path.Combine(Path.GetTempPath(), $"ste100mark-config-{Guid.NewGuid()}.yaml");
        File.WriteAllText(tempFile, "profiles:\n  - glob: \"docs/**x/*.md\"\n    mode: procedure\n");

        try
        {
            // Act
            var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.Load(tempFile));

            // Assert: the message names the glob and the file
            Assert.Contains("docs/**x/*.md", ex.Message, StringComparison.Ordinal);
            Assert.Contains(tempFile, ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a profile glob that is an absolute path is an error at load time.
    /// </summary>
    [Fact]
    public void Load_ProfileGlobRooted_ThrowsLintConfigurationException()
    {
        // Arrange: an absolute glob for the current platform
        var glob = OperatingSystem.IsWindows() ? @"C:\docs\*.md" : "/docs/*.md";

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LoadText($"profiles:\n  - glob: '{glob}'\n    mode: procedure\n"));

        // Assert: the message names the glob
        Assert.Contains(glob, ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a profile without a glob is an error at load time.
    /// </summary>
    [Fact]
    public void Load_ProfileGlobMissing_ThrowsLintConfigurationException()
    {
        // Act
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LoadText("profiles:\n  - mode: procedure\n"));

        // Assert: the message says that the glob is missing
        Assert.Contains("glob is missing or empty", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a malformed profile glob in a configuration that was not loaded from a file is
    ///     an error when the profile is used.
    /// </summary>
    [Fact]
    public void ResolveMode_ProfileGlobMalformedWithoutLoad_ThrowsLintConfigurationException()
    {
        // Arrange: a configuration built in code, so no load-time check ran
        var config = new LintConfig
        {
            Profiles = [new Profile { Glob = "docs/**x/*.md", Mode = LintMode.Procedure }]
        };

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => config.ResolveMode("docs/a.md"));

        // Assert: the message names the glob
        Assert.Contains("docs/**x/*.md", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Writes configuration text to a temporary file, loads it, and removes the file.
    /// </summary>
    private static LintConfig LoadText(string yaml)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"ste100mark-config-{Guid.NewGuid()}.yaml");
        File.WriteAllText(tempFile, yaml);
        try
        {
            return LintConfig.Load(tempFile);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that glossary-file and deprecated-file bind as a scalar or a list, and inline entries bind.
    /// </summary>
    [Fact]
    public void Load_GlossaryKeys_BindScalarAndList()
    {
        // Act
        var scalar = LoadText("dictionary:\n  glossary-file: a.yaml\n  deprecated-file: [d1.yaml, d2.yaml]\n  glossary-mode: soft\n  glossary:\n    Zorbix: A made-up term.\n");

        // Assert: the YAML shape is bound into the public model
        Assert.Equal(["a.yaml"], scalar.Dictionary.GlossaryFiles);
        Assert.Equal(["d1.yaml", "d2.yaml"], scalar.Dictionary.DeprecatedFiles);
        Assert.Equal(GlossaryModeSetting.Soft, scalar.Dictionary.GlossaryMode);
        Assert.Contains("Zorbix", scalar.Dictionary.Glossary.Keys);
        Assert.Equal("A made-up term.", scalar.Dictionary.Glossary["Zorbix"].Definition);
    }

    /// <summary>
    ///     Test that an omitted glossary-mode defaults to hard.
    /// </summary>
    [Fact]
    public void Load_GlossaryModeOmitted_DefaultsToHard()
    {
        // Act
        var config = LoadText("dictionary:\n  glossary-file: a.yaml\n");

        // Assert
        Assert.Equal(GlossaryModeSetting.Hard, config.Dictionary.GlossaryMode);
    }

    /// <summary>
    ///     Test that an invalid glossary-mode is reported as LintConfigurationException.
    /// </summary>
    [Fact]
    public void Load_GlossaryModeInvalid_ThrowsLintConfigurationException()
    {
        // Act / Assert
        Assert.Throws<LintConfigurationException>(() => LoadText("dictionary:\n  glossary-mode: medium\n"));
    }

    /// <summary>
    ///     Test that the message of an invalid enum value names the key and the value that is wrong, and
    ///     gives the position of the value, instead of the generic deserialization text alone.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_GlossaryModeInvalid_MessageNamesKeyValueAndPosition()
    {
        // Act: an unknown glossary-mode value on the second line of a named YAML text
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LintConfig.FromYaml("dictionary:\n  glossary-mode: strict\n", "inline.yaml"));

        // Assert: the key and the value are in the message, with the source and the position
        Assert.Contains("glossary-mode: strict", ex.Message, StringComparison.Ordinal);
        Assert.Contains("inline.yaml", ex.Message, StringComparison.Ordinal);
        Assert.Contains("line 2", ex.Message, StringComparison.Ordinal);
        Assert.Equal(2, ex.Line);
        Assert.Equal("inline.yaml", ex.FilePath);
    }

    /// <summary>
    ///     Test that the message of a value of the wrong type in a profile names the key and the value.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_ProfileModeInvalid_MessageNamesKeyAndValue()
    {
        // Act: an unknown mode in the first profile
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LintConfig.FromYaml("profiles:\n  - glob: docs/**\n    mode: Bogus\n"));

        // Assert: the message quotes the line with the key and the value
        Assert.Contains("mode: Bogus", ex.Message, StringComparison.Ordinal);
        Assert.StartsWith("Failed to parse lint configuration YAML text", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a mapping given for glossary-file is kept as a deferred error, which the
    ///     glossary loader raises when the dictionary check is enabled, so a configuration that
    ///     disables the check still loads.
    /// </summary>
    [Fact]
    public void Load_GlossaryFileMappingValue_IsKeptAsDeferredError()
    {
        // Act
        var config = LoadText("dictionary:\n  glossary-file:\n    key: value\n");

        // Assert: loading succeeded and the shape error is waiting for the glossary loader
        Assert.NotNull(config.Dictionary.DeferredError);
        Assert.Contains("glossary-file", config.Dictionary.DeferredError.Message, StringComparison.Ordinal);
        Assert.Empty(config.Dictionary.GlossaryFiles);
    }

    /// <summary>
    ///     Test that a mapping given for glossary-file is rejected when normalized.
    /// </summary>
    [Fact]
    public void NormalizePathList_MappingValue_ThrowsLintConfigurationException()
    {
        // Arrange: the value as the YAML binder produces it for a mapping
        object mapping = new Dictionary<object, object> { ["key"] = "value" };

        // Act / Assert
        Assert.Throws<LintConfigurationException>(() => DictionaryConfig.NormalizePathList(mapping, "glossary-file"));
    }

    /// <summary>
    ///     Test that the flags and numbers of the configuration follow the YAML 1.2 Core schema: the six spellings of
    ///     a flag, and decimal numbers.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_CoreScalarSpellings_AreAccepted()
    {
        // Act
        var config = LintConfig.FromYaml(
            "rules:\n  allow-semicolons: TRUE\n  allow-contractions: False\n  max-words-procedure: 010\n" +
            "  max-words-descriptive: +31\n  max-sentences-paragraph: 10\ndictionary:\n  enabled: false\n  use-embedded: True\n");

        // Assert: a leading zero is a decimal number in YAML 1.2
        Assert.True(config.Rules.AllowSemicolons);
        Assert.False(config.Rules.AllowContractions);
        Assert.Equal(10, config.Rules.MaxWordsProcedure);
        Assert.Equal(31, config.Rules.MaxWordsDescriptive);
        Assert.Equal(10, config.Rules.MaxSentencesParagraph);
        Assert.False(config.Dictionary.Enabled);
        Assert.True(config.Dictionary.UseEmbedded);
    }

    /// <summary>
    ///     Test that <c>off</c> is the name of a severity, as it is plain text in YAML 1.2, in every spelling that the
    ///     user guide uses: the rules, a profile override, and a quoted name.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_OffSeverity_IsTheNameOff()
    {
        // Act
        var config = LintConfig.FromYaml(
            "rules:\n  passive-voice: off\n  ing-form: off\n  complex-verb: error\n" +
            "profiles:\n  - glob: 'docs/**'\n    rules:\n      passive-voice: warn\n      ing-form: Off\n" +
            "  - glob: 'other/**'\n    rules:\n      complex-verb: \"off\"\n");

        // Assert
        Assert.Equal(Severity.Off, config.Rules.PassiveVoice);
        Assert.Equal(Severity.Off, config.Rules.IngForm);
        Assert.Equal(Severity.Error, config.Rules.ComplexVerb);
        Assert.Equal(Severity.Warn, config.Profiles[0].Rules!.PassiveVoice);
        Assert.Equal(Severity.Off, config.Profiles[0].Rules!.IngForm);
        Assert.Equal(Severity.Off, config.Profiles[1].Rules!.ComplexVerb);
    }

    /// <summary>
    ///     Test that a key that is repeated in the configuration is an error at the second occurrence.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_RepeatedKey_ThrowsWithPosition()
    {
        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.FromYaml(
            "rules:\n  max-words-descriptive: 30\n  max-words-descriptive: 31\n", "docs.yaml"));

        // Assert
        Assert.Equal(3, ex.Line);
        Assert.Equal(3, ex.Column);
        Assert.Contains("Duplicate key (line 3, column 3)", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a merge key is an error at the key, not an unknown key that is ignored.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_MergeKey_ThrowsWithPosition()
    {
        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.FromYaml(
            "shared: &s\n  max-words-procedure: 5\nrules:\n  <<: *s\n  max-words-descriptive: 30\n", "docs.yaml"));

        // Assert
        Assert.Equal(4, ex.Line);
        Assert.Equal(3, ex.Column);
        Assert.Contains("The merge key '<<' is not supported (line 4, column 3)", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a tag outside the Core schema, and a Core tag that does not match its value, are errors in the
    ///     configuration, at the tagged value.
    /// </summary>
    /// <param name="yaml">The configuration.</param>
    /// <param name="message">The reason in the message.</param>
    [Theory]
    [InlineData("rules:\n  max-words-procedure: !!timestamp 2001-12-14\n", "Encountered an unresolved tag 'tag:yaml.org,2002:timestamp' (line 2, column 24)")]
    [InlineData("rules:\n  max-words-procedure: !foo 5\n", "Encountered an unresolved tag '!foo' (line 2, column 24)")]
    [InlineData("rules:\n  allow-semicolons: !!bool yes\n", "The tag 'tag:yaml.org,2002:bool' does not match the value (line 2, column 21)")]
    [InlineData("rules:\n  max-words-procedure: !!int 1_000\n", "The tag 'tag:yaml.org,2002:int' does not match the value (line 2, column 24)")]
    [InlineData("rules:\n  max-words-procedure: 5\n  future-key: !!int abc\n", "The tag 'tag:yaml.org,2002:int' does not match the value (line 3, column 15)")]
    [InlineData("future-key: !!timestamp 2001-12-14\n", "Encountered an unresolved tag 'tag:yaml.org,2002:timestamp' (line 1, column 13)")]
    public void LintConfig_FromYaml_BadTag_ThrowsWithPosition(string yaml, string message)
    {
        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.FromYaml(yaml, "docs.yaml"));

        // Assert
        Assert.Contains(message, ex.Message, StringComparison.Ordinal);
        Assert.NotNull(ex.Line);
    }

    /// <summary>
    ///     Test that a tag on a value that fits it is accepted in the configuration, and does not convert the value.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_MatchingCoreTags_AreAccepted()
    {
        // Act
        var config = LintConfig.FromYaml(
            "rules:\n  max-words-procedure: !!int 12\n  allow-semicolons: !!bool true\ninclude: !!seq\n  - !!str 123\n");

        // Assert
        Assert.Equal(12, config.Rules.MaxWordsProcedure);
        Assert.True(config.Rules.AllowSemicolons);
        Assert.Equal(["123"], config.Include);
    }

    /// <summary>
    ///     Test that a key that the configuration does not know is ignored, even when its value is an alias with no
    ///     anchor.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_UnknownKey_IsIgnored()
    {
        // Act
        var config = LintConfig.FromYaml("future-key: *nothing\ninclude: [a.md]\n");

        // Assert
        Assert.Equal(["a.md"], config.Include);
    }

    /// <summary>
    ///     Test that a configuration of more than one YAML document is refused, with the position of the second.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_SecondDocument_ThrowsWithPosition()
    {
        // Act
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LintConfig.FromYaml("include: [a.md]\n---\ninclude: [b.md]\n", "docs.yaml"));

        // Assert
        Assert.Equal(2, ex.Line);
        Assert.Equal(1, ex.Column);
        Assert.Contains("more than one document", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a syntax error gives the reason and the one-based position in the message and in the exception.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_SyntaxError_MessageHasReasonAndOneBasedPosition()
    {
        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.FromYaml("include: [a.md\nexclude: x\n"));

        // Assert: the message ends with the line and column that the exception carries
        Assert.NotNull(ex.Line);
        Assert.NotNull(ex.Column);
        Assert.StartsWith("Failed to parse lint configuration YAML text: ", ex.Message, StringComparison.Ordinal);
        Assert.EndsWith($"(line {ex.Line}, column {ex.Column})", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a value of the wrong type is reported before a syntax error that comes later in the text.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_BadValueBeforeSyntaxError_ReportsTheBadValue()
    {
        // Act
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LintConfig.FromYaml("rules:\n  max-words-procedure: many\n  passive-voice: [\n"));

        // Assert
        Assert.Equal(2, ex.Line);
        Assert.Contains("max-words-procedure: many", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a configuration nested deeper than the fixed limit is refused with a position and does not
    ///     end the process.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_TooDeeplyNested_ThrowsWithPosition()
    {
        // Arrange: a hostile depth that would overflow the stack of a recursive reader
        var yaml = "include: " + new string('[', 100_000) + new string(']', 100_000);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.FromYaml(yaml));

        // Assert
        Assert.NotNull(ex.Line);
        Assert.NotNull(ex.Column);
    }

    /// <summary>
    ///     Test that aliases that expand to more nodes than the fixed limit are refused with a position.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_AliasBomb_ThrowsWithPosition()
    {
        // Arrange: each list holds ten references to the list before it
        var yaml = new System.Text.StringBuilder("a0: &a0 [x]\n");
        for (var level = 1; level <= 7; level++)
        {
            var references = string.Join(", ", Enumerable.Repeat($"*a{level - 1}", 10));
            yaml.Append(System.Globalization.CultureInfo.InvariantCulture, $"a{level}: &a{level} [{references}]\n");
        }

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintConfig.FromYaml(yaml.ToString()));

        // Assert
        Assert.NotNull(ex.Line);
        Assert.Contains("expand to more than 100,000 nodes", ex.Message, StringComparison.Ordinal);
    }
}
