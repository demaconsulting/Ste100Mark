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
///     Unit tests for the LintDictionary class.
/// </summary>
[Collection("Sequential")]
public class LintDictionaryTests
{
    /// <summary>
    ///     Test that loading with an all-defaults configuration includes the embedded illustrative
    ///     dictionary's entries.
    /// </summary>
    [Fact]
    public void Load_DefaultConfig_IncludesEmbeddedEntries()
    {
        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert: the embedded illustrative dictionary is non-empty and includes a known
        // single-sense, verb-only entry.
        Assert.NotEmpty(dictionary.Entries);
        Assert.True(dictionary.TryGetEntry("utilize", out var entry));
        var sense = Assert.Single(entry!.Senses);
        Assert.Equal(PartOfSpeech.Verb, sense.Pos);
        Assert.Contains("use", sense.Alternatives);
    }

    /// <summary>
    ///     Test that the embedded dictionary's multi-sense "impact" term exposes exactly two
    ///     senses with the expected part of speech and alternatives.
    /// </summary>
    [Fact]
    public void Load_MultiSenseEmbeddedTerm_IncludesBothSenses()
    {
        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert: "impact" has a noun sense (effect) and a verb sense (affect)
        Assert.True(dictionary.TryGetEntry("impact", out var entry));
        Assert.Equal(2, entry!.Senses.Count);

        var nounSense = Assert.Single(entry.Senses, s => s.Pos == PartOfSpeech.Noun);
        Assert.Contains("effect", nounSense.Alternatives);

        var verbSense = Assert.Single(entry.Senses, s => s.Pos == PartOfSpeech.Verb);
        Assert.Contains("affect", verbSense.Alternatives);
    }

    /// <summary>
    ///     Test that setting Dictionary.UseEmbedded=false excludes the embedded entries.
    /// </summary>
    [Fact]
    public void Load_UseEmbeddedFalse_ExcludesEmbeddedEntries()
    {
        // Arrange: configuration explicitly disabling the embedded dictionary
        var config = new LintConfig { Dictionary = new DictionaryConfig { UseEmbedded = false } };

        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());

        // Assert: verify expected behavior
        Assert.False(dictionary.TryGetEntry("utilize", out _));
    }

    /// <summary>
    ///     Test that the word-form switch defaults on and that allow/ignore spellings are retained.
    /// </summary>
    [Fact]
    public void Load_WordFormSettings_DefaultOnAndAllowedSpellingsRetained()
    {
        // Arrange: a config with an allowed and an ignored inflected spelling, and one with the switch off
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { Allow = ["performed"], Ignore = ["Performs"] }
        };
        var off = new LintConfig { Dictionary = new DictionaryConfig { MatchWordForms = false } };

        // Act: load both
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        var disabled = LintDictionary.Load(off, Directory.GetCurrentDirectory());

        // Assert: default on, spellings retained case-insensitively, switch off honored
        Assert.True(dictionary.MatchWordForms);
        Assert.True(dictionary.IsAllowedSpelling("PERFORMED"));
        Assert.True(dictionary.IsAllowedSpelling("performs"));
        Assert.False(dictionary.IsAllowedSpelling("performing"));
        Assert.False(disabled.MatchWordForms);
    }

    /// <summary>
    ///     Test that an inline disallow entry is added to the merged dictionary.
    /// </summary>
    [Fact]
    public void Load_InlineDisallowEntry_AddedToMergedDictionary()
    {
        // Arrange: an inline disallow entry not present in the embedded dictionary
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["gizmo"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["device"] }]
                }
            }
        };

        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());

        // Assert: verify expected behavior
        Assert.True(dictionary.TryGetEntry("gizmo", out var entry));
        var sense = Assert.Single(entry!.Senses);
        Assert.Contains("device", sense.Alternatives);
    }

    /// <summary>
    ///     Test that the resolver-only determiner role cannot become a dictionary sense role.
    /// </summary>
    [Fact]
    public void Load_InlineDeterminerRole_ThrowsClearConfigurationError()
    {
        // Arrange: attempt to configure resolver evidence as a dictionary sense
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["any"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Determiner }]
                }
            }
        };

        // Act / Assert: reject the resolver-only value with an actionable message
        var exception = Assert.Throws<LintConfigurationException>(
            () => LintDictionary.Load(config, Directory.GetCurrentDirectory()));
        Assert.Contains("resolver-only", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an inline disallow entry fully replaces an embedded entry's sense list with
    ///     the same term, including collapsing a multi-sense embedded term down to a single
    ///     inline-supplied sense ("last writer wins by term" semantics for the new sense-list
    ///     shape).
    /// </summary>
    [Fact]
    public void Load_InlineDisallowOverridesEmbeddedTerm_ReplacesAllSenses()
    {
        // Arrange: override the embedded two-sense "impact" entry with a single any-pos sense
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["impact"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["consequence"] }
                    ]
                }
            }
        };

        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());

        // Assert: the two-sense embedded entry is fully replaced by the single inline sense
        Assert.True(dictionary.TryGetEntry("impact", out var entry));
        var sense = Assert.Single(entry!.Senses);
        Assert.Equal(PartOfSpeech.Any, sense.Pos);
        Assert.Equal(["consequence"], sense.Alternatives);
    }

    /// <summary>
    ///     Test that an "allow" term removes a matching embedded entry from the merged dictionary.
    /// </summary>
    [Fact]
    public void Load_AllowListedTerm_RemovedFromMergedDictionary()
    {
        // Arrange: allow-list the embedded "utilize" term
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { Allow = ["utilize"] }
        };

        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());

        // Assert: verify expected behavior
        Assert.False(dictionary.TryGetEntry("utilize", out _));
    }

    /// <summary>
    ///     Test that an "ignore" term removes a matching embedded entry from the merged dictionary,
    ///     the same as "allow".
    /// </summary>
    [Fact]
    public void Load_IgnoreListedTerm_RemovedFromMergedDictionary()
    {
        // Arrange: ignore-list the embedded "utilize" term
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { Ignore = ["utilize"] }
        };

        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());

        // Assert: verify expected behavior
        Assert.False(dictionary.TryGetEntry("utilize", out _));
    }

    /// <summary>
    ///     Test that a project-supplied dictionary file's entries are merged in, overriding embedded
    ///     entries with the same term and adding new ones.
    /// </summary>
    [Fact]
    public void Load_ProjectDictionaryFile_MergedOverEmbedded()
    {
        // Arrange: a temporary project dictionary file overriding one term and adding another
        var tempDir = Directory.CreateTempSubdirectory("ste100mark-dict-test-");
        try
        {
            var dictFile = Path.Combine(tempDir.FullName, "project-dictionary.yaml");
            File.WriteAllText(
                dictFile,
                "utilize:\n  - pos: verb\n    alternatives: [employ]\n" +
                "froobnicate:\n  - pos: verb\n    alternatives: [configure]\n");

            var config = new LintConfig
            {
                Dictionary = new DictionaryConfig { File = "project-dictionary.yaml" }
            };

            // Act: execute the operation being tested
            var dictionary = LintDictionary.Load(config, tempDir.FullName);

            // Assert: verify expected behavior
            Assert.True(dictionary.TryGetEntry("utilize", out var utilizeEntry));
            var utilizeSense = Assert.Single(utilizeEntry!.Senses);
            Assert.Equal(["employ"], utilizeSense.Alternatives);
            Assert.True(dictionary.TryGetEntry("froobnicate", out var newEntry));
            var newSense = Assert.Single(newEntry!.Senses);
            Assert.Contains("configure", newSense.Alternatives);
        }
        finally
        {
            Directory.Delete(tempDir.FullName, true);
        }
    }

    /// <summary>
    ///     Test that an absolute dictionary file path is used as written, not combined with the
    ///     configuration directory.
    /// </summary>
    [Fact]
    public void Load_AbsoluteDictionaryFilePath_UsedAsIs()
    {
        // Arrange: a dictionary file in one folder, and a configuration directory in another
        var tempDir = Directory.CreateTempSubdirectory("ste100mark-dict-test-");
        try
        {
            var dictFile = Path.Combine(tempDir.FullName, "elsewhere", "absolute-dictionary.yaml");
            Directory.CreateDirectory(Path.GetDirectoryName(dictFile)!);
            File.WriteAllText(dictFile, "froobnicate:\n  - pos: verb\n    alternatives: [configure]\n");
            var configDirectory = Path.Combine(tempDir.FullName, "config");
            Directory.CreateDirectory(configDirectory);
            var config = new LintConfig
            {
                Dictionary = new DictionaryConfig { File = dictFile }
            };

            // Act
            var dictionary = LintDictionary.Load(config, configDirectory);

            // Assert: the entry from the file at the absolute path is in the dictionary
            Assert.True(dictionary.TryGetEntry("froobnicate", out _));
        }
        finally
        {
            Directory.Delete(tempDir.FullName, true);
        }
    }

    /// <summary>
    ///     Test that a missing project dictionary file throws LintConfigurationException.
    /// </summary>
    [Fact]
    public void Load_MissingProjectDictionaryFile_ThrowsLintConfigurationException()
    {
        // Arrange: configuration pointing at a dictionary file that does not exist
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { File = "does-not-exist.yaml" }
        };

        // Act & Assert
        var exception = Assert.Throws<LintConfigurationException>(() => LintDictionary.Load(config, Directory.GetCurrentDirectory()));
        Assert.EndsWith("does-not-exist.yaml", exception.FilePath, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a validation error in a project dictionary file carries the path of that file.
    /// </summary>
    [Fact]
    public void Load_ProjectDictionaryFileWithDeterminerRole_ExceptionCarriesFilePath()
    {
        // Arrange: a dictionary file whose sense uses the resolver-only determiner role
        var tempDir = Directory.CreateTempSubdirectory("ste100mark-dictionary-test-");
        try
        {
            var path = Path.Combine(tempDir.FullName, "bad-dictionary.yaml");
            File.WriteAllText(path, "any:\n  - pos: determiner\n    alternatives: [some]\n");
            var config = new LintConfig
            {
                Dictionary = new DictionaryConfig { File = "bad-dictionary.yaml" }
            };

            // Act
            var exception = Assert.Throws<LintConfigurationException>(() => LintDictionary.Load(config, tempDir.FullName));

            // Assert: the file is named in the metadata, and a validation error has no position
            Assert.Equal(path, exception.FilePath);
            Assert.Contains("resolver-only", exception.Message, StringComparison.Ordinal);
            Assert.Null(exception.Line);
            Assert.Null(exception.Column);
        }
        finally
        {
            tempDir.Delete(true);
        }
    }

    /// <summary>
    ///     Test that a dictionary file is read as strict YAML 1.2: a second document, a repeated key, a merge key, and
    ///     a tag outside the Core schema or not matching its value are errors with the position.
    /// </summary>
    /// <param name="content">The content of the dictionary file.</param>
    /// <param name="reason">The reason in the message.</param>
    /// <param name="line">The line of the problem.</param>
    [Theory]
    [InlineData("any:\n  - pos: adjective\n    alternatives: [some]\n---\nother: []\n", "The YAML text holds more than one document", 4)]
    [InlineData("any:\n  - pos: adjective\n    alternatives: [some]\nany:\n  - pos: adjective\n    alternatives: [all]\n", "Duplicate key", 4)]
    [InlineData("base: &b\n  - pos: adjective\n    alternatives: [some]\n<<: *b\n", "The merge key '<<' is not supported", 4)]
    [InlineData("any:\n  - pos: !!timestamp 2001-12-14\n    alternatives: [some]\n", "Encountered an unresolved tag 'tag:yaml.org,2002:timestamp'", 2)]
    [InlineData("any:\n  - pos: adjective\n    alternatives: !!int abc\n", "The tag 'tag:yaml.org,2002:int' does not match the value", 3)]
    public void Load_ProjectDictionaryFileNotStrictYaml12_ThrowsWithPosition(string content, string reason, int line)
    {
        // Arrange
        var tempDir = Directory.CreateTempSubdirectory("ste100mark-dictionary-test-");
        try
        {
            var path = Path.Combine(tempDir.FullName, "bad-dictionary.yaml");
            File.WriteAllText(path, content);
            var config = new LintConfig
            {
                Dictionary = new DictionaryConfig { File = "bad-dictionary.yaml" }
            };

            // Act
            var exception = Assert.Throws<LintConfigurationException>(() => LintDictionary.Load(config, tempDir.FullName));

            // Assert
            Assert.Equal(path, exception.FilePath);
            Assert.Equal(line, exception.Line);
            Assert.Contains(reason, exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            tempDir.Delete(true);
        }
    }

    /// <summary>
    ///     Test that a dictionary entry that is a YAML 1.1 flag word is a plain text key.
    /// </summary>
    [Fact]
    public void Load_ProjectDictionaryFileWithFlagWordKeys_ReadsThemAsWords()
    {
        // Arrange
        var tempDir = Directory.CreateTempSubdirectory("ste100mark-dictionary-test-");
        try
        {
            File.WriteAllText(
                Path.Combine(tempDir.FullName, "words.yaml"),
                "yes:\n  - pos: adverb\n    alternatives: [affirmative]\nno:\n  - pos: adverb\n    alternatives: [negative]\n");
            var config = new LintConfig
            {
                Dictionary = new DictionaryConfig { File = "words.yaml" }
            };

            // Act
            var dictionary = LintDictionary.Load(config, tempDir.FullName);

            // Assert
            Assert.True(dictionary.TryGetEntry("yes", out _));
            Assert.True(dictionary.TryGetEntry("no", out _));
        }
        finally
        {
            tempDir.Delete(true);
        }
    }

    /// <summary>
    ///     Test that TryGetEntry lookup is case-insensitive.
    /// </summary>
    [Fact]
    public void TryGetEntry_DifferentCasing_MatchesEntry()
    {
        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert: verify expected behavior
        Assert.True(dictionary.TryGetEntry("UTILIZE", out _));
    }

    /// <summary>
    ///     Test that the embedded dictionary was substantially expanded and has not accidentally
    ///     shrunk back toward its original small illustrative size.
    /// </summary>
    [Fact]
    public void Load_DefaultConfig_HasSubstantiallyExpandedEntryCount()
    {
        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert: the embedded dictionary has at least 300 entries
        Assert.True(
            dictionary.Entries.Count >= 300,
            $"Expected at least 300 embedded dictionary entries, found {dictionary.Entries.Count}.");
    }

    /// <summary>
    ///     Test that a new single-sense embedded term ("obtain") is loaded with its expected
    ///     verb-only sense and alternative.
    /// </summary>
    [Fact]
    public void Load_SingleSenseEmbeddedTerm_ObtainHasExpectedAlternative()
    {
        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert: "obtain" is a single-sense, verb-only entry suggesting "get"
        Assert.True(dictionary.TryGetEntry("obtain", out var entry));
        var sense = Assert.Single(entry!.Senses);
        Assert.Equal(PartOfSpeech.Verb, sense.Pos);
        Assert.Contains("get", sense.Alternatives);
    }

    /// <summary>
    ///     Test that a new multi-alternative embedded term ("aforementioned") exposes all three
    ///     configured alternatives for its single sense.
    /// </summary>
    [Fact]
    public void Load_MultiAlternativeEmbeddedTerm_AforementionedHasThreeAlternatives()
    {
        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert: "aforementioned" has one sense with three alternatives
        Assert.True(dictionary.TryGetEntry("aforementioned", out var entry));
        var sense = Assert.Single(entry!.Senses);
        Assert.Equal(["this", "that", "earlier"], sense.Alternatives);
    }

    /// <summary>
    ///     Test that the new multi-sense embedded term ("process") exposes both a noun sense and a
    ///     verb sense with distinct alternatives, exercising the POS-disambiguation schema beyond
    ///     the pre-existing "impact"/"function" examples.
    /// </summary>
    [Fact]
    public void Load_MultiSenseEmbeddedTerm_ProcessIncludesNounAndVerbSenses()
    {
        // Act: execute the operation being tested
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert: "process" has a noun sense (steps/method) and a verb sense (handle/deal with)
        Assert.True(dictionary.TryGetEntry("process", out var entry));
        Assert.Equal(2, entry!.Senses.Count);

        var nounSense = Assert.Single(entry.Senses, s => s.Pos == PartOfSpeech.Noun);
        Assert.Contains("steps", nounSense.Alternatives);

        var verbSense = Assert.Single(entry.Senses, s => s.Pos == PartOfSpeech.Verb);
        Assert.Contains("handle", verbSense.Alternatives);
    }

    /// <summary>
    ///     Test that a deprecated term becomes an any-sense entry whose alternative is the replacement.
    /// </summary>
    [Fact]
    public void Load_DeprecatedTerms_AddedAsAnySenseDisallowEntry()
    {
        // Arrange
        var deprecated = new[] { new DeprecatedTerm("Old Name", "New Name", "Legacy pages", "dep.yaml") };

        // Act
        var dictionary = LintDictionary.Load(
            new LintConfig { Dictionary = new DictionaryConfig { UseEmbedded = false } },
            Directory.GetCurrentDirectory(),
            deprecated);

        // Assert
        Assert.True(dictionary.TryGetEntry("old name", out var entry));
        var sense = Assert.Single(entry!.Senses);
        Assert.Equal(PartOfSpeech.Any, sense.Pos);
        Assert.Equal(["New Name"], sense.Alternatives);
        Assert.Equal("Used in: Legacy pages", sense.Note);
    }

    /// <summary>
    ///     Test that a deprecated term overrides an embedded entry with the same term.
    /// </summary>
    [Fact]
    public void Load_DeprecatedOverridesEmbeddedEntry()
    {
        // Arrange
        var deprecated = new[] { new DeprecatedTerm("utilize", "apply", null, "dep.yaml") };

        // Act
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory(), deprecated);

        // Assert
        Assert.True(dictionary.TryGetEntry("utilize", out var entry));
        Assert.Equal(["apply"], Assert.Single(entry!.Senses).Alternatives);
        Assert.True(dictionary.TryGetSource("utilize", out var source));
        Assert.Equal("dep.yaml", source);
    }

    /// <summary>
    ///     Test that the allow list still removes a deprecated term.
    /// </summary>
    [Fact]
    public void Load_DeprecatedTermInAllowList_Removed()
    {
        // Arrange
        var config = new LintConfig { Dictionary = new DictionaryConfig { UseEmbedded = false, Allow = ["Old Name"] } };
        var deprecated = new[] { new DeprecatedTerm("Old Name", "New Name", null, "dep.yaml") };

        // Act
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory(), deprecated);

        // Assert
        Assert.False(dictionary.TryGetEntry("Old Name", out _));
        Assert.False(dictionary.TryGetSource("Old Name", out _));
    }

    /// <summary>
    ///     Test that the source of an embedded entry and of an unknown term are reported correctly.
    /// </summary>
    [Fact]
    public void TryGetSource_EmbeddedAndUnknownTerms_ReportSourceOrNothing()
    {
        // Act
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());

        // Assert
        Assert.True(dictionary.TryGetSource("utilize", out var source));
        Assert.Equal("embedded default dictionary", source);
        Assert.False(dictionary.TryGetSource("zorbix", out _));
    }

    /// <summary>
    ///     Test that a contained scope refuses a dictionary file outside the roots, written as an absolute path
    ///     or with <c>..</c>, and that a trusted scope reads it.
    /// </summary>
    /// <param name="form">How the path is written: absolute or parent.</param>
    [Theory]
    [InlineData("absolute")]
    [InlineData("parent")]
    public void Load_ContainedScopeDictionaryOutsideRoots_ThrowsAndTrustedScopeLoads(string form)
    {
        // Arrange
        using var scratch = ScratchDirectory.Create("ste100mark-dict-confined-");
        var root = scratch.CreateFolder("root");
        var outside = scratch.WriteText("outside/dict.yaml", "froobnicate:\n  - pos: verb\n    alternatives: [configure]\n");
        var path = form == "absolute" ? outside : "../outside/dict.yaml";
        var config = new LintConfig { Dictionary = new DictionaryConfig { File = path } };
        using var contained = Scope.Contained(root, [root]);
        using var trusted = Scope.Trusted(root);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintDictionary.Load(config, root, null, contained));
        var dictionary = LintDictionary.Load(config, root, null, trusted);

        // Assert
        Assert.Contains(path, ex.Message, StringComparison.Ordinal);
        Assert.True(dictionary.TryGetEntry("froobnicate", out _));
    }

    /// <summary>
    ///     Test that a contained scope refuses a dictionary file through a folder link and a hard link.
    /// </summary>
    /// <param name="hardLink">Whether the link is a hard link instead of a link to a folder.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Load_ContainedScopeDictionaryThroughLink_Throws(bool hardLink)
    {
        // Arrange: a link inside the root to a dictionary outside it
        using var scratch = ScratchDirectory.Create("ste100mark-dict-confined-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/dict.yaml", "froobnicate:\n  - pos: verb\n    alternatives: [configure]\n");
        var folderLink = OperatingSystem.IsWindows() ? LinkKind.Junction : LinkKind.SymbolicLinkFolder;
        var kind = hardLink ? LinkKind.HardLink : folderLink;
        Assert.SkipUnless(scratch.CanCreateLink(kind, out var reason), reason);
        var created = hardLink
            ? scratch.TryCreateLink(kind, "root/hard.yaml", "outside/dict.yaml", out _, out var failure)
            : scratch.TryCreateLink(kind, "root/lnk", "outside", out _, out failure);
        Assert.SkipUnless(created, failure);
        var path = hardLink ? "hard.yaml" : "lnk/dict.yaml";
        var config = new LintConfig { Dictionary = new DictionaryConfig { File = path } };
        using var contained = Scope.Contained(root, [root]);

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => LintDictionary.Load(config, root, null, contained));
        Assert.Contains(path, ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a folder named as the dictionary file is reported as not found, as before.
    /// </summary>
    [Fact]
    public void Load_DictionaryFileIsFolder_ThrowsNotFound()
    {
        // Arrange
        using var scratch = ScratchDirectory.Create("ste100mark-dict-confined-");
        var root = scratch.CreateFolder("root");
        scratch.CreateFolder("root/dict.yaml");
        var config = new LintConfig { Dictionary = new DictionaryConfig { File = "dict.yaml" } };

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => LintDictionary.Load(config, root));
        Assert.Contains("was not found", ex.Message, StringComparison.Ordinal);
    }
}
