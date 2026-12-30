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

using System.Reflection;
using System.Text;
using DemaConsulting.Ste100Mark.Core.Linting;
using SharpYaml;

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

/// <summary>
///     Unit tests for the YamlLoader and YamlBinder classes: the reading of YAML text into a tree, the fixed limits,
///     the order of failures, and the rules that turn scalars into the values of the configuration.
/// </summary>
public sealed class YamlLoaderTests
{
    /// <summary>
    ///     Reads a text and returns the root of its first document.
    /// </summary>
    private static YamlNode Root(string yaml) =>
        YamlLoader.Load(yaml).Root ?? throw new InvalidOperationException("The text has no content.");

    /// <summary>
    ///     Reads a text that is a mapping and returns the value of its first key.
    /// </summary>
    private static YamlNode FirstValue(string yaml) =>
        Assert.IsType<YamlMapping>(Root(yaml)).Pairs[0].Value;

    /// <summary>
    ///     Builds a text that is nested in flow sequences to the given number of levels.
    /// </summary>
    private static string Nested(int levels) => new string('[', levels) + new string(']', levels);

    /// <summary>
    ///     Test that the SharpYaml assembly in use is the expected package. The check names the package and does not tie
    ///     the test to one version; the behavior the OTS requirements rely on is covered by the other tests.
    /// </summary>
    [Fact]
    public void YamlLoader_SharpYamlAssembly_IsTheExpectedPackage()
    {
        // Act
        var assembly = typeof(YamlException).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        // Assert
        Assert.Equal("SharpYaml", assembly.GetName().Name);
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Test that an empty text has no root and no failure.
    /// </summary>
    [Fact]
    public void Load_EmptyText_HasNoRootAndNoFailure()
    {
        // Act
        var document = YamlLoader.Load(string.Empty);

        // Assert
        Assert.Null(document.Root);
        Assert.Null(document.Failure);
    }

    /// <summary>
    ///     Test that a comment-only text has no root.
    /// </summary>
    [Fact]
    public void Load_CommentOnlyText_HasNoRoot()
    {
        // Act
        var document = YamlLoader.Load("# only a comment\n");

        // Assert
        Assert.Null(document.Root);
    }

    /// <summary>
    ///     Test that a document marker with no content is an empty plain scalar, which reads as null.
    /// </summary>
    [Fact]
    public void Load_MarkerOnly_IsEmptyPlainScalarThatReadsAsNull()
    {
        // Act
        var root = Assert.IsType<YamlScalar>(Root("---\n"));

        // Assert
        Assert.Equal(string.Empty, root.Value);
        Assert.True(root.IsPlain);
        Assert.True(YamlBinder.IsNull(root));
    }

    /// <summary>
    ///     Test that a null text is refused.
    /// </summary>
    [Fact]
    public void Load_NullText_ThrowsArgumentNullException()
    {
        // Act and assert
        Assert.Throws<ArgumentNullException>(() => YamlLoader.Load(null!));
    }

    /// <summary>
    ///     Test that a mapping keeps its pairs in order, with the text of the scalars and their marks.
    /// </summary>
    [Fact]
    public void Load_Mapping_KeepsPairsInOrderWithMarks()
    {
        // Act
        var mapping = Assert.IsType<YamlMapping>(Root("first: one\nsecond: two\n"));

        // Assert: the pairs are in document order and the second value starts on the second line
        Assert.Equal(2, mapping.Pairs.Count);
        Assert.Equal("first", Assert.IsType<YamlScalar>(mapping.Pairs[0].Key).Value);
        var second = Assert.IsType<YamlScalar>(mapping.Pairs[1].Value);
        Assert.Equal("two", second.Value);
        Assert.Equal(1, second.Start.Line);
        Assert.Equal(8, second.Start.Column);
    }

    /// <summary>
    ///     Test that a position is turned into a one-based line and column in one place.
    /// </summary>
    [Fact]
    public void PositionOf_ZeroBasedMark_GivesOneBasedLineAndColumn()
    {
        // Act
        var (line, column) = YamlLoader.PositionOf(new Mark(0, 0, 0));

        // Assert
        Assert.Equal(1, line);
        Assert.Equal(1, column);
    }

    /// <summary>
    ///     Test that a key that a mapping holds twice is a failure at the second occurrence, whatever the style of
    ///     the keys and the values, and that the first occurrence is read before it.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="line">The line of the failure.</param>
    /// <param name="column">The column of the failure.</param>
    [Theory]
    [InlineData("a: 1\na: 2\n", 2, 1)]
    [InlineData("a: 1\nb: 2\n  # c\na: 3\n", 4, 1)]
    [InlineData("x:\n  a: 1\n  a: 2\n", 3, 3)]
    [InlineData("{a: 1, a: 2}\n", 1, 8)]
    [InlineData("a: 1\n\"a\": 2\n", 2, 1)]
    [InlineData("1: x\n\"1\": y\n", 2, 1)]
    [InlineData("~: x\n~: y\n", 2, 1)]
    [InlineData("a: 1\n? a\n: 2\n", 2, 3)]
    [InlineData("on: 1\non: 2\n", 2, 1)]
    [InlineData("- {a: 1, a: 2}\n", 1, 10)]
    [InlineData("k: &k a\nv: 1\n*k : 2\n*k : 3\n", 4, 1)]
    public void Load_RepeatedKey_IsAFailureAtTheSecondOccurrence(string yaml, int line, int column)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.NotNull(document.Failure);
        Assert.Equal("Duplicate key", document.Failure.Reason);
        Assert.Equal((line, column), YamlLoader.PositionOf(document.Failure.Start));
        Assert.Throws<YamlException>(document.ThrowIfFailed);
    }

    /// <summary>
    ///     Test that the same key in two mappings, or a key that is a different text, is not a repeated key.
    /// </summary>
    [Fact]
    public void Load_SameKeyInDifferentMappings_IsNotRepeated()
    {
        // Act
        var document = YamlLoader.Load("a: {x: 1}\nb: {x: 2}\nc: [{x: 1}, {x: 2}]\nA: 3\n");

        // Assert
        Assert.Null(document.Failure);
    }

    /// <summary>
    ///     Test that a repeated key is refused when a reader binds a configuration, and the values before it are bound
    ///     first.
    /// </summary>
    [Fact]
    public void Read_RepeatedKey_IsRaisedAsAYamlFailure()
    {
        // Act
        var ex = Assert.Throws<YamlException>(() =>
            YamlLoader.Read("rules:\n  max-words-procedure: 5\n  max-words-procedure: 6\n", LintConfigYaml.Read));

        // Assert
        Assert.IsNotType<YamlBindingException>(ex);
        Assert.Equal("Duplicate key", ex.Reason);
        Assert.Equal((3, 3), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a plain merge key is a failure at the key, wherever it is, with or without an alias.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="line">The line of the failure.</param>
    /// <param name="column">The column of the failure.</param>
    [Theory]
    [InlineData("base: &b\n  x: 1\nuse:\n  <<: *b\n", 4, 3)]
    [InlineData("<<: {x: 1}\n", 1, 1)]
    [InlineData("a: {<<: {x: 1}}\n", 1, 5)]
    [InlineData("- <<: x\n", 1, 3)]
    [InlineData("a: 1\n<<: [{x: 1}]\n", 2, 1)]
    public void Load_MergeKey_IsAFailureAtTheKey(string yaml, int line, int column)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.NotNull(document.Failure);
        Assert.Equal("The merge key '<<' is not supported", document.Failure.Reason);
        Assert.Equal((line, column), YamlLoader.PositionOf(document.Failure.Start));
    }

    /// <summary>
    ///     Test that a merge key is a failure when a reader binds a configuration, even where the key would be ignored
    ///     as an unknown key.
    /// </summary>
    [Fact]
    public void Read_MergeKey_IsNotSilentlyIgnored()
    {
        // Act
        var ex = Assert.Throws<YamlException>(() =>
            YamlLoader.Read("shared: &s\n  max-words-procedure: 5\nrules:\n  <<: *s\n", LintConfigYaml.Read));

        // Assert
        Assert.Contains("merge key", ex.Reason, StringComparison.Ordinal);
        Assert.Equal((4, 3), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a quoted or tagged <c>&lt;&lt;</c> is an ordinary text key, because only the plain one is a merge
    ///     key.
    /// </summary>
    [Fact]
    public void Load_QuotedOrTaggedMergeText_IsAnOrdinaryKey()
    {
        // Act
        var document = YamlLoader.Load("\"<<\": 1\n'<<' : 2\n");
        var tagged = YamlLoader.Load("!!str <<: 1\n");

        // Assert
        Assert.NotNull(document.Failure);
        Assert.Equal("Duplicate key", document.Failure.Reason);
        Assert.Null(tagged.Failure);
        Assert.Equal("<<", Assert.IsType<YamlScalar>(Assert.IsType<YamlMapping>(tagged.Root).Pairs[0].Key).Value);
    }

    /// <summary>
    ///     Test that an alias gives the node of its anchor.
    /// </summary>
    [Fact]
    public void Load_AnchorAndAlias_ShareTheAnchoredNode()
    {
        // Act
        var mapping = Assert.IsType<YamlMapping>(Root("a: &x [1, 2]\nb: *x\n"));

        // Assert
        Assert.Same(mapping.Pairs[0].Value, mapping.Pairs[1].Value);
    }

    /// <summary>
    ///     Test that an alias whose anchor does not come before it fails when a reader uses it.
    /// </summary>
    [Fact]
    public void Load_AliasWithoutAnchor_FailsWhenAReaderUsesIt()
    {
        // Arrange
        var value = FirstValue("a: *missing\n");

        // Act
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadString(value));

        // Assert
        Assert.Contains("*missing", ex.Reason, StringComparison.Ordinal);
        Assert.Equal((1, 4), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that an alias with no anchor in a key that nothing reads is not an error.
    /// </summary>
    [Fact]
    public void Load_AliasWithoutAnchorInIgnoredKey_IsNotAnError()
    {
        // Act
        var config = YamlLoader.Read("include: [a]\nignored: *missing\n", LintConfigYaml.Read);

        // Assert
        Assert.Equal(["a"], config!.Include);
    }

    /// <summary>
    ///     Test that an alias inside the collection it names fails when a reader uses it.
    /// </summary>
    [Fact]
    public void Load_AliasInsideItsOwnCollection_FailsWhenAReaderUsesIt()
    {
        // Act
        var ex = Assert.Throws<YamlBindingException>(() =>
            YamlLoader.Read("include: &x [a, *x]\n", LintConfigYaml.Read));

        // Assert
        Assert.Contains("inside the collection it names", ex.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a second document is a failure at the place where it starts, whatever it holds, and that a
    ///     document end marker alone does not make a second document.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="line">The line of the failure.</param>
    /// <param name="column">The column of the failure.</param>
    [Theory]
    [InlineData("a: 1\n---\nb: 2\n", 2, 1)]
    [InlineData("a: 1\n---\n", 2, 1)]
    [InlineData("a: 1\n...\n---\nb: 2\n", 3, 1)]
    [InlineData("---\na: 1\n---\n[unclosed\n", 3, 1)]
    [InlineData("a: &x 1\n---\nb: *x\n", 2, 1)]
    [InlineData("a: 1\n...\nb: 2\n", 3, 1)]
    public void Load_SecondDocument_FailsWhereItStarts(string yaml, int line, int column)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.NotNull(document.Root);
        Assert.NotNull(document.Failure);
        Assert.Equal("The YAML text holds more than one document", document.Failure.Reason);
        Assert.Equal((line, column), YamlLoader.PositionOf(document.Failure.Start));
    }

    /// <summary>
    ///     Test that a single document, with or without its start and end markers, loads.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    [Theory]
    [InlineData("a: 1\n")]
    [InlineData("---\na: 1\n")]
    [InlineData("---\na: 1\n...\n")]
    [InlineData("a: 1\n...\n")]
    public void Load_SingleDocument_Loads(string yaml)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.Null(document.Failure);
        Assert.IsType<YamlMapping>(document.Root);
    }

    /// <summary>
    ///     Test that a tag outside the Core schema is a failure at the tagged node, on a scalar, a sequence, a
    ///     mapping, or a key, whether or not a reader would use the value.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="tag">The tag in the message.</param>
    /// <param name="line">The line of the failure.</param>
    /// <param name="column">The column of the failure.</param>
    [Theory]
    [InlineData("a: !custom x\n", "!custom", 1, 4)]
    [InlineData("a: !!timestamp 2001-12-14\n", "tag:yaml.org,2002:timestamp", 1, 4)]
    [InlineData("a: !!binary aGVsbG8=\n", "tag:yaml.org,2002:binary", 1, 4)]
    [InlineData("a: !!set {x}\n", "tag:yaml.org,2002:set", 1, 4)]
    [InlineData("a: !!merge <<\n", "tag:yaml.org,2002:merge", 1, 4)]
    [InlineData("a: ! x\n", "!", 1, 4)]
    [InlineData("a: !foo [x]\n", "!foo", 1, 4)]
    [InlineData("a: !foo {x: y}\n", "!foo", 1, 4)]
    [InlineData("!foo a: 1\n", "!foo", 1, 1)]
    [InlineData("ignored: !!timestamp 2001-12-14\ninclude: [a]\n", "tag:yaml.org,2002:timestamp", 1, 10)]
    public void Load_TagOutsideCoreSchema_FailsAtTheNode(string yaml, string tag, int line, int column)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.NotNull(document.Failure);
        Assert.Equal($"Encountered an unresolved tag '{tag}'", document.Failure.Reason);
        Assert.Equal((line, column), YamlLoader.PositionOf(document.Failure.Start));
    }

    /// <summary>
    ///     Test that a Core tag on a value that is not of that type is a failure at the value, so a tag never
    ///     converts text.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    [Theory]
    [InlineData("a: !!int abc\n")]
    [InlineData("a: !!int 1.5\n")]
    [InlineData("a: !!int 1_000\n")]
    [InlineData("a: !!int 0b101\n")]
    [InlineData("a: !!int 010x\n")]
    [InlineData("a: !!int\n")]
    [InlineData("a: !!int ~\n")]
    [InlineData("a: !!bool yes\n")]
    [InlineData("a: !!bool on\n")]
    [InlineData("a: !!bool tRuE\n")]
    [InlineData("a: !!bool 1\n")]
    [InlineData("a: !!float abc\n")]
    [InlineData("a: !!float 1_0.5\n")]
    [InlineData("a: !!null x\n")]
    [InlineData("a: !!seq {x: y}\n")]
    [InlineData("a: !!seq x\n")]
    [InlineData("a: !!map [x]\n")]
    [InlineData("a: !!map x\n")]
    [InlineData("a: !!int [1]\n")]
    [InlineData("!!int abc: 1\n")]
    public void Load_CoreTagNotMatchingValue_FailsAtTheValue(string yaml)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.NotNull(document.Failure);
        Assert.Contains("does not match the value", document.Failure.Reason, StringComparison.Ordinal);
        Assert.StartsWith("The tag 'tag:yaml.org,2002:", document.Failure.Reason, StringComparison.Ordinal);
        Assert.Equal(yaml.StartsWith('!') ? (1, 1) : (1, 4), YamlLoader.PositionOf(document.Failure.Start));
    }

    /// <summary>
    ///     Test that a Core tag on a value that fits it is accepted, on a scalar, a sequence, a mapping, and a key,
    ///     and that the text is kept as written.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    [Theory]
    [InlineData("a: !!str 123\n")]
    [InlineData("a: !!str true\n")]
    [InlineData("a: !!str\n")]
    [InlineData("a: !!int 123\n")]
    [InlineData("a: !!int -7\n")]
    [InlineData("a: !!int 0o17\n")]
    [InlineData("a: !!int 0x1F\n")]
    [InlineData("a: !!bool true\n")]
    [InlineData("a: !!bool FALSE\n")]
    [InlineData("a: !!float 1.5\n")]
    [InlineData("a: !!float 3\n")]
    [InlineData("a: !!float .inf\n")]
    [InlineData("a: !!float -.INF\n")]
    [InlineData("a: !!float .NaN\n")]
    [InlineData("a: !!null ~\n")]
    [InlineData("a: !!null\n")]
    [InlineData("a: !!seq [x]\n")]
    [InlineData("a: !!map {x: y}\n")]
    [InlineData("!!str k: v\n")]
    [InlineData("a: !!seq\n  - x\n")]
    public void Load_CoreTagMatchingValue_Loads(string yaml)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.Null(document.Failure);
        Assert.NotNull(document.Root);
    }

    /// <summary>
    ///     Test that a Core tag never converts a value: the text is kept as written, except that a null stays null.
    /// </summary>
    [Fact]
    public void Load_CoreTag_KeepsTheTextAsWritten()
    {
        // Act
        var map = YamlBinder.ReadObjectValue(Root("a: !!int 0x1F\nb: !!bool True\nc: !!float .inf\nd: !!str true\ne: !!null ~\n"));

        // Assert
        var values = Assert.IsType<Dictionary<object, object?>>(map);
        Assert.Equal("0x1F", values["a"]);
        Assert.Equal("True", values["b"]);
        Assert.Equal(".inf", values["c"]);
        Assert.Equal("true", values["d"]);
        Assert.Null(values["e"]);
    }

    /// <summary>
    ///     Test that a bad value before a tag that is refused is reported first, in the order of the text.
    /// </summary>
    [Fact]
    public void Read_BadValueBeforeRefusedTag_RaisesTheBadValueFirst()
    {
        // Act
        var ex = Assert.Throws<YamlBindingException>(() =>
            YamlLoader.Read("rules:\n  passive-voice: bogus\n  ing-form: !!timestamp 2001-12-14\n", LintConfigYaml.Read));

        // Assert
        Assert.Equal((2, 18), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a refused tag is raised as a YAML failure, with its reason and position, when a reader binds a
    ///     configuration.
    /// </summary>
    [Fact]
    public void Read_RefusedTag_IsRaisedAsAYamlFailure()
    {
        // Act
        var ex = Assert.Throws<YamlException>(() =>
            YamlLoader.Read("rules:\n  max-words-procedure: !!int abc\n", LintConfigYaml.Read));

        // Assert
        Assert.Equal("The tag 'tag:yaml.org,2002:int' does not match the value", ex.Reason);
        Assert.Equal((2, 24), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a second document is a failure that follows the first document.
    /// </summary>
    [Fact]
    public void Load_SecondDocument_IsAFailureAtTheSecondDocument()
    {
        // Act
        var document = YamlLoader.Load("a: 1\n---\nb: 2\n");

        // Assert: the first document is read, and the failure is at the start of the second one
        Assert.NotNull(document.Root);
        Assert.NotNull(document.Failure);
        Assert.Contains("more than one document", document.Failure.Reason, StringComparison.Ordinal);
        Assert.Equal((2, 1), YamlLoader.PositionOf(document.Failure.Start));
        Assert.Throws<YamlException>(document.ThrowIfFailed);
    }

    /// <summary>
    ///     Test that a value that cannot be bound in the first document is reported before a second document.
    /// </summary>
    [Fact]
    public void Read_BadValueBeforeSecondDocument_RaisesTheBadValueFirst()
    {
        // Act
        var ex = Assert.Throws<YamlBindingException>(() =>
            YamlLoader.Read("rules:\n  max-words-procedure: bogus\n---\nb: 2\n", LintConfigYaml.Read));

        // Assert
        Assert.Equal((2, 24), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a text nested to the limit loads.
    /// </summary>
    [Fact]
    public void Load_NestingOfSixtyFourLevels_Loads()
    {
        // Act
        var document = YamlLoader.Load(Nested(YamlLoader.MaxNestingDepth));

        // Assert
        Assert.NotNull(document.Root);
        Assert.Null(document.Failure);
    }

    /// <summary>
    ///     Test that a text nested beyond the limit is a failure with a position, not a crash.
    /// </summary>
    [Fact]
    public void Load_NestingBeyondSixtyFourLevels_FailsWithPosition()
    {
        // Act: a hostile depth that would overflow the stack of a recursive reader
        var document = YamlLoader.Load(Nested(100_000));

        // Assert
        Assert.NotNull(document.Failure);
        Assert.True(YamlLoader.PositionOf(document.Failure.Start).Line >= 1);
    }

    /// <summary>
    ///     Test that aliases that expand to more nodes than the limit are a failure with a position.
    /// </summary>
    [Fact]
    public void Load_AliasExpansionBeyondTheLimit_FailsWithPosition()
    {
        // Arrange: each level holds ten references to the level before it, so seven levels expand to ten million nodes
        var text = new StringBuilder("a: &a0 [x]\n");
        for (var level = 1; level <= 7; level++)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"a{level}: &a{level} [");
            text.Append(string.Join(", ", Enumerable.Repeat($"*a{level - 1}", 10)));
            text.Append("]\n");
        }

        // Act
        var document = YamlLoader.Load(text.ToString());

        // Assert
        Assert.NotNull(document.Failure);
        Assert.Contains("expand to more than 100,000 nodes", document.Failure.Reason, StringComparison.Ordinal);
        Assert.True(YamlLoader.PositionOf(document.Failure.Start).Line > 1);
    }

    /// <summary>
    ///     Test that aliases that expand to fewer nodes than the limit load.
    /// </summary>
    [Fact]
    public void Load_AliasExpansionWithinTheLimit_Loads()
    {
        // Act
        var document = YamlLoader.Load("a: &a [x, y]\nb: [*a, *a, *a]\n");

        // Assert
        Assert.Null(document.Failure);
    }

    /// <summary>
    ///     Test that a syntax error is a failure that carries its position.
    /// </summary>
    [Fact]
    public void Load_SyntaxError_FailureCarriesPosition()
    {
        // Act
        var document = YamlLoader.Load("a: [1, 2\nb: 3\n");

        // Assert
        Assert.NotNull(document.Failure);
        Assert.True(YamlLoader.PositionOf(document.Failure.Start).Line >= 1);
    }

    /// <summary>
    ///     Test that a bad value that comes before a syntax error is reported before it, in the order of the text.
    /// </summary>
    [Fact]
    public void Read_BadValueBeforeSyntaxError_RaisesTheBadValueFirst()
    {
        // Act
        var ex = Assert.Throws<YamlBindingException>(() =>
            YamlLoader.Read("rules:\n  passive-voice: bogus\n  ing-form: [\n", LintConfigYaml.Read));

        // Assert
        Assert.Equal((2, 18), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a syntax error inside a list is raised once the items before it are bound.
    /// </summary>
    [Fact]
    public void Read_SyntaxErrorInsideList_RaisedAfterTheItemsBeforeIt()
    {
        // Act
        var ex = Assert.ThrowsAny<YamlException>(() => YamlLoader.Read("include: [a, b\nexclude: c\n", LintConfigYaml.Read));

        // Assert: the failure is the syntax error and not a binding error
        Assert.IsNotType<YamlBindingException>(ex);
    }

    /// <summary>
    ///     Test that a failure is described with its reason and its one-based position.
    /// </summary>
    [Fact]
    public void Describe_YamlException_GivesReasonAndOneBasedPosition()
    {
        // Arrange
        var failure = new YamlException(new Mark(5, 1, 3), new Mark(6, 1, 4), "Something is wrong");

        // Act
        var description = YamlLoader.Describe(failure);

        // Assert
        Assert.Equal("Something is wrong (line 2, column 4)", description);
    }

    /// <summary>
    ///     Test that another exception is described by its message.
    /// </summary>
    [Fact]
    public void Describe_OtherException_GivesTheMessage()
    {
        // Act
        var description = YamlLoader.Describe(new InvalidOperationException("Plain message"));

        // Assert
        Assert.Equal("Plain message", description);
    }

    /// <summary>
    ///     Test that the spellings of null are a plain scalar that is empty, a tilde, or null in three cases.
    /// </summary>
    /// <param name="text">The YAML text of the value.</param>
    [Theory]
    [InlineData("a:")]
    [InlineData("a: ~")]
    [InlineData("a: null")]
    [InlineData("a: Null")]
    [InlineData("a: NULL")]
    public void IsNull_NullSpellings_AreNull(string text)
    {
        // Act and assert
        Assert.True(YamlBinder.IsNull(FirstValue(text)));
    }

    /// <summary>
    ///     Test that a quoted scalar, and another spelling of null, are not null.
    /// </summary>
    /// <param name="text">The YAML text of the value.</param>
    [Theory]
    [InlineData("a: \"null\"")]
    [InlineData("a: '~'")]
    [InlineData("a: \"\"")]
    [InlineData("a: nULL")]
    [InlineData("a: none")]
    public void IsNull_QuotedOrOtherSpelling_IsNotNull(string text)
    {
        // Act and assert
        Assert.False(YamlBinder.IsNull(FirstValue(text)));
    }

    /// <summary>
    ///     Test that a flag is one of the six spellings of the Core schema.
    /// </summary>
    /// <param name="text">The text of the flag.</param>
    /// <param name="expected">The flag.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("TRUE", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("FALSE", false)]
    [InlineData("!!bool true", true)]
    [InlineData("!!bool False", false)]
    public void ReadBool_CoreSpelling_GivesTheFlag(string text, bool expected)
    {
        // Act
        var flag = YamlBinder.ReadBool(FirstValue($"a: {text}"));

        // Assert
        Assert.Equal(expected, flag);
    }

    /// <summary>
    ///     Test that the YAML 1.1 spellings of a flag, other cases of true and false, and a quoted or padded flag are
    ///     not flags, and neither is another text, with the position of the value.
    /// </summary>
    /// <param name="text">The text of the value.</param>
    [Theory]
    [InlineData("yes")]
    [InlineData("Yes")]
    [InlineData("YES")]
    [InlineData("no")]
    [InlineData("No")]
    [InlineData("NO")]
    [InlineData("on")]
    [InlineData("On")]
    [InlineData("ON")]
    [InlineData("off")]
    [InlineData("Off")]
    [InlineData("OFF")]
    [InlineData("y")]
    [InlineData("Y")]
    [InlineData("n")]
    [InlineData("N")]
    [InlineData("tRuE")]
    [InlineData("fALSE")]
    [InlineData("\"true\"")]
    [InlineData("'false'")]
    [InlineData("\" true\"")]
    [InlineData("!!bool \"true\"")]
    [InlineData("!!str true")]
    [InlineData("!!str false")]
    [InlineData("1")]
    [InlineData("maybe")]
    [InlineData("\"\"")]
    public void ReadBool_NotACoreSpelling_FailsAtTheValue(string text)
    {
        // Arrange
        var value = FirstValue($"a: {text}");

        // Act
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadBool(value));

        // Assert
        Assert.Contains("is not a valid YAML Boolean", ex.Reason, StringComparison.Ordinal);
        Assert.Equal((1, 4), YamlLoader.PositionOf(ex.Start));
        Assert.IsType<FormatException>(ex.InnerException);
    }

    /// <summary>
    ///     Test that a flag in a configuration written as YAML 1.1 is refused with the position of the value, and
    ///     that the Core spelling of the same flag is read.
    /// </summary>
    [Fact]
    public void LintConfig_FromYaml_Yaml11Flag_IsRefusedWithPosition()
    {
        // Act
        var config = LintConfig.FromYaml("rules:\n  allow-semicolons: true\n  allow-contractions: False\n");
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LintConfig.FromYaml("rules:\n  allow-semicolons: true\n  allow-contractions: yes\n"));

        // Assert
        Assert.True(config.Rules.AllowSemicolons);
        Assert.False(config.Rules.AllowContractions);
        Assert.Equal(3, ex.Line);
        Assert.Equal(23, ex.Column);
        Assert.Contains("is not a valid YAML Boolean", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a null or a mapping where a flag, a number, or a name belongs gives the default.
    /// </summary>
    /// <param name="text">The YAML text of the value.</param>
    [Theory]
    [InlineData("a:")]
    [InlineData("a: ~")]
    [InlineData("a: {x: y}")]
    public void ReadValueTypes_NullOrMapping_GiveTheDefault(string text)
    {
        // Arrange
        var value = FirstValue(text);

        // Act and assert
        Assert.False(YamlBinder.ReadBool(value));
        Assert.Equal(0, YamlBinder.ReadInt(value));
        Assert.Equal(Severity.Off, YamlBinder.ReadEnum<Severity>(value));
    }

    /// <summary>
    ///     Test that a whole number is an optional sign and decimal digits, written plain.
    /// </summary>
    /// <param name="text">The text of the number.</param>
    /// <param name="expected">The number.</param>
    [Theory]
    [InlineData("18", 18)]
    [InlineData("0", 0)]
    [InlineData("+7", 7)]
    [InlineData("-7", -7)]
    [InlineData("007", 7)]
    [InlineData("2147483647", int.MaxValue)]
    [InlineData("-2147483648", int.MinValue)]
    [InlineData("!!int 5", 5)]
    public void ReadInt_DecimalSpelling_GivesTheNumber(string text, int expected)
    {
        // Act
        var number = YamlBinder.ReadInt(FirstValue($"a: {text}"));

        // Assert
        Assert.Equal(expected, number);
    }

    /// <summary>
    ///     Test that the YAML 1.1 spellings of a number (underscores, binary, a base prefix, sexagesimal digits), a
    ///     quoted or padded number, and a number that is not decimal are not numbers.
    /// </summary>
    /// <param name="text">The text of the value.</param>
    [Theory]
    [InlineData("1_000")]
    [InlineData("1_0")]
    [InlineData("0x14")]
    [InlineData("0X14")]
    [InlineData("0b101")]
    [InlineData("0o17")]
    [InlineData("1:30")]
    [InlineData("\" 5 \"")]
    [InlineData("'5'")]
    [InlineData("\"5\"")]
    [InlineData("!!int \"5\"")]
    [InlineData("!!str 5")]
    [InlineData("!!float 5")]
    [InlineData("!!int 0x14")]
    [InlineData("!!int 0o17")]
    public void ReadInt_NotADecimalNumber_FailsAtTheValue(string text)
    {
        // Arrange
        var value = FirstValue($"a: {text}");

        // Act
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadInt(value));

        // Assert
        Assert.Contains("is not a valid YAML integer", ex.Reason, StringComparison.Ordinal);
        Assert.Equal((1, 4), YamlLoader.PositionOf(ex.Start));
        Assert.IsType<FormatException>(ex.InnerException);
    }

    /// <summary>
    ///     Test that a text that is not a whole number fails at the value, with the conversion failure inside.
    /// </summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("99999999999")]
    [InlineData("1e3")]
    [InlineData("true")]
    public void ReadInt_NotAWholeNumber_FailsAtTheValue(string text)
    {
        // Arrange
        var value = FirstValue($"a: {text}");

        // Act
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadInt(value));

        // Assert
        Assert.Equal((1, 4), YamlLoader.PositionOf(ex.Start));
        Assert.NotNull(ex.InnerException);
        Assert.Equal(ex.InnerException.Message, ex.Reason);
    }

    /// <summary>
    ///     Test that a number in a configuration written as octal, hexadecimal, binary, or with underscores is
    ///     refused with the position of the value, and that the decimal spelling is read.
    /// </summary>
    /// <param name="text">The text of the number.</param>
    [Theory]
    [InlineData("0x1F")]
    [InlineData("0b11")]
    [InlineData("1_0")]
    [InlineData("0o17")]
    public void LintConfig_FromYaml_NonDecimalNumber_IsRefusedWithPosition(string text)
    {
        // Act
        var config = LintConfig.FromYaml("rules:\n  max-words-procedure: 25\n  max-words-descriptive: 031\n");
        var ex = Assert.Throws<LintConfigurationException>(() =>
            LintConfig.FromYaml($"rules:\n  max-words-procedure: 25\n  max-words-descriptive: {text}\n"));

        // Assert: a leading zero is a decimal number in YAML 1.2, not octal
        Assert.Equal(25, config.Rules.MaxWordsProcedure);
        Assert.Equal(31, config.Rules.MaxWordsDescriptive);
        Assert.Equal(3, ex.Line);
        Assert.Equal(26, ex.Column);
        Assert.Contains("is not a valid YAML integer", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a number that may be absent is null for a null and a number otherwise.
    /// </summary>
    [Fact]
    public void ReadIntOrNull_NullAndNumber_GiveNullAndNumber()
    {
        // Act and assert
        Assert.Null(YamlBinder.ReadIntOrNull(FirstValue("a: ~")));
        Assert.Equal(5, YamlBinder.ReadIntOrNull(FirstValue("a: 5")));
        Assert.Null(YamlBinder.ReadBoolOrNull(FirstValue("a:")));
        Assert.True(YamlBinder.ReadBoolOrNull(FirstValue("a: true")));
        Assert.Null(YamlBinder.ReadEnumOrNull<Severity>(FirstValue("a: null")));
        Assert.Equal(Severity.Error, YamlBinder.ReadEnumOrNull<Severity>(FirstValue("a: error")));
    }

    /// <summary>
    ///     Test that a name of an enumeration member is read without regard to case, and a number is a member.
    ///     <c>off</c> is a name, as it is plain text in YAML 1.2.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="expected">The member.</param>
    [Theory]
    [InlineData("Error", Severity.Error)]
    [InlineData("error", Severity.Error)]
    [InlineData("ERROR", Severity.Error)]
    [InlineData("off", Severity.Off)]
    [InlineData("Off", Severity.Off)]
    [InlineData("OFF", Severity.Off)]
    [InlineData("warn", Severity.Warn)]
    [InlineData("\"off\"", Severity.Off)]
    [InlineData("'off'", Severity.Off)]
    [InlineData("\" warn\"", Severity.Warn)]
    [InlineData("!!str off", Severity.Off)]
    [InlineData("0", Severity.Off)]
    public void ReadEnum_Name_GivesTheMember(string text, Severity expected)
    {
        // Act
        var member = YamlBinder.ReadEnum<Severity>(FirstValue($"a: {text}"));

        // Assert
        Assert.Equal(expected, member);
    }

    /// <summary>
    ///     Test that a name that is no member fails at the value.
    /// </summary>
    [Fact]
    public void ReadEnum_UnknownName_FailsAtTheValue()
    {
        // Arrange
        var value = FirstValue("a: strict");

        // Act
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadEnum<Severity>(value));

        // Assert
        Assert.Contains("'strict'", ex.Reason, StringComparison.Ordinal);
        Assert.Equal((1, 4), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a text keeps the text of the scalar, however it looks, and a null is null.
    /// </summary>
    [Fact]
    public void ReadString_ScalarsOfEveryStyle_KeepTheirText()
    {
        // Act and assert
        Assert.Equal("123", YamlBinder.ReadString(FirstValue("a: 123")));
        Assert.Equal("true", YamlBinder.ReadString(FirstValue("a: true")));
        Assert.Equal("null", YamlBinder.ReadString(FirstValue("a: \"null\"")));
        Assert.Equal(string.Empty, YamlBinder.ReadString(FirstValue("a: \"\"")));
        Assert.Equal("it's", YamlBinder.ReadString(FirstValue("a: 'it''s'")));
        Assert.Equal("one\ntwo\n", YamlBinder.ReadString(FirstValue("a: |\n  one\n  two\n")));
        Assert.Null(YamlBinder.ReadString(FirstValue("a: ~")));
    }

    /// <summary>
    ///     Test that a sequence or a mapping where a text belongs fails at the value.
    /// </summary>
    /// <param name="text">The YAML text of the value.</param>
    [Theory]
    [InlineData("a: [x]")]
    [InlineData("a: {x: y}")]
    public void ReadString_SequenceOrMapping_FailsAtTheValue(string text)
    {
        // Arrange
        var value = FirstValue(text);

        // Act
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadString(value));

        // Assert
        Assert.Contains("Expected a scalar value", ex.Reason, StringComparison.Ordinal);
        Assert.Equal((1, 4), YamlLoader.PositionOf(ex.Start));
    }

    /// <summary>
    ///     Test that a mapping reader binds the keys it knows and ignores the others.
    /// </summary>
    [Fact]
    public void ReadObject_UnknownKeys_AreIgnored()
    {
        // Arrange
        var seen = new List<string>();
        var root = Root("known: 1\nother: 2\nthird: 3\n");

        // Act
        var isMapping = YamlBinder.ReadObject(root, (key, value) =>
        {
            if (key == "known")
            {
                seen.Add(YamlBinder.ReadString(value)!);
            }
        });

        // Assert
        Assert.True(isMapping);
        Assert.Equal(["1"], seen);
        Assert.False(YamlBinder.ReadObject(Root("~"), (_, _) => { }));
    }
    /// <summary>
    ///     Test that a key that is a sequence or a mapping is a failure at the key, so two equal collection keys cannot
    ///     pass as different keys, even inside a value that nothing reads.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="line">The line of the failure.</param>
    /// <param name="column">The column of the failure.</param>
    /// <param name="found">What the key is.</param>
    [Theory]
    [InlineData("? [a, b]\n: c\n", 1, 3, "a sequence")]
    [InlineData("? [x]\n: 1\n? [x]\n: 2\n", 1, 3, "a sequence")]
    [InlineData("? {a: b}\n: c\n", 1, 3, "a mapping")]
    [InlineData("ignored:\n  ? [x]\n  : 1\n  ? [x]\n  : 2\ninclude: [a]\n", 2, 5, "a sequence")]
    [InlineData("a: &k [x]\n*k : 1\n", 2, 1, "a sequence")]
    public void Load_CollectionKey_IsAFailureAtTheKey(string yaml, int line, int column, string found)
    {
        // Act
        var document = YamlLoader.Load(yaml);

        // Assert
        Assert.NotNull(document.Failure);
        Assert.Equal($"Expected a scalar key but found {found}", document.Failure.Reason);
        Assert.Equal((line, column), YamlLoader.PositionOf(document.Failure.Start));
    }

    /// <summary>
    ///     Test that a key that is a sequence stops the reading of a configuration, whatever the value it holds.
    /// </summary>
    [Fact]
    public void Read_CollectionKey_IsRaisedAsAYamlFailure()
    {
        // Act
        var ex = Assert.Throws<YamlException>(() => YamlLoader.Read("? [a, b]\n: c\n", root => YamlBinder.ReadMap(root, YamlBinder.ReadString)));

        // Assert
        Assert.Contains("scalar key", ex.Reason, StringComparison.Ordinal);
        Assert.Equal((1, 3), YamlLoader.PositionOf(ex.Start));
    }
    /// <summary>
    ///     Test that a key that is a null spelling keeps its text.
    /// </summary>
    [Fact]
    public void ReadMap_NullSpellingKey_KeepsItsText()
    {
        // Act
        var map = YamlBinder.ReadMap(Root("~: a\n1: b\n"), YamlBinder.ReadString);

        // Assert
        Assert.Equal(["~", "1"], map!.Keys);
    }

    /// <summary>
    ///     Test that a list keeps an item that is null as null, and fails for a scalar where a list belongs.
    /// </summary>
    [Fact]
    public void ReadStringList_NullItem_StaysNullAndScalarFails()
    {
        // Act
        var list = YamlBinder.ReadStringList(FirstValue("a: [x, ~, y]"));

        // Assert
        Assert.Equal(new string?[] { "x", null, "y" }, list);
        Assert.Null(YamlBinder.ReadStringList(FirstValue("a:")));
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadStringList(FirstValue("a: x")));
        Assert.Contains("Expected a sequence", ex.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a value of no known type keeps every scalar as its text, a sequence as a list, and a mapping as a
    ///     dictionary.
    /// </summary>
    [Fact]
    public void ReadObjectValue_NoKnownType_KeepsScalarsAsText()
    {
        // Act
        var value = YamlBinder.ReadObjectValue(FirstValue("a:\n  n: 123\n  f: true\n  z: ~\n  l: [x, 1]\n"));

        // Assert
        var map = Assert.IsType<Dictionary<object, object?>>(value);
        Assert.Equal("123", map["n"]);
        Assert.Equal("true", map["f"]);
        Assert.Null(map["z"]);
        Assert.Equal(new object?[] { "x", "1" }, Assert.IsType<List<object?>>(map["l"]));
    }

    /// <summary>
    ///     Test that a tag does not say what a scalar is where its type is not known: every scalar is its text.
    /// </summary>
    [Fact]
    public void ReadObjectValue_TaggedScalars_KeepTheirText()
    {
        // Act and assert
        Assert.Equal("5", YamlBinder.ReadObjectValue(FirstValue("a: !!int 5")));
        Assert.Equal("True", YamlBinder.ReadObjectValue(FirstValue("a: !!bool True")));
        Assert.Equal("1.5", YamlBinder.ReadObjectValue(FirstValue("a: !!float 1.5")));
        Assert.Equal(".inf", YamlBinder.ReadObjectValue(FirstValue("a: !!float .inf")));
        Assert.Equal("5", YamlBinder.ReadObjectValue(FirstValue("a: !!str 5")));
        Assert.Equal("~", YamlBinder.ReadObjectValue(FirstValue("a: !!str ~")));
        Assert.Equal(string.Empty, YamlBinder.ReadObjectValue(FirstValue("a: !!str")));
        Assert.Null(YamlBinder.ReadObjectValue(FirstValue("a: !!null ~")));
        Assert.Null(YamlBinder.ReadObjectValue(FirstValue("a: !!null")));
    }

    /// <summary>
    ///     Test that a tag outside the Core schema, or a Core tag that does not fit its value, stops the reading of a
    ///     text before any reader uses the value, where the type is known or not.
    /// </summary>
    /// <param name="text">The YAML text of the value.</param>
    [Theory]
    [InlineData("a: !custom x")]
    [InlineData("a: !!null x")]
    [InlineData("a: !!binary aGVsbG8=")]
    [InlineData("a: x\nb: !!timestamp 2001-12-14")]
    [InlineData("a: ! x")]
    public void Read_RefusedTag_StopsTheReading(string text)
    {
        // Act
        var typed = Assert.Throws<YamlException>(() =>
            YamlLoader.Read(text, root => YamlBinder.ReadMap(root, YamlBinder.ReadString)));
        var untyped = Assert.Throws<YamlException>(() =>
            YamlLoader.Read(text, root => YamlBinder.ReadMap(root, YamlBinder.ReadObjectValue)));

        // Assert
        Assert.True(
            typed.Reason.Contains("unresolved tag", StringComparison.Ordinal) ||
            typed.Reason.Contains("does not match the value", StringComparison.Ordinal));
        Assert.Equal(typed.Reason, untyped.Reason);
    }

    /// <summary>
    ///     Test that a mapping may be tagged as a map, where its type is known or not.
    /// </summary>
    [Fact]
    public void Read_MapTag_IsAccepted()
    {
        // Arrange
        var value = FirstValue("a: !!map {x: y}");

        // Act
        var untyped = YamlBinder.ReadObjectValue(value);
        var typed = YamlBinder.ReadMap(value, YamlBinder.ReadString);

        // Assert
        Assert.IsType<Dictionary<object, object?>>(untyped);
        Assert.Equal("y", Assert.Single(typed!).Value);
    }
    /// <summary>
    ///     Test that a tag on a null spelling reads as null only when it is the tag for null; a tag for text makes the
    ///     spelling a text, which is not a number.
    /// </summary>
    [Fact]
    public void IsNull_TaggedNullSpelling_HonorsTheTag()
    {
        // Act and assert
        Assert.Equal(0, YamlBinder.ReadInt(FirstValue("a: !!null ~")));
        Assert.True(YamlBinder.IsNull(FirstValue("a: !!null null")));
        Assert.False(YamlBinder.IsNull(FirstValue("a: !!str ~")));
        Assert.Equal("~", YamlBinder.ReadString(FirstValue("a: !!str ~")));
        Assert.Throws<YamlBindingException>(() => YamlBinder.ReadInt(FirstValue("a: !!str ~")));
    }
}
