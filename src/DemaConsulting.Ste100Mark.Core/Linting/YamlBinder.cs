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

using System.Globalization;
using System.Text.RegularExpressions;
using SharpYaml;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Turns the nodes that <see cref="YamlLoader"/> reads into the values the lint configuration, the dictionary
///     files, and the glossary files expect.
/// </summary>
/// <remarks>
///     <para>
///     The text has been read as strict YAML 1.2 with the Core schema (see <see cref="YamlLoader"/>), so a tag
///     never converts a value and these readers do not look at it, except to honor it: a plain <c>~</c>,
///     <c>null</c> (in any of its three spellings), or empty value is null (the default for a number, a flag, or a
///     name) unless it is tagged as text; a flag is a plain <c>true</c>, <c>false</c>, <c>True</c>,
///     <c>False</c>, <c>TRUE</c>, or <c>FALSE</c>, and a number is a plain decimal integer, each with no tag or its
///     own tag (a quoted or padded value, a tag for text, <c>yes</c>, <c>on</c>, <c>010</c> as octal, <c>0x14</c>,
///     and <c>1_000</c> are not one); a name of an enumeration member is matched without regard to case, so
///     <c>passive-voice: off</c> is a name, as <c>off</c> is plain text in YAML 1.2; and a key that no property
///     has is ignored. A value that is untyped (a glossary entry, or a path or a list of paths) keeps every scalar
///     as its text.
///     </para>
///     <para>
///     A value of the wrong shape or of text that cannot be converted is a <see cref="YamlBindingException"/> at
///     the position of the value.
///     </para>
/// </remarks>
internal static partial class YamlBinder
{
    /// <summary>
    ///     Longest scalar text that a message quotes.
    /// </summary>
    private const int MaxQuotedTextLength = 40;

    /// <summary>
    ///     Tells whether a node is a null: a plain scalar that is empty, <c>~</c>, <c>null</c>, <c>Null</c>, or
    ///     <c>NULL</c>, with no tag or the tag for null.
    /// </summary>
    /// <remarks>
    ///     Every reader asks this first, so it is where an alias with no anchor before it fails.
    /// </remarks>
    /// <param name="node">The node.</param>
    /// <returns><see langword="true"/> when the node is a null.</returns>
    /// <exception cref="YamlBindingException">The node is an alias with no anchor before it.</exception>
    internal static bool IsNull(YamlNode node)
    {
        Require(node);
        return node is YamlScalar { IsPlain: true, Tag: null or YamlLoader.NullTag } scalar
               && scalar.Value is "" or "~" or "null" or "Null" or "NULL";
    }

    /// <summary>
    ///     Reads a mapping.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The mapping, or <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is neither a mapping nor a null.</exception>
    internal static YamlMapping? ReadMapping(YamlNode node)
    {
        if (IsNull(node))
        {
            return null;
        }

        return node as YamlMapping ?? throw Error(node, $"Expected a mapping but found {Describe(node)}");
    }

    /// <summary>
    ///     Enumerates the pairs of a mapping whose key is a scalar, in order, with the key as text.
    /// </summary>
    /// <remarks>
    ///     The loader refuses a key that a mapping holds twice, so no key is listed more than once.
    /// </remarks>
    /// <param name="mapping">The mapping.</param>
    /// <returns>The key text and the value of each pair.</returns>
    /// <exception cref="YamlBindingException">
    ///     A key is an alias that cannot be resolved.
    /// </exception>
    internal static IEnumerable<(string Key, YamlNode Value)> Pairs(YamlMapping mapping)
    {
        foreach (var pair in mapping.Pairs)
        {
            // The loader has refused a key that is a collection, and Require an alias that cannot be resolved
            Require(pair.Key);
            yield return (((YamlScalar)pair.Key).Value, pair.Value);
        }

        // The YAML ended inside the mapping: every pair that was read has been bound, so the failure is next
        if (mapping.Failure is not null)
        {
            throw mapping.Failure;
        }
    }

    /// <summary>
    ///     Reads a mapping of a fixed shape: each key that the reader names is bound and every other key is
    ///     ignored.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="read">Binds the value of one key; it is given the key and the value.</param>
    /// <returns><see langword="true"/> when the node is a mapping; <see langword="false"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is not a mapping or a null, or a key is not a scalar.</exception>
    internal static bool ReadObject(YamlNode node, Action<string, YamlNode> read)
    {
        var mapping = ReadMapping(node);
        if (mapping is null)
        {
            return false;
        }

        foreach (var (key, value) in Pairs(mapping))
        {
            read(key, value);
        }

        return true;
    }

    /// <summary>
    ///     Reads a mapping into a dictionary, with a reader for the value of each key.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="node">The node.</param>
    /// <param name="readValue">Reads the value of one key.</param>
    /// <returns>The dictionary; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is not a mapping or a null, or a key is not a scalar.</exception>
    internal static Dictionary<string, TValue>? ReadMap<TValue>(YamlNode node, Func<YamlNode, TValue> readValue)
    {
        var mapping = ReadMapping(node);
        if (mapping is null)
        {
            return null;
        }

        var result = new Dictionary<string, TValue>();
        foreach (var (key, value) in Pairs(mapping))
        {
            result[key] = readValue(value);
        }

        return result;
    }

    /// <summary>
    ///     Reads a sequence into a list, with a reader for each item.
    /// </summary>
    /// <typeparam name="TItem">The type of the items.</typeparam>
    /// <param name="node">The node.</param>
    /// <param name="readItem">Reads one item.</param>
    /// <returns>The list; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is not a sequence or a null.</exception>
    internal static List<TItem>? ReadList<TItem>(YamlNode node, Func<YamlNode, TItem> readItem)
    {
        if (IsNull(node))
        {
            return null;
        }

        if (node is not YamlSequence sequence)
        {
            throw Error(node, $"Expected a sequence but found {Describe(node)}");
        }

        var result = new List<TItem>(sequence.Items.Count);
        foreach (var item in sequence.Items)
        {
            result.Add(readItem(item));
        }

        // The YAML ended inside the sequence: every item that was read has been bound, so the failure is next
        if (sequence.Failure is not null)
        {
            throw sequence.Failure;
        }

        return result;
    }

    /// <summary>
    ///     Reads a text.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The text of the scalar; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence or a mapping.</exception>
    internal static string? ReadString(YamlNode node)
    {
        if (IsNull(node))
        {
            return null;
        }

        return node is YamlScalar scalar
            ? scalar.Value
            : throw Error(node, $"Expected a scalar value but found {Describe(node)}");
    }

    /// <summary>
    ///     Reads a list of texts; an item that is null stays <see langword="null"/>.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The list; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is not a sequence of scalars or a null.</exception>
    internal static List<string>? ReadStringList(YamlNode node) => ReadList(node, ReadString)!;

    /// <summary>
    ///     Reads a whole number.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The number; 0 for a null node or a mapping.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence, or its text is not a number.</exception>
    internal static int ReadInt(YamlNode node) => ReadValue(node, ParseInt, default);

    /// <summary>
    ///     Reads a whole number that may be absent.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The number; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence, or its text is not a number.</exception>
    internal static int? ReadIntOrNull(YamlNode node) => IsNull(node) ? null : ReadInt(node);

    /// <summary>
    ///     Reads a flag.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The flag; <see langword="false"/> for a null node or a mapping.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence, or its text is not a flag.</exception>
    internal static bool ReadBool(YamlNode node) => ReadValue(node, ParseBool, false);

    /// <summary>
    ///     Reads a flag that may be absent.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The flag; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence, or its text is not a flag.</exception>
    internal static bool? ReadBoolOrNull(YamlNode node) => IsNull(node) ? null : ReadBool(node);

    /// <summary>
    ///     Reads a name of an enumeration member, without regard to case.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration.</typeparam>
    /// <param name="node">The node.</param>
    /// <returns>The member; the first member (the default) for a null node or a mapping.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence, or its text names no member.</exception>
    internal static TEnum ReadEnum<TEnum>(YamlNode node)
        where TEnum : struct, Enum =>
        ReadValue(node, scalar => Enum.Parse<TEnum>(scalar.Value, ignoreCase: true), default);

    /// <summary>
    ///     Reads a name of an enumeration member that may be absent.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration.</typeparam>
    /// <param name="node">The node.</param>
    /// <returns>The member; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence, or its text names no member.</exception>
    internal static TEnum? ReadEnumOrNull<TEnum>(YamlNode node)
        where TEnum : struct, Enum => IsNull(node) ? null : ReadEnum<TEnum>(node);

    /// <summary>
    ///     Reads a value of no known type: a scalar is its text (or null), a sequence is a
    ///     <see cref="List{T}"/> of such values, and a mapping is a <see cref="Dictionary{TKey, TValue}"/> keyed by
    ///     the text of the scalar keys.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The value.</returns>
    /// <exception cref="YamlBindingException">
    ///     A key is not a scalar, or an alias cannot be resolved.
    /// </exception>
    internal static object? ReadObjectValue(YamlNode node)
    {
        Require(node);
        switch (node)
        {
            case YamlScalar scalar:
                return IsNull(scalar) ? null : scalar.Value;

            case YamlSequence sequence:
                var list = new List<object?>(sequence.Items.Count);
                foreach (var item in sequence.Items)
                {
                    list.Add(ReadObjectValue(item));
                }

                if (sequence.Failure is not null)
                {
                    throw sequence.Failure;
                }

                return list;

            default:
                var map = new Dictionary<object, object?>();
                foreach (var (key, value) in Pairs((YamlMapping)node))
                {
                    map[key] = ReadObjectValue(value);
                }

                return map;
        }
    }

    /// <summary>
    ///     Reads the entry of a glossary or deprecated-terms file: a value of no known type, except that the
    ///     <c>visible</c> flag of an entry that is a mapping is read as a flag, so it must be a plain Core boolean.
    /// </summary>
    /// <remarks>
    ///     <see cref="ReadObjectValue"/> keeps only the text of a scalar, so the style and the tag of the flag would
    ///     be lost and a quoted or tagged "true" would be accepted.
    /// </remarks>
    /// <param name="node">The node.</param>
    /// <returns>The value; the flag of <c>visible</c> is a <see cref="bool"/>.</returns>
    /// <exception cref="YamlBindingException">
    ///     A key is not a scalar, an alias cannot be resolved, or <c>visible</c> is a scalar that is not a flag.
    /// </exception>
    internal static object? ReadTermEntry(YamlNode node)
    {
        Require(node);
        if (node is not YamlMapping mapping)
        {
            return ReadObjectValue(node);
        }

        var entry = new Dictionary<object, object?>();
        foreach (var (key, value) in Pairs(mapping))
        {
            entry[key] = key == "visible" && value is YamlScalar && !IsNull(value)
                ? ReadBool(value)
                : ReadObjectValue(value);
        }

        return entry;
    }

    /// <summary>
    ///     Creates the failure for a value that cannot be bound.
    /// </summary>
    /// <param name="node">The node of the value.</param>
    /// <param name="reason">What is wrong with the value.</param>
    /// <param name="cause">The conversion failure, or <see langword="null"/>.</param>
    /// <returns>The failure.</returns>
    internal static YamlBindingException Error(YamlNode node, string reason, Exception? cause = null) =>
        new(node.Start, reason, cause);

    /// <summary>
    ///     Reads a value of a value type from a scalar.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="node">The node.</param>
    /// <param name="parse">Converts the scalar; it throws when its text is not valid.</param>
    /// <param name="defaultValue">The value for a null node, and for a mapping.</param>
    /// <returns>The value.</returns>
    /// <exception cref="YamlBindingException">The node is a sequence, or its text is not valid.</exception>
    private static T ReadValue<T>(YamlNode node, Func<YamlScalar, T> parse, T defaultValue)
    {
        if (IsNull(node))
        {
            return defaultValue;
        }

        switch (node)
        {
            case YamlScalar scalar:
                try
                {
                    return parse(scalar);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    // Whatever the conversion fails with, the value is the one that is wrong
                    throw Error(node, ex.Message, ex);
                }

            case YamlMapping:
                // A mapping where a value belongs gives the default and its keys are ignored, as it always has
                return defaultValue;

            default:
                throw Error(node, $"Expected a scalar value but found {Describe(node)}");
        }
    }

    /// <summary>
    ///     Tells whether a scalar is written as a typed value of the Core schema: plain, with no tag or with the tag
    ///     of the type.
    /// </summary>
    /// <remarks>
    ///     A quoted scalar is text, even when it carries the tag of the type, and a scalar that is tagged as text is
    ///     text, so neither is a flag or a number.
    /// </remarks>
    /// <param name="scalar">The scalar.</param>
    /// <param name="typeTag">The tag of the type.</param>
    /// <returns><see langword="true"/> when the scalar may be read as the type.</returns>
    private static bool IsWrittenAs(YamlScalar scalar, string typeTag) =>
        scalar.IsPlain && (scalar.Tag is null || scalar.Tag == typeTag);

    /// <summary>
    ///     Converts a scalar to a flag: one of the six spellings of the Core schema, written plain.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>The flag.</returns>
    /// <exception cref="FormatException">The scalar is not a flag.</exception>
    private static bool ParseBool(YamlScalar scalar)
    {
        if (IsWrittenAs(scalar, YamlLoader.BooleanTag))
        {
            switch (scalar.Value)
            {
                case "true" or "True" or "TRUE":
                    return true;
                case "false" or "False" or "FALSE":
                    return false;
            }
        }

        throw new FormatException(
            $"The value \"{scalar.Value}\" is not a valid YAML Boolean; write true or false, with no quotes");
    }

    /// <summary>
    ///     Converts a scalar to a whole number: an optional sign and decimal digits, written plain.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>The number.</returns>
    /// <exception cref="FormatException">The scalar is not a decimal integer.</exception>
    /// <exception cref="OverflowException">The number does not fit in 32 bits.</exception>
    private static int ParseInt(YamlScalar scalar)
    {
        if (!IsWrittenAs(scalar, YamlLoader.IntegerTag) || !DecimalInt().IsMatch(scalar.Value))
        {
            throw new FormatException(
                $"The value \"{scalar.Value}\" is not a valid YAML integer; write decimal digits, with no quotes");
        }

        return int.Parse(scalar.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     The text of a decimal integer in the Core schema.
    /// </summary>
    [GeneratedRegex(@"\A[-+]?[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalInt();

    /// <summary>
    ///     Fails for an alias that cannot be resolved.
    /// </summary>
    /// <remarks>
    ///     The tags have been checked by <see cref="YamlLoader"/> when the text was read.
    /// </remarks>
    /// <param name="node">The node.</param>
    /// <exception cref="YamlBindingException">The node is an alias that cannot be resolved.</exception>
    private static void Require(YamlNode node)
    {
        if (node is YamlUnresolvedAlias alias)
        {
            throw Error(node, alias.Reason);
        }
    }
    /// <summary>
    ///     Describes a node for a message.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>The description.</returns>
    private static string Describe(YamlNode node) =>
        node switch
        {
            YamlScalar scalar => $"the scalar '{Shorten(scalar.Value)}'",
            YamlSequence => "a sequence",
            _ => "a mapping"
        };

    /// <summary>
    ///     Shortens a text that a message quotes.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, cut to a bounded length.</returns>
    private static string Shorten(string text) =>
        text.Length > MaxQuotedTextLength ? text[..MaxQuotedTextLength] + "..." : text;
}
