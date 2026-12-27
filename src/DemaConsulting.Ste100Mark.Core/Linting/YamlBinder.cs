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

using System.ComponentModel;
using System.Globalization;
using System.Text;
using SharpYaml;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Turns the nodes that <see cref="YamlLoader"/> reads into the values the lint configuration, the dictionary
///     files, and the glossary files expect, with the rules that those files have always followed.
/// </summary>
/// <remarks>
///     <para>
///     The rules are the ones the configuration has had since its first release: a plain <c>~</c>, <c>null</c>
///     (in any of its three spellings), or empty value is null (the default for a number, a flag, or a name); a
///     flag is <c>true</c>, <c>false</c>, <c>yes</c>, <c>no</c>, <c>on</c>, <c>off</c>, <c>y</c>, or <c>n</c> in
///     either case; a number may be written in binary (<c>0b</c>), octal (a leading <c>0</c>), or hexadecimal
///     (<c>0x</c>), and may contain underscores; a name is matched without regard to case; a key that no property
///     has is ignored; and a key that is repeated gives the last value. A value that is untyped (a glossary entry, or
///     a path or a list of paths) keeps every scalar as its text, unless its tag (<c>!!int</c>, <c>!!bool</c>, or
///     <c>!!float</c>) says what it is. A tag other than <c>!!str</c>, <c>!!int</c>, <c>!!bool</c>, and
///     <c>!!float</c> is refused on every value that is read.
///     </para>
///     <para>
///     A value of the wrong shape or of text that cannot be converted is a <see cref="YamlBindingException"/> at
///     the position of the value.
///     </para>
/// </remarks>
internal static class YamlBinder
{
    /// <summary>
    ///     Longest scalar text that a message quotes.
    /// </summary>
    private const int MaxQuotedTextLength = 40;

    /// <summary>
    ///     The prefix of the tags of the YAML core schema.
    /// </summary>
    private const string CoreTagPrefix = "tag:yaml.org,2002:";

    /// <summary>
    ///     The tag that marks a scalar as text.
    /// </summary>
    private const string StringTag = CoreTagPrefix + "str";

    /// <summary>
    ///     The tag that marks a scalar as a whole number.
    /// </summary>
    private const string IntegerTag = CoreTagPrefix + "int";

    /// <summary>
    ///     The tag that marks a scalar as a flag.
    /// </summary>
    private const string BooleanTag = CoreTagPrefix + "bool";

    /// <summary>
    ///     The tag that marks a scalar as a floating-point number.
    /// </summary>
    private const string FloatTag = CoreTagPrefix + "float";

    /// <summary>
    ///     The tag that marks a scalar as a date and time.
    /// </summary>
    private const string TimestampTag = CoreTagPrefix + "timestamp";

    /// <summary>
    ///     The tag that marks a mapping as a mapping.
    /// </summary>
    private const string MapTag = CoreTagPrefix + "map";

    /// <summary>
    ///     Tells whether a node is a null: a plain scalar that is empty, <c>~</c>, <c>null</c>, <c>Null</c>, or
    ///     <c>NULL</c>.
    /// </summary>
    /// <remarks>
    ///     Every reader asks this first, so it is where an alias with no anchor before it, and a tag that is not
    ///     accepted, fail.
    /// </remarks>
    /// <param name="node">The node.</param>
    /// <returns><see langword="true"/> when the node is a null.</returns>
    /// <exception cref="YamlBindingException">
    ///     The node is an alias with no anchor before it, or has a tag that is not accepted.
    /// </exception>
    internal static bool IsNull(YamlNode node)
    {
        Require(node);
        return node is YamlScalar { IsPlain: true } scalar && scalar.Value is "" or "~" or "null" or "Null" or "NULL";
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
    ///     A key that repeats is listed each time, so a reader that assigns as it goes keeps the last value.
    /// </remarks>
    /// <param name="mapping">The mapping.</param>
    /// <param name="checkKeyTags">
    ///     Whether a tag on a key is refused like a tag on a value. The name of a property is read without its
    ///     tag, as it always has been, and the key of a dictionary is not.
    /// </param>
    /// <returns>The key text and the value of each pair.</returns>
    /// <exception cref="YamlBindingException">
    ///     A key is a sequence or a mapping, or an alias that cannot be resolved, or (when
    ///     <paramref name="checkKeyTags"/> is set) has a tag that is not accepted.
    /// </exception>
    internal static IEnumerable<(string Key, YamlNode Value)> Pairs(YamlMapping mapping, bool checkKeyTags)
    {
        foreach (var pair in mapping.Pairs)
        {
            Require(pair.Key, checkTag: checkKeyTags);
            if (pair.Key is not YamlScalar key)
            {
                throw Error(pair.Key, $"Expected a scalar key but found {Describe(pair.Key)}");
            }

            yield return (key.Value, pair.Value);
        }

        // The YAML ended inside the mapping: every pair that was read has been bound, so the failure is next
        if (mapping.Failure is not null)
        {
            throw mapping.Failure;
        }
    }

    /// <summary>
    ///     Reads a mapping of a fixed shape: each key that the reader names is bound, every other key is ignored,
    ///     and a repeated key is bound again, so the last value wins.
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

        foreach (var (key, value) in Pairs(mapping, checkKeyTags: false))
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
    /// <returns>The dictionary; <see langword="null"/> for a null node. A repeated key gives the last value.</returns>
    /// <exception cref="YamlBindingException">The node is not a mapping or a null, or a key is not a scalar.</exception>
    internal static Dictionary<string, TValue>? ReadMap<TValue>(YamlNode node, Func<YamlNode, TValue> readValue)
    {
        var mapping = ReadMapping(node);
        if (mapping is null)
        {
            return null;
        }

        var result = new Dictionary<string, TValue>();
        foreach (var (key, value) in Pairs(mapping, checkKeyTags: true))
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
    internal static int ReadInt(YamlNode node) => ReadValue(node, scalar => ParseInt(scalar.Value), default);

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
    ///     A key is not a scalar, or a node has a tag other than <c>!!str</c>.
    /// </exception>
    internal static object? ReadObjectValue(YamlNode node)
    {
        Require(node, allowMap: true);
        switch (node)
        {
            case YamlScalar scalar:
                return IsNull(scalar) ? null : ReadTaggedScalar(scalar);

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
                foreach (var (key, value) in Pairs((YamlMapping)node, checkKeyTags: true))
                {
                    map[key] = ReadObjectValue(value);
                }

                return map;
        }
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
    ///     Reads a scalar of no known type: its text, or the number or flag that its tag says it is.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>The value.</returns>
    /// <exception cref="YamlBindingException">The text is not valid for its tag.</exception>
    private static object ReadTaggedScalar(YamlScalar scalar) =>
        scalar.Tag switch
        {
            IntegerTag => ReadValue(scalar, s => ParseInt(s.Value), 0),
            BooleanTag => ReadValue(scalar, ParseBool, false),
            FloatTag => ReadValue(scalar, s => ParseFloat(s.Value), 0.0),
            TimestampTag => ReadValue(scalar, s => DateTime.Parse(s.Value, CultureInfo.InvariantCulture), default(DateTime)),
            _ => scalar.Value
        };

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
    ///     Converts a scalar to a flag. A scalar that is tagged as text is a flag only when it is
    ///     <c>true</c> or <c>false</c>.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>The flag.</returns>
    /// <exception cref="FormatException">The text is not a flag.</exception>
    private static bool ParseBool(YamlScalar scalar)
    {
        if (scalar.Tag == StringTag)
        {
            return (bool)TypeDescriptor.GetConverter(typeof(bool)).ConvertFromInvariantString(scalar.Value)!;
        }

        return scalar.Value.ToLowerInvariant() switch
        {
            "true" or "y" or "yes" or "on" => true,
            "false" or "n" or "no" or "off" => false,
            _ => throw new FormatException($"The value \"{scalar.Value}\" is not a valid YAML Boolean")
        };
    }

    /// <summary>
    ///     Converts the text of a whole number: an optional sign, then decimal digits, or <c>0b</c> and binary
    ///     digits, <c>0x</c> and hexadecimal digits, or <c>0</c> and octal digits; underscores are ignored.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The number.</returns>
    /// <exception cref="FormatException">The text is not a number.</exception>
    /// <exception cref="OverflowException">The number does not fit in 32 bits.</exception>
    private static int ParseInt(string text)
    {
        var index = 0;
        var negative = false;
        if (text[0] == '-')
        {
            index++;
            negative = true;
        }
        else if (text[0] == '+')
        {
            index++;
        }

        var numberBase = 10;
        if (index < text.Length && text[index] == '0' && index < text.Length - 1)
        {
            index++;
            switch (text[index])
            {
                case 'b':
                    numberBase = 2;
                    index++;
                    break;
                case 'x':
                    numberBase = 16;
                    index++;
                    break;
                default:
                    numberBase = 8;
                    break;
            }
        }

        var digits = new StringBuilder();
        for (var i = index; i < text.Length; i++)
        {
            if (text[i] != '_')
            {
                digits.Append(text[i]);
            }
        }

        var magnitude = numberBase switch
        {
            2 or 8 => Convert.ToUInt64(digits.ToString(), numberBase),
            16 => ulong.Parse(digits.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            _ => ParseDecimal(digits.ToString())
        };

        return checked((int)(negative ? -(long)magnitude : (long)magnitude));
    }

    /// <summary>
    ///     Fails for an alias that cannot be resolved, and for a tag that is not accepted.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="allowMap">Whether a mapping may have the tag <c>!!map</c>, as on an untyped value.</param>
    /// <param name="checkTag">Whether the tag of the node is checked; the alias always is.</param>
    /// <exception cref="YamlBindingException">
    ///     The node is an alias that cannot be resolved, or has a tag other than <c>!!str</c>, <c>!!int</c>,
    ///     <c>!!bool</c>, <c>!!float</c>, <c>!!timestamp</c>, and (where <paramref name="allowMap"/> is set on a
    ///     mapping) <c>!!map</c>.
    /// </exception>
    private static void Require(YamlNode node, bool allowMap = false, bool checkTag = true)
    {
        if (node is YamlUnresolvedAlias alias)
        {
            throw Error(node, alias.Reason);
        }

        var accepted = node.Tag is null or StringTag or IntegerTag or BooleanTag or FloatTag or TimestampTag
                       || (allowMap && node is YamlMapping && node.Tag == MapTag);
        if (checkTag && !accepted)
        {
            throw Error(node, $"Encountered an unresolved tag '{node.Tag}'");
        }
    }

    /// <summary>
    ///     Converts the text of a floating-point number: digits with an optional sign, fraction, exponent and
    ///     underscores, or <c>.inf</c>, <c>-.inf</c>, or <c>.nan</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The number.</returns>
    /// <exception cref="FormatException">The text is not a number.</exception>
    private static double ParseFloat(string text)
    {
        var plain = text.Replace("_", string.Empty, StringComparison.Ordinal);
        return plain.ToLowerInvariant() switch
        {
            ".inf" or "+.inf" => double.PositiveInfinity,
            "-.inf" => double.NegativeInfinity,
            ".nan" => double.NaN,
            _ => double.Parse(plain, NumberStyles.Float, CultureInfo.InvariantCulture)
        };
    }

    /// <summary>
    ///     Converts decimal digits, or sexagesimal digits (<c>1:30</c> is 90).
    /// </summary>
    /// <param name="digits">The digits, without sign or underscores.</param>
    /// <returns>The number.</returns>
    private static ulong ParseDecimal(string digits)
    {
        if (!digits.Contains(':'))
        {
            return ulong.Parse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        ulong result = 0;
        foreach (var part in digits.Split(':'))
        {
            result = checked((result * 60) + ulong.Parse(part, NumberStyles.Integer, CultureInfo.InvariantCulture));
        }

        return result;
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
