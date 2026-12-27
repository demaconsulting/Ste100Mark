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
    ///     Test that the SharpYaml assembly in use is the reviewed version, which is the exact pin of the library
    ///     project.
    /// </summary>
    [Fact]
    public void YamlLoader_SharpYamlAssembly_IsTheReviewedVersion()
    {
        // Act
        var version = typeof(YamlException).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        // Assert: a different version has to be reviewed, with its OTS evidence, before this test changes
        Assert.NotNull(version);
        Assert.StartsWith("3.19.1", version, StringComparison.Ordinal);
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
    ///     Test that a key that is repeated stays in the mapping, and the last value wins when it is bound.
    /// </summary>
    [Fact]
    public void Load_RepeatedKey_KeepsBothPairsAndTheLastValueWins()
    {
        // Arrange
        var root = Root("a: 1\na: 2\n");

        // Act
        var map = YamlBinder.ReadMap(root, YamlBinder.ReadInt);

        // Assert
        Assert.Equal(2, Assert.IsType<YamlMapping>(root).Pairs.Count);
        Assert.Equal(2, Assert.Single(map!).Value);
    }

    /// <summary>
    ///     Test that a merge key is an ordinary key and is not applied.
    /// </summary>
    [Fact]
    public void Load_MergeKey_IsAnOrdinaryKey()
    {
        // Arrange
        var root = Root("base: &b\n  x: 1\nuse:\n  <<: *b\n");

        // Act
        var use = YamlBinder.ReadMap(root, node => YamlBinder.ReadObjectValue(node))!["use"];

        // Assert: the key is kept as it was written, and nothing was merged into the mapping
        var map = Assert.IsType<Dictionary<object, object?>>(use);
        Assert.Equal("<<", Assert.Single(map).Key);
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
    ///     Test that a flag may be written as true, false, yes, no, on, off, y, or n, in either case.
    /// </summary>
    /// <param name="text">The text of the flag.</param>
    /// <param name="expected">The flag.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("TRUE", true)]
    [InlineData("yes", true)]
    [InlineData("Yes", true)]
    [InlineData("on", true)]
    [InlineData("ON", true)]
    [InlineData("y", true)]
    [InlineData("Y", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("no", false)]
    [InlineData("NO", false)]
    [InlineData("off", false)]
    [InlineData("n", false)]
    public void ReadBool_Spelling_GivesTheFlag(string text, bool expected)
    {
        // Act
        var flag = YamlBinder.ReadBool(FirstValue($"a: {text}"));

        // Assert
        Assert.Equal(expected, flag);
    }

    /// <summary>
    ///     Test that a quoted flag is read like an unquoted one.
    /// </summary>
    [Fact]
    public void ReadBool_QuotedText_IsReadLikeUnquoted()
    {
        // Act and assert
        Assert.True(YamlBinder.ReadBool(FirstValue("a: \"yes\"")));
    }

    /// <summary>
    ///     Test that a text that is not a flag fails at the value, with the line and column of the value.
    /// </summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData("1")]
    [InlineData("maybe")]
    [InlineData("\"\"")]
    public void ReadBool_NotAFlag_FailsAtTheValue(string text)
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
    ///     Test that a flag that is tagged as text is a flag only when it is true or false.
    /// </summary>
    [Fact]
    public void ReadBool_TaggedAsText_IsStrict()
    {
        // Act and assert
        Assert.True(YamlBinder.ReadBool(FirstValue("a: !!str true")));
        Assert.Throws<YamlBindingException>(() => YamlBinder.ReadBool(FirstValue("a: !!str yes")));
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
    ///     Test that a whole number may have a sign, underscores, a base prefix, or sexagesimal digits.
    /// </summary>
    /// <param name="text">The text of the number.</param>
    /// <param name="expected">The number.</param>
    [Theory]
    [InlineData("18", 18)]
    [InlineData("0", 0)]
    [InlineData("+7", 7)]
    [InlineData("-7", -7)]
    [InlineData("1_000", 1000)]
    [InlineData("0x14", 20)]
    [InlineData("0b101", 5)]
    [InlineData("010", 8)]
    [InlineData("1:30", 90)]
    [InlineData("\" 5 \"", 5)]
    [InlineData("'5'", 5)]
    [InlineData("!!int 5", 5)]
    public void ReadInt_Spelling_GivesTheNumber(string text, int expected)
    {
        // Act
        var number = YamlBinder.ReadInt(FirstValue($"a: {text}"));

        // Assert
        Assert.Equal(expected, number);
    }

    /// <summary>
    ///     Test that a text that is not a whole number fails at the value, with the conversion failure inside.
    /// </summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("018")]
    [InlineData("0o17")]
    [InlineData("99999999999")]
    [InlineData("1e3")]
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
    ///     Test that a number that may be absent is null for a null and a number otherwise.
    /// </summary>
    [Fact]
    public void ReadIntOrNull_NullAndNumber_GiveNullAndNumber()
    {
        // Act and assert
        Assert.Null(YamlBinder.ReadIntOrNull(FirstValue("a: ~")));
        Assert.Equal(5, YamlBinder.ReadIntOrNull(FirstValue("a: 5")));
        Assert.Null(YamlBinder.ReadBoolOrNull(FirstValue("a:")));
        Assert.True(YamlBinder.ReadBoolOrNull(FirstValue("a: on")));
        Assert.Null(YamlBinder.ReadEnumOrNull<Severity>(FirstValue("a: null")));
        Assert.Equal(Severity.Error, YamlBinder.ReadEnumOrNull<Severity>(FirstValue("a: error")));
    }

    /// <summary>
    ///     Test that a name of an enumeration member is read without regard to case, and a number is a member.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="expected">The member.</param>
    [Theory]
    [InlineData("Error", Severity.Error)]
    [InlineData("error", Severity.Error)]
    [InlineData("ERROR", Severity.Error)]
    [InlineData("\" warn\"", Severity.Warn)]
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
    ///     Test that a mapping reader binds the keys it knows, ignores the others, and lets the last value win.
    /// </summary>
    [Fact]
    public void ReadObject_UnknownAndRepeatedKeys_AreIgnoredAndTheLastValueWins()
    {
        // Arrange
        var seen = new List<string>();
        var root = Root("known: 1\nother: 2\nknown: 3\n");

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
        Assert.Equal(["1", "3"], seen);
        Assert.False(YamlBinder.ReadObject(Root("~"), (_, _) => { }));
    }

    /// <summary>
    ///     Test that a key that is a sequence is refused.
    /// </summary>
    [Fact]
    public void ReadMap_KeyIsASequence_FailsAtTheKey()
    {
        // Arrange
        var root = Root("? [a, b]\n: c\n");

        // Act
        var ex = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadMap(root, YamlBinder.ReadString));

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
    ///     Test that a tag says what a scalar is where its type is not known.
    /// </summary>
    [Fact]
    public void ReadObjectValue_TaggedScalars_AreReadAsTheirType()
    {
        // Act and assert
        Assert.Equal(5, YamlBinder.ReadObjectValue(FirstValue("a: !!int 5")));
        Assert.True(Assert.IsType<bool>(YamlBinder.ReadObjectValue(FirstValue("a: !!bool yes"))));
        Assert.Equal(1.5, YamlBinder.ReadObjectValue(FirstValue("a: !!float 1.5")));
        Assert.Equal(double.PositiveInfinity, YamlBinder.ReadObjectValue(FirstValue("a: !!float .inf")));
        Assert.Equal("5", YamlBinder.ReadObjectValue(FirstValue("a: !!str 5")));
        Assert.Equal(new DateTime(2001, 12, 14, 0, 0, 0, DateTimeKind.Unspecified), YamlBinder.ReadObjectValue(FirstValue("a: !!timestamp 2001-12-14")));
        Assert.Null(YamlBinder.ReadObjectValue(FirstValue("a: !!int")));
    }

    /// <summary>
    ///     Test that a tag outside the accepted set fails at the value, where the type is known or not.
    /// </summary>
    /// <param name="text">The YAML text of the value.</param>
    [Theory]
    [InlineData("a: !custom x")]
    [InlineData("a: !!null x")]
    [InlineData("a: !!binary aGVsbG8=")]
    [InlineData("a: !!seq [x]")]
    [InlineData("a: ! x")]
    public void Read_UnacceptedTag_FailsAtTheValue(string text)
    {
        // Arrange
        var value = FirstValue(text);

        // Act
        var typed = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadString(value));
        var untyped = Assert.Throws<YamlBindingException>(() => YamlBinder.ReadObjectValue(value));

        // Assert
        Assert.Contains("unresolved tag", typed.Reason, StringComparison.Ordinal);
        Assert.Contains("unresolved tag", untyped.Reason, StringComparison.Ordinal);
        Assert.Equal((1, 4), YamlLoader.PositionOf(typed.Start));
    }

    /// <summary>
    ///     Test that a mapping may be tagged as a map where its type is not known, and not where it is.
    /// </summary>
    [Fact]
    public void Read_MapTag_IsAcceptedOnlyWhereTheTypeIsNotKnown()
    {
        // Arrange
        var value = FirstValue("a: !!map {x: y}");

        // Act
        var untyped = YamlBinder.ReadObjectValue(value);

        // Assert
        Assert.IsType<Dictionary<object, object?>>(untyped);
        Assert.Throws<YamlBindingException>(() => YamlBinder.ReadMap(value, YamlBinder.ReadString));
    }

    /// <summary>
    ///     Test that a tag on a null spelling still reads as null.
    /// </summary>
    [Fact]
    public void ReadInt_TaggedNull_GivesZero()
    {
        // Act and assert
        Assert.Equal(0, YamlBinder.ReadInt(FirstValue("a: !!int ~")));
        Assert.Equal(0, YamlBinder.ReadInt(FirstValue("a: !!str ~")));
    }
}
