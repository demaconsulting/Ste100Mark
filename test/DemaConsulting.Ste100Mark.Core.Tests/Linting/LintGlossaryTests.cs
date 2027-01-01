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
using DemaConsulting.PartOfSpeech;
using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

/// <summary>
///     Unit tests for the LintGlossary class. Every fixture uses generic made-up terms.
/// </summary>
[Collection("Sequential")]
public sealed class LintGlossaryTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("ste100mark-glossary-test-");
    private readonly Scope _scope;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LintGlossaryTests"/> class.
    /// </summary>
    public LintGlossaryTests() => _scope = Scope.Trusted(_dir.FullName);

    /// <summary>
    ///     Removes the temporary directory.
    /// </summary>
    public void Dispose()
    {
        _scope.Dispose();
        _dir.Delete(true);
    }

    /// <summary>
    ///     Writes a file under the temporary directory and returns its full path.
    /// </summary>
    private string Write(string relative, string content)
    {
        var path = Path.Combine(_dir.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>
    ///     Writes <c>.ste100mark.yaml</c> with the given <c>dictionary:</c> body and loads the glossary.
    /// </summary>
    private LintGlossary Load(string dictionaryBody)
    {
        var configPath = Write(".ste100mark.yaml", "dictionary:\n" + dictionaryBody);
        var config = LintConfig.Load(configPath);
        return LintGlossary.Load(config, configPath, _scope);
    }

    /// <summary>
    ///     Test that a configuration without glossary keys gives an empty glossary.
    /// </summary>
    [Fact]
    public void Load_NoGlossaryConfig_ReturnsEmptyGlossary()
    {
        // Act
        var glossary = LintGlossary.Load(new LintConfig(), null, _scope);

        // Assert
        Assert.Empty(glossary.Terms);
        Assert.Empty(glossary.Deprecated);
        Assert.Null(glossary.Tagging);
    }

    /// <summary>
    ///     Test that an inline string entry is a definition-only noun.
    /// </summary>
    [Fact]
    public void Load_InlineStringEntry_DefaultsToNoun()
    {
        // Act
        var glossary = Load("  glossary:\n    Test Mode: A mode for testing.\n");

        // Assert
        var term = Assert.Single(glossary.Terms);
        Assert.Equal("Test Mode", term.Term);
        Assert.Equal("A mode for testing.", term.Definition);
        Assert.Equal(UposSet.Of(Upos.Noun), term.Pos);
        Assert.True(term.Visible);
        Assert.NotNull(glossary.Tagging);
    }

    /// <summary>
    ///     Test that an inline object entry exposes definition, pos, variants and visible.
    /// </summary>
    [Fact]
    public void Load_InlineObjectEntry_ReadsDefinitionPosVariantsVisible()
    {
        // Act
        var glossary = Load(
            "  glossary:\n    Product A:\n      definition: The first product.\n      pos: proper-noun\n" +
            "      variants: [Product As]\n      visible: false\n");

        // Assert
        var term = Assert.Single(glossary.Terms);
        Assert.Equal("The first product.", term.Definition);
        Assert.Equal(UposSet.Of(Upos.Propn), term.Pos);
        Assert.Equal(["Product As"], term.Variants);
        Assert.False(term.Visible);
    }

    /// <summary>
    ///     Test that a pos list maps to a tag set.
    /// </summary>
    [Fact]
    public void Load_PosList_MapsToUposSet()
    {
        // Act
        var glossary = Load("  glossary:\n    bleed:\n      definition: To release pressure.\n      pos: [Noun, verb]\n");

        // Assert
        Assert.Equal(UposSet.Of(Upos.Noun, Upos.Verb), Assert.Single(glossary.Terms).Pos);
    }

    /// <summary>
    ///     Test that an unsupported pos value is an error naming the term.
    /// </summary>
    [Theory]
    [InlineData("any")]
    [InlineData("determiner")]
    public void Load_InvalidPos_ThrowsNamingTerm(string pos)
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() =>
            Load($"  glossary:\n    Zorbix:\n      definition: A made-up term.\n      pos: {pos}\n"));
        Assert.Contains("Zorbix", ex.Message);
        Assert.Contains("pos", ex.Message);
    }

    /// <summary>
    ///     Test that an approved entry without a usable definition is an error naming the term and source.
    /// </summary>
    [Theory]
    [InlineData("Zorbix:\n")]
    [InlineData("Zorbix: \"\"\n")]
    [InlineData("Zorbix: \"   \"\n")]
    [InlineData("Zorbix: {}\n")]
    [InlineData("Zorbix:\n  pos: noun\n")]
    [InlineData("Zorbix:\n  definition: \"\"\n")]
    [InlineData("Zorbix:\n  definition: \"  \"\n")]
    [InlineData("Zorbix:\n  definition: \"\"\n  visible: false\n")]
    public void Load_ApprovedEntryWithoutDefinition_ThrowsNamingTermAndSource(string content)
    {
        // Arrange
        var path = Write("terms.yaml", content);

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: terms.yaml\n"));
        Assert.Contains("'Zorbix'", ex.Message);
        Assert.Contains(path, ex.Message);
        Assert.Contains("definition", ex.Message);
        Assert.Equal(path, ex.FilePath);
    }

    /// <summary>
    ///     Test that a definition that is not a string is reported as such, naming the term.
    /// </summary>
    [Theory]
    [InlineData("[one, two]")]
    [InlineData("{a: b}")]
    public void Load_NonStringDefinition_ThrowsMustBeString(string value)
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() =>
            Load($"  glossary:\n    Zorbix:\n      definition: {value}\n"));
        Assert.Contains("Zorbix", ex.Message);
        Assert.Contains("must be a string", ex.Message);
    }

    /// <summary>
    ///     Test that an inline entry without a definition is an error naming the term.
    /// </summary>
    [Fact]
    public void Load_InlineEntryWithoutDefinition_ThrowsNamingTerm()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary:\n    Zorbix: \"\"\n"));
        Assert.Contains("'Zorbix'", ex.Message);
        Assert.Contains("definition", ex.Message);
    }

    /// <summary>
    ///     Test that the glossary entry for the tagger receives the real definition.
    /// </summary>
    [Fact]
    public void Load_Definition_PassedToTaggerEntry()
    {
        // Act
        var glossary = Load("  glossary:\n    Zorbix:\n      definition: A made-up term.\n      pos: proper-noun\n");

        // Assert
        Assert.Equal("A made-up term.", Assert.Single(glossary.Terms).Definition);
        Assert.NotNull(glossary.Tagging);
        Assert.Equal("A made-up term.", Assert.Single(glossary.Tagging.Entries).Definition);
    }

    /// <summary>
    ///     Test that an unknown entry key is an error naming the term and key.
    /// </summary>
    [Fact]
    public void Load_UnknownEntryKey_ThrowsNamingTerm()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() =>
            Load("  glossary:\n    Zorbix:\n      hidden: false\n"));
        Assert.Contains("Zorbix", ex.Message);
        Assert.Contains("hidden", ex.Message);
    }

    /// <summary>
    ///     Test that glossary-file accepts both one path and a list.
    /// </summary>
    [Fact]
    public void Load_GlossaryFileScalarAndList_BothAccepted()
    {
        // Arrange
        Write("a.yaml", "Zorbix: A made-up term.\n");
        Write("b.yaml", "Acme Hub: A made-up place.\n");

        // Act
        var scalar = Load("  glossary-file: a.yaml\n");
        var list = Load("  glossary-file:\n    - a.yaml\n    - b.yaml\n");

        // Assert
        Assert.Single(scalar.Terms);
        Assert.Equal(2, list.Terms.Count);
    }

    /// <summary>
    ///     Test that a relative path resolves against the configuration directory, not the current one.
    /// </summary>
    [Fact]
    public void Load_RelativePath_ResolvesAgainstConfigDirectory()
    {
        // Arrange
        Write("docs/glossary/terms.yaml", "Zorbix: A made-up term.\n");

        // Act
        var glossary = Load("  glossary-file: docs/glossary/terms.yaml\n");

        // Assert
        Assert.Equal(Path.Combine(_dir.FullName, "docs", "glossary", "terms.yaml"), Assert.Single(glossary.Terms).Source);
    }

    /// <summary>
    ///     Test that an absolute path is used as is.
    /// </summary>
    [Fact]
    public void Load_AbsolutePath_IsUsedAsIs()
    {
        // Arrange
        var path = Write("elsewhere/terms.yaml", "Zorbix: A made-up term.\n");
        var config = new LintConfig { Dictionary = new DictionaryConfig { GlossaryFiles = [path] } };
        var unrelated = Path.Combine(_dir.FullName, "unrelated");
        Directory.CreateDirectory(unrelated);
        using var unrelatedScope = Scope.Trusted(unrelated);

        // Act
        var glossary = LintGlossary.Load(config, null, unrelatedScope);

        // Assert
        Assert.Equal(Path.GetFullPath(path), Assert.Single(glossary.Terms).Source);
    }

    /// <summary>
    ///     Test that a UNC-style path is not combined with the configuration directory (string-level
    ///     check; the share does not exist, so the failure must say unreachable).
    /// </summary>
    [Fact]
    public void Load_UncStylePath_IsResolvedWithoutCombiningWithConfigDirectory()
    {
        // Arrange
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { GlossaryFiles = [@"\\ste100mark-no-such-host\share\terms.yaml"] }
        };
        Assert.SkipUnless(OperatingSystem.IsWindows(), "UNC paths are a Windows concept.");

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintGlossary.Load(config, null, _scope));

        // Assert
        Assert.Contains("ste100mark-no-such-host", ex.Message);
        Assert.DoesNotContain(_dir.FullName, ex.Message);
        Assert.Contains("unreachable", ex.Message);
    }

    /// <summary>
    ///     Test that a glob merges all matched files.
    /// </summary>
    [Fact]
    public void Load_GlobPattern_MergesAllMatches()
    {
        // Arrange
        Write("g/one.yaml", "Zorbix: One.\n");
        Write("g/two.yaml", "Acme Hub: Two.\n");

        // Act
        var glossary = Load("  glossary-file: g/*.yaml\n");

        // Assert
        Assert.Equal(2, glossary.Terms.Count);
    }

    /// <summary>
    ///     Test that a glossary glob accepts the question mark and character-class wildcards.
    /// </summary>
    [Fact]
    public void Load_GlobWithQuestionMarkAndClass_MatchesFiles()
    {
        // Arrange
        Write("g/t1.yaml", "Zorbix: One.\n");
        Write("g/t2.yaml", "Acme Hub: Two.\n");
        Write("g/t3.yaml", "Quux Port: Three.\n");

        // Act
        var question = Load("  glossary-file: g/t?.yaml\n");
        var classed = Load("  glossary-file: g/t[12].yaml\n");

        // Assert
        Assert.Equal(3, question.Terms.Count);
        Assert.Equal(2, classed.Terms.Count);
    }

    /// <summary>
    ///     Test that a malformed glossary glob is a configuration error naming the pattern.
    /// </summary>
    [Fact]
    public void Load_MalformedGlob_ThrowsLintConfigurationException()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: 'g/**x/*.yaml'\n"));
        Assert.Contains("g/**x/*.yaml", ex.Message);
    }

    /// <summary>
    ///     Test that a glossary glob on an unreachable network share is reported as an error and
    ///     not as an empty match.
    /// </summary>
    [Fact]
    public void Load_UncGlobUnreachable_ThrowsError()
    {
        // Arrange
        Assert.SkipUnless(OperatingSystem.IsWindows(), "UNC paths are a Windows concept.");
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig { GlossaryFiles = [@"\\ste100mark-no-such-host\share\*.yaml"] }
        };

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintGlossary.Load(config, null, _scope));

        // Assert
        Assert.Contains("ste100mark-no-such-host", ex.Message);
    }

    /// <summary>
    ///     Test that a glob matching nothing is an error naming the pattern.
    /// </summary>
    [Fact]
    public void Load_GlobMatchingNothing_ThrowsNamingPattern()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: nothing/*.yaml\n"));
        Assert.Contains("nothing/*.yaml", ex.Message);
        Assert.Contains("matched no files", ex.Message);
    }

    /// <summary>
    ///     Test that a missing file in an existing directory is reported as not found.
    /// </summary>
    [Fact]
    public void Load_MissingFile_ThrowsNotFound()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: missing.yaml\n"));
        Assert.Contains("not found", ex.Message);
        Assert.Contains("missing.yaml", ex.Message);
    }

    /// <summary>
    ///     Test that a missing directory is reported as unreachable.
    /// </summary>
    [Fact]
    public void Load_MissingDirectory_ThrowsUnreachable()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: no-dir/terms.yaml\n"));
        Assert.Contains("unreachable", ex.Message);
    }

    /// <summary>
    ///     Test that a ${VAR} reference is expanded from the environment.
    /// </summary>
    [Fact]
    public void Load_EnvironmentVariable_IsExpanded()
    {
        // Arrange
        const string name = "STE100MARK_TEST_GLOSSARY_ROOT_A";
        Write("shared/terms.yaml", "Zorbix: A made-up term.\n");
        Environment.SetEnvironmentVariable(name, Path.Combine(_dir.FullName, "shared").Replace('\\', '/'));
        try
        {
            // Act
            var glossary = Load("  glossary-file: ${" + name + "}/terms.yaml\n");

            // Assert
            Assert.Single(glossary.Terms);
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    /// <summary>
    ///     Test that an undefined environment variable is an error naming the variable.
    /// </summary>
    [Fact]
    public void Load_UndefinedEnvironmentVariable_Throws()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() =>
            Load("  glossary-file: ${STE100MARK_TEST_UNDEFINED_VARIABLE}/terms.yaml\n"));
        Assert.Contains("STE100MARK_TEST_UNDEFINED_VARIABLE", ex.Message);
    }

    /// <summary>
    ///     Test that an empty file is valid and yields no terms.
    /// </summary>
    [Fact]
    public void Load_EmptyFile_YieldsNoTerms()
    {
        // Arrange
        Write("empty.yaml", "# nothing here\n");

        // Act
        var glossary = Load("  glossary-file: empty.yaml\n");

        // Assert
        Assert.Empty(glossary.Terms);
        Assert.Null(glossary.Tagging);
    }

    /// <summary>
    ///     Test that identical duplicates (case-insensitive, extra whitespace) are accepted in either order.
    /// </summary>
    [Theory]
    [InlineData("a.yaml", "b.yaml")]
    [InlineData("b.yaml", "a.yaml")]
    public void Load_IdenticalDuplicateAcrossFiles_Accepted(string first, string second)
    {
        // Arrange
        Write("a.yaml", "Test Mode: A mode.\n");
        Write("b.yaml", "test   mode: A mode.\n");

        // Act
        var glossary = Load($"  glossary-file: [{first}, {second}]\n");

        // Assert
        Assert.Single(glossary.Terms);
    }

    /// <summary>
    ///     Test that a whitespace-only difference in the term collapses to one term.
    /// </summary>
    [Fact]
    public void Load_DuplicateAfterWhitespaceNormalization_Deduplicated()
    {
        // Arrange
        Write("a.yaml", "Test Mode: A mode.\n");

        // Act
        var glossary = Load("  glossary:\n    \"Test  Mode\": A mode.\n  glossary-file: a.yaml\n");

        // Assert
        Assert.Equal("Test Mode", Assert.Single(glossary.Terms).Term);
    }

    /// <summary>
    ///     Test that any differing field between two files is a conflict naming the term and both paths.
    /// </summary>
    [Theory]
    [InlineData("Zorbix: One.\n", "Zorbix: Two.\n", "definition")]
    [InlineData("Zorbix:\n  definition: One.\n  pos: noun\n", "Zorbix:\n  definition: One.\n  pos: verb\n", "pos")]
    [InlineData("Zorbix:\n  definition: One.\n  variants: [Zorbixes]\n", "Zorbix:\n  definition: One.\n  variants: [Zorbixen]\n", "variants")]
    [InlineData("Zorbix:\n  definition: One.\n  visible: true\n", "Zorbix:\n  definition: One.\n  visible: false\n", "visible")]
    public void Load_DifferingField_Throws(string contentA, string contentB, string field)
    {
        // Arrange
        var a = Write("a.yaml", contentA);
        var b = Write("b.yaml", contentB);

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: [a.yaml, b.yaml]\n"));
        Assert.Contains("'Zorbix'", ex.Message);
        Assert.Contains(field, ex.Message);
        Assert.Contains(a, ex.Message);
        Assert.Contains(b, ex.Message);
    }

    /// <summary>
    ///     Test that the conflict message does not depend on the order the files are listed.
    /// </summary>
    [Fact]
    public void Load_ConflictOrderIndependent_SameMessage()
    {
        // Arrange
        Write("a.yaml", "Zorbix: One.\n");
        Write("b.yaml", "Zorbix: Two.\n");

        // Act
        var forward = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: [a.yaml, b.yaml]\n"));
        var backward = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: [b.yaml, a.yaml]\n"));

        // Assert
        Assert.Equal(forward.Message, backward.Message);
    }

    /// <summary>
    ///     Test that a term both approved and deprecated is a conflict.
    /// </summary>
    [Fact]
    public void Load_TermBothApprovedAndDeprecated_Throws()
    {
        // Arrange
        Write("terms.yaml", "Zorbix: A made-up term.\n");
        Write("dep.yaml", "zorbix:\n  use: Acme Hub\n");

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() =>
            Load("  glossary-file: terms.yaml\n  deprecated-file: dep.yaml\n"));
        Assert.Contains("both approved", ex.Message);
        Assert.Contains("deprecated", ex.Message);
        Assert.Contains("Zorbix", ex.Message);
    }

    /// <summary>
    ///     Test that the visible flag is read as one of the six Core schema spellings, written plain, in an inline
    ///     entry; <c>bool.TryParse</c> spellings such as <c>tRuE</c>, a padded, quoted, or text-tagged flag, and the YAML
    ///     1.1 spellings are refused.
    /// </summary>
    /// <param name="spelling">The text of the flag.</param>
    /// <param name="accepted">Whether the flag is read.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("TRUE", true)]
    [InlineData("false", true)]
    [InlineData("False", true)]
    [InlineData("FALSE", true)]
    [InlineData("tRuE", false)]
    [InlineData("fALSE", false)]
    [InlineData("yes", false)]
    [InlineData("no", false)]
    [InlineData("on", false)]
    [InlineData("off", false)]
    [InlineData("\" true\"", false)]
    [InlineData("\"true\"", false)]
    [InlineData("'false'", false)]
    [InlineData("!!str true", false)]
    [InlineData("!!bool \"true\"", false)]
    public void Load_VisibleFlag_IsACoreBoolean(string spelling, bool accepted)
    {
        // Act
        var body = $"  glossary:\n    Zorbix:\n      definition: A made-up term.\n      visible: {spelling}\n";

        // Assert
        if (accepted)
        {
            Assert.Contains("Zorbix", Load(body).GetAllowedTerms());
        }
        else
        {
            var ex = Assert.Throws<LintConfigurationException>(() => Load(body));
            Assert.Contains("is not a valid YAML Boolean", ex.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>
    ///     Test that the visible flag of an entry in a glossary file is a plain Core boolean too.
    /// </summary>
    /// <param name="spelling">The text of the flag.</param>
    [Theory]
    [InlineData("\"true\"")]
    [InlineData("!!str false")]
    [InlineData("yes")]
    public void Load_VisibleFlagInGlossaryFile_IsACoreBoolean(string spelling)
    {
        // Arrange
        var path = Write("terms.yaml", $"Zorbix:\n  definition: A made-up term.\n  visible: {spelling}\n");

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: terms.yaml\n"));

        // Assert
        Assert.Equal(path, ex.FilePath);
        Assert.Equal(3, ex.Line);
        Assert.Contains("is not a valid YAML Boolean", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a glossary file is read as strict YAML 1.2: a second document, a repeated key, a merge key, and
    ///     a tag outside the Core schema or not matching its value are errors with the position, and a term that is
    ///     a YAML 1.1 flag word is a plain text key.
    /// </summary>
    /// <param name="content">The content of the glossary file.</param>
    /// <param name="reason">The reason in the message.</param>
    /// <param name="line">The line of the problem.</param>
    [Theory]
    [InlineData("Zorbix: One.\n---\nAcme Hub: Two.\n", "The YAML text holds more than one document", 2)]
    [InlineData("Zorbix: One.\nZorbix: Two.\n", "Duplicate key", 2)]
    [InlineData("base: &b One.\n<<: *b\n", "The merge key '<<' is not supported", 2)]
    [InlineData("Zorbix: !!timestamp 2001-12-14\n", "Encountered an unresolved tag 'tag:yaml.org,2002:timestamp'", 1)]
    [InlineData("Zorbix: !!int abc\n", "The tag 'tag:yaml.org,2002:int' does not match the value", 1)]
    public void Load_GlossaryFileNotStrictYaml12_ThrowsWithPosition(string content, string reason, int line)
    {
        // Arrange
        var path = Write("terms.yaml", content);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: terms.yaml\n"));

        // Assert
        Assert.Equal(path, ex.FilePath);
        Assert.Equal(line, ex.Line);
        Assert.Contains(reason, ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that terms that are YAML 1.1 flag words are plain text keys, and a tag that matches its value keeps
    ///     the text of the value.
    /// </summary>
    [Fact]
    public void Load_TermsThatAreYaml11FlagWords_ArePlainTextKeys()
    {
        // Arrange
        Write("terms.yaml", "on: A switch position.\noff: Another switch position.\ny: A letter.\nZorbix: !!str 123\n");

        // Act
        var glossary = Load("  glossary-file: terms.yaml\n");

        // Assert
        Assert.Equal(["Zorbix", "off", "on", "y"], glossary.Terms.Select(t => t.Term).Order(StringComparer.Ordinal).ToList());
        Assert.Equal("123", glossary.Terms.Single(t => t.Term == "Zorbix").Definition);
    }

    /// <summary>
    ///     Test that an invisible term is still tagged and allowed.
    /// </summary>
    [Fact]
    public void Load_InvisibleTerm_StillTaggedAndAllowed()
    {
        // Act
        var glossary = Load("  glossary:\n    Zorbix:\n      definition: A made-up term.\n      visible: false\n");

        // Assert
        Assert.NotNull(glossary.Tagging);
        Assert.Contains("Zorbix", glossary.GetAllowedTerms());
    }

    /// <summary>
    ///     Test that allowed phrases include multi-word terms and variants, hidden entries included.
    /// </summary>
    [Fact]
    public void GetAllowedPhrases_ReturnsMultiWordTermsAndVariantsIncludingHidden()
    {
        // Act
        var glossary = Load(
            "  glossary:\n    Test Mode:\n      definition: A made-up mode.\n      variants: [Acme Mode]\n" +
            "    Hidden Zorbix:\n      definition: A made-up term.\n      visible: false\n");

        // Assert
        var phrases = glossary.GetAllowedPhrases();
        Assert.Contains("Test Mode", phrases);
        Assert.Contains("Acme Mode", phrases);
        Assert.Contains("Hidden Zorbix", phrases);
    }

    /// <summary>
    ///     Test that single-word terms are not allowed phrases.
    /// </summary>
    [Fact]
    public void GetAllowedPhrases_SingleWordTerms_Excluded()
    {
        // Act
        var glossary = Load("  glossary:\n    Zorbix:\n      definition: A made-up term.\n      variants: [Zorbixes]\n");

        // Assert
        Assert.Empty(glossary.GetAllowedPhrases());
    }

    /// <summary>
    ///     Test that a deprecated file maps use and where.
    /// </summary>
    [Fact]
    public void Load_DeprecatedFile_MapsUseAndWhere()
    {
        // Arrange
        Write("dep.yaml", "Old Name:\n  use: New Name\n  where: Legacy pages\n");

        // Act
        var glossary = Load("  deprecated-file: dep.yaml\n");

        // Assert
        var term = Assert.Single(glossary.Deprecated);
        Assert.Equal("Old Name", term.Term);
        Assert.Equal("New Name", term.Use);
        Assert.Equal("Legacy pages", term.Where);
    }

    /// <summary>
    ///     Test that a deprecated entry without use is an error.
    /// </summary>
    [Fact]
    public void Load_DeprecatedMissingUse_Throws()
    {
        // Arrange
        Write("dep.yaml", "Old Name:\n  where: Legacy pages\n");

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  deprecated-file: dep.yaml\n"));
        Assert.Contains("'use'", ex.Message);
    }

    /// <summary>
    ///     Test that a validation error in a deprecated-terms file carries the path of that file.
    /// </summary>
    [Fact]
    public void Load_DeprecatedMissingUse_ExceptionCarriesFilePath()
    {
        // Arrange
        var path = Write("dep.yaml", "Old Name:\n  where: Legacy pages\n");

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  deprecated-file: dep.yaml\n"));

        // Assert: the file is known; a validation error has no YAML position
        Assert.Equal(path, ex.FilePath);
        Assert.Null(ex.Line);
        Assert.Null(ex.Column);
    }

    /// <summary>
    ///     Test that a validation error in an inline glossary entry carries the path of the
    ///     configuration file.
    /// </summary>
    [Fact]
    public void Load_InlineEntryWithoutDefinition_ExceptionCarriesConfigurationFilePath()
    {
        // Arrange
        var configPath = Path.Combine(_dir.FullName, ".ste100mark.yaml");

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary:\n    Zorbix: \"\"\n"));

        // Assert
        Assert.Equal(configPath, ex.FilePath);
    }

    /// <summary>
    ///     Test that a term that is an effective dictionary key is a conflict naming the source.
    /// </summary>
    [Fact]
    public void ValidateAgainst_TermIsDictionaryKey_ThrowsNamingTermAndSource()
    {
        // Arrange: "utilize" is an entry of the embedded dictionary
        var glossary = Load("  glossary:\n    utilize: A made-up meaning.\n");
        var dictionary = LintDictionary.Load(new LintConfig(), _dir.FullName);

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => glossary.ValidateAgainst(dictionary));
        Assert.Contains("'utilize'", ex.Message);
        Assert.Contains("embedded default dictionary", ex.Message);
    }

    /// <summary>
    ///     Test that a variant that is a dictionary key is a conflict.
    /// </summary>
    [Fact]
    public void ValidateAgainst_VariantIsDictionaryKey_Throws()
    {
        // Arrange
        var glossary = Load("  glossary:\n    utilise:\n      definition: A made-up meaning.\n      variants: [utilize]\n");
        var dictionary = LintDictionary.Load(new LintConfig(), _dir.FullName);

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => glossary.ValidateAgainst(dictionary));
        Assert.Contains("variant 'utilize'", ex.Message);
    }

    /// <summary>
    ///     Test that a term removed by allow is not a dictionary key and so does not conflict.
    /// </summary>
    [Fact]
    public void ValidateAgainst_TermRemovedByAllow_NoConflict()
    {
        // Arrange
        var configPath = Write(
            ".ste100mark.yaml",
            "dictionary:\n  allow: [utilize]\n  glossary:\n    utilize: A made-up meaning.\n");
        var config = LintConfig.Load(configPath);
        var glossary = LintGlossary.Load(config, configPath, _scope);
        var dictionary = LintDictionary.Load(config, _dir.FullName, glossary.Deprecated);

        // Act / Assert
        glossary.ValidateAgainst(dictionary);
    }

    /// <summary>
    ///     Test that the glossary mode setting reaches the package glossary options.
    /// </summary>
    [Theory]
    [InlineData("hard", GlossaryMode.Hard)]
    [InlineData("soft", GlossaryMode.Soft)]
    public void Load_HardAndSoftMode_PassedToGlossaryOptions(string mode, GlossaryMode expected)
    {
        // Act
        var glossary = Load($"  glossary-mode: {mode}\n  glossary:\n    Zorbix: A made-up term.\n");

        // Assert
        Assert.Equal(expected, glossary.Tagging!.Options.Mode);
    }

    /// <summary>
    ///     Test that a package rejection is wrapped with the term name.
    /// </summary>
    [Fact]
    public void Load_PackageRejectsEntry_WrappedWithTermName()
    {
        // Act / Assert: a variant with a different token count is rejected by the package
        var ex = Assert.Throws<LintConfigurationException>(() =>
            Load("  glossary:\n    Test Mode:\n      definition: A mode for testing.\n      variants: [Test]\n"));
        Assert.Contains("Test Mode", ex.Message);
    }

    /// <summary>
    ///     Test that two entries claiming the same surface form are reported with both term names.
    /// </summary>
    [Fact]
    public void Load_DuplicateFormAcrossEntries_ThrowsNamingBothTerms()
    {
        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() =>
            Load("  glossary:\n    Product A:\n      definition: The first product.\n      variants: [Gadget One]\n    Product B:\n      definition: The second product.\n      variants: [gadget  one]\n"));
        Assert.Contains("Product A", ex.Message);
        Assert.Contains("Product B", ex.Message);
    }

    /// <summary>
    ///     Test that a file that exists but cannot be opened is reported as unreachable, not missing.
    /// </summary>
    [Fact]
    public void Load_LockedFile_ThrowsUnreachable()
    {
        // Arrange: make opening the file fail. Windows locks are mandatory, so an exclusive handle blocks the read.
        // Unix locks are only advisory and a read ignores them, so remove the read permission instead.
        var path = Path.Combine(_dir.FullName, "locked.yaml");
        File.WriteAllText(path, "A Term: Something\n");
        FileStream? hold = null;
        if (OperatingSystem.IsWindows())
        {
            hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        else
        {
            File.SetUnixFileMode(path, UnixFileMode.None);
            var readable = true;
            try
            {
                using var probe = new FileStream(path, FileMode.Open, FileAccess.Read);
            }
            catch (UnauthorizedAccessException)
            {
                readable = false;
            }

            // A privileged user (for example root) still reads the file, so the condition cannot be produced
            Assert.SkipWhen(readable, "The file is still readable; running as a privileged user.");
        }

        using var holdGuard = hold;

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => Load("  glossary-file: locked.yaml\n"));
        Assert.Contains("unreachable", ex.Message);
        Assert.DoesNotContain("not found", ex.Message);
    }

    /// <summary>
    ///     Test that a contained scope refuses a glossary or deprecated-terms file outside the roots (absolute, with
    ///     <c>..</c>, a glob) and a glossary path with an environment variable, each with a message that names it.
    /// </summary>
    /// <param name="deprecated">Whether the path is a deprecated-terms file instead of a glossary file.</param>
    /// <param name="form">How the path is written: absolute, parent, glob, or variable.</param>
    [Theory]
    [InlineData(false, "absolute")]
    [InlineData(false, "parent")]
    [InlineData(false, "glob")]
    [InlineData(false, "variable")]
    [InlineData(true, "absolute")]
    [InlineData(true, "parent")]
    [InlineData(true, "glob")]
    [InlineData(true, "variable")]
    public void Load_ContainedScopeFileOutsideRoots_ThrowsNamingPath(bool deprecated, string form)
    {
        // Arrange: a file outside the only root of a contained scope
        using var scratch = ScratchDirectory.Create("ste100mark-glossary-confined-");
        var root = scratch.CreateFolder("root");
        var content = deprecated ? "old thing:\n  use: new thing\n" : "Zorbix: A made-up term.\n";
        var outside = scratch.WriteText("outside/x.yaml", content);
        var path = form switch
        {
            "absolute" => outside,
            "parent" => "../outside/x.yaml",
            "glob" => "../outside/*.yaml",
            _ => "${STE100MARK_GLOSSARY_TEST_UNDEFINED}/x.yaml"
        };
        var config = ConfigWith(deprecated, path);
        using var scope = Scope.Contained(root, [root]);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintGlossary.Load(config, null, scope, root));

        // Assert: the message names the path, or the variable for a reference
        Assert.Contains(form == "variable" ? "STE100MARK_GLOSSARY_TEST_UNDEFINED" : "outside", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a contained scope refuses a glossary or deprecated-terms file through a folder link and a
    ///     hard link, and that the links are read through by a trusted scope.
    /// </summary>
    /// <param name="deprecated">Whether the path is a deprecated-terms file instead of a glossary file.</param>
    /// <param name="hardLink">Whether the link is a hard link instead of a link to a folder.</param>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Load_ContainedScopeFileThroughLink_ThrowsAndTrustedScopeReads(bool deprecated, bool hardLink)
    {
        // Arrange: a link inside the root to content outside it
        using var scratch = ScratchDirectory.Create("ste100mark-glossary-confined-");
        var root = scratch.CreateFolder("root");
        scratch.WriteText("outside/x.yaml", deprecated ? "old thing:\n  use: new thing\n" : "Zorbix: A made-up term.\n");
        var folderLink = OperatingSystem.IsWindows() ? LinkKind.Junction : LinkKind.SymbolicLinkFolder;
        var kind = hardLink ? LinkKind.HardLink : folderLink;
        Assert.SkipUnless(scratch.CanCreateLink(kind, out var reason), reason);
        var created = hardLink
            ? scratch.TryCreateLink(kind, "root/hard.yaml", "outside/x.yaml", out _, out var failure)
            : scratch.TryCreateLink(kind, "root/lnk", "outside", out _, out failure);
        Assert.SkipUnless(created, failure);
        var path = hardLink ? "hard.yaml" : "lnk/x.yaml";
        var config = ConfigWith(deprecated, path);
        using var contained = Scope.Contained(root, [root]);
        using var trusted = Scope.Trusted(root);

        // Act
        var ex = Assert.Throws<LintConfigurationException>(() => LintGlossary.Load(config, null, contained, root));
        var glossary = LintGlossary.Load(config, null, trusted, root);

        // Assert: the contained scope named the path; the trusted scope read the file
        Assert.Contains(path, ex.Message, StringComparison.Ordinal);
        Assert.Equal(1, deprecated ? glossary.Deprecated.Count : glossary.Terms.Count);
    }

    /// <summary>
    ///     Test that a relative path resolves against the configuration folder, not the base of the scope, and that the
    ///     scope judges the resolved file: a parent path that lands inside the roots is read, and one that leaves them is refused.
    /// </summary>
    [Fact]
    public void Load_ContainedScopeWithBaseAboveConfigDirectory_AnchorsRelativePathsAtConfigDirectory()
    {
        // Arrange: the scope base is the project root, and the configuration folder is below it
        using var scratch = ScratchDirectory.Create("ste100mark-glossary-confined-");
        var root = scratch.CreateFolder("root");
        var configDirectory = scratch.CreateFolder("root/config");
        scratch.WriteText("root/shared/terms.yaml", "Zorbix: A made-up term.\n");
        scratch.WriteText("outside/terms.yaml", "Gadget: A made-up device.\n");
        using var scope = Scope.Contained(root, [root]);

        // Act
        var inside = LintGlossary.Load(ConfigWith(false, "../shared/terms.yaml"), null, scope, configDirectory);
        var insideGlob = LintGlossary.Load(ConfigWith(false, "../shared/*.yaml"), null, scope, configDirectory);
        var ex = Assert.Throws<LintConfigurationException>(
            () => LintGlossary.Load(ConfigWith(false, "../../outside/terms.yaml"), null, scope, configDirectory));

        // Assert
        Assert.Equal("Zorbix", Assert.Single(inside.Terms).Term);
        Assert.Equal("Zorbix", Assert.Single(insideGlob.Terms).Term);
        Assert.Contains("outside", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a trusted scope expands an environment variable in a glossary path, as before.
    /// </summary>
    [Fact]
    public void Load_TrustedScopeEnvironmentVariable_IsExpanded()
    {
        // Arrange
        const string variable = "STE100MARK_GLOSSARY_TEST_DIR";
        Write("vars/terms.yaml", "Zorbix: A made-up term.\n");
        var original = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, Path.Combine(_dir.FullName, "vars"));
        try
        {
            // Act
            var glossary = LintGlossary.Load(ConfigWith(false, "${" + variable + "}/terms.yaml"), null, _scope);

            // Assert
            Assert.Equal("Zorbix", Assert.Single(glossary.Terms).Term);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
    }

    /// <summary>
    ///     Test that a name longer than 255 characters is refused with a configuration error that names the path.
    /// </summary>
    [Fact]
    public void Load_OverlongNameSegment_ThrowsLintConfigurationException()
    {
        // Arrange
        var name = new string('a', 300) + ".yaml";

        // Act / Assert
        var ex = Assert.Throws<LintConfigurationException>(() => LintGlossary.Load(ConfigWith(false, name), null, _scope));
        Assert.Contains("refused", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Builds a configuration that names one glossary or deprecated-terms path.
    /// </summary>
    private static LintConfig ConfigWith(bool deprecated, string path)
    {
        var config = new LintConfig();
        (deprecated ? config.Dictionary.DeprecatedFiles : config.Dictionary.GlossaryFiles).Add(path);
        return config;
    }
}
