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

using System.Text.RegularExpressions;
using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     A node of the tree that <see cref="YamlLoader"/> builds from the parsing events of a YAML text.
/// </summary>
/// <param name="start">The position where the node starts, counted from zero as SharpYaml counts.</param>
/// <param name="tag">The explicit tag of the node, or <see langword="null"/> when it has none.</param>
internal abstract class YamlNode(Mark start, string? tag)
{
    /// <summary>
    ///     Gets the position where the node starts, counted from zero as SharpYaml counts. A node that an alias
    ///     refers to keeps the position of its anchor. Use <see cref="YamlLoader.PositionOf(Mark)"/> to get the
    ///     one-based line and column of a diagnostic.
    /// </summary>
    public Mark Start { get; } = start;

    /// <summary>
    ///     Gets the explicit tag of the node, or <see langword="null"/> when it has none.
    /// </summary>
    public string? Tag { get; } = tag;

    /// <summary>
    ///     Gets or sets the number of nodes in the tree below and including this node. An alias counts the
    ///     nodes it expands to against <see cref="YamlLoader.MaxAliasExpansion"/>.
    /// </summary>
    public long Size { get; set; } = 1;
}

/// <summary>
///     A scalar node: the text of the scalar, whatever its style.
/// </summary>
/// <param name="start">The position where the scalar starts.</param>
/// <param name="tag">The explicit tag, or <see langword="null"/>.</param>
/// <param name="value">The text of the scalar; empty for a scalar with no text.</param>
/// <param name="isPlain">Whether the scalar is written without quotes and is not a block scalar.</param>
internal sealed class YamlScalar(Mark start, string? tag, string value, bool isPlain) : YamlNode(start, tag)
{
    /// <summary>
    ///     Gets the text of the scalar.
    /// </summary>
    public string Value { get; } = value;

    /// <summary>
    ///     Gets a value indicating whether the scalar is written without quotes and is not a block scalar.
    /// </summary>
    public bool IsPlain { get; } = isPlain;
}

/// <summary>
///     A sequence node: its items in document order.
/// </summary>
/// <param name="start">The position where the sequence starts.</param>
/// <param name="tag">The explicit tag, or <see langword="null"/>.</param>
internal sealed class YamlSequence(Mark start, string? tag) : YamlNode(start, tag)
{
    /// <summary>
    ///     Gets the items in document order.
    /// </summary>
    public List<YamlNode> Items { get; } = [];

    /// <summary>
    ///     Gets or sets a value indicating whether the end of the sequence has been read.
    /// </summary>
    public bool IsClosed { get; set; }

    /// <summary>
    ///     Gets or sets the failure that stopped the reading inside this sequence, or <see langword="null"/> when
    ///     the sequence is complete. A reader that has bound every item raises it.
    /// </summary>
    public YamlException? Failure { get; set; }
}

/// <summary>
///     A mapping node: its key and value pairs in document order. A key is never repeated.
/// </summary>
/// <param name="start">The position where the mapping starts.</param>
/// <param name="tag">The explicit tag, or <see langword="null"/>.</param>
internal sealed class YamlMapping(Mark start, string? tag) : YamlNode(start, tag)
{
    /// <summary>
    ///     Gets the key and value pairs in document order.
    /// </summary>
    public List<KeyValuePair<YamlNode, YamlNode>> Pairs { get; } = [];

    /// <summary>
    ///     Gets or sets a value indicating whether the end of the mapping has been read.
    /// </summary>
    public bool IsClosed { get; set; }

    /// <summary>
    ///     Gets or sets the failure that stopped the reading inside this mapping, or <see langword="null"/> when
    ///     the mapping is complete. A reader that has bound every pair raises it.
    /// </summary>
    public YamlException? Failure { get; set; }
}

/// <summary>
///     The result of reading a YAML text: the tree of the first document as far as it could be read, and the failure
///     that stopped the reading, if any.
/// </summary>
/// <remarks>
///     The tree is kept up to the failure so that a reader meets the problems of the values before the failure
///     first, in the order of the text, as a reader that works on the stream of parsing events does. A collection
///     that the failure cut short has <see cref="YamlSequence.Failure"/> or <see cref="YamlMapping.Failure"/> set.
/// </remarks>
/// <param name="root">The root node, or <see langword="null"/> when the text has no content.</param>
/// <param name="failure">The failure that stopped the reading, or <see langword="null"/>.</param>
internal sealed class YamlDocument(YamlNode? root, YamlException? failure)
{
    /// <summary>
    ///     Gets the root node, or <see langword="null"/> when the text has no content.
    /// </summary>
    public YamlNode? Root { get; } = root;

    /// <summary>
    ///     Gets the failure that stopped the reading, or <see langword="null"/>.
    /// </summary>
    public YamlException? Failure { get; } = failure;

    /// <summary>
    ///     Raises the failure that stopped the reading, if there was one.
    /// </summary>
    /// <exception cref="YamlException">The reading failed.</exception>
    public void ThrowIfFailed()
    {
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}

/// <summary>
///     An alias that cannot be resolved: its anchor does not come before it, or it is inside the collection that
///     it names.
/// </summary>
/// <remarks>
///     The failure is raised when a reader uses the node, not when the text is read, so such an alias inside a
///     key that the configuration ignores is no error, as it has never been.
/// </remarks>
/// <param name="start">The position of the alias.</param>
/// <param name="reason">Why the alias cannot be resolved.</param>
internal sealed class YamlUnresolvedAlias(Mark start, string reason) : YamlNode(start, null)
{
    /// <summary>
    ///     Gets why the alias cannot be resolved.
    /// </summary>
    public string Reason { get; } = reason;
}

/// <summary>
///     A failure to bind a YAML value to the type that the configuration expects (a wrong shape, a text that is
///     not a number or a name, and so on).
/// </summary>
/// <remarks>
///     The <see cref="YamlException.Reason"/> says what is wrong with the value. The inner exception, when there is
///     one, is the conversion failure that the reason is taken from.
/// </remarks>
/// <param name="start">The position of the value.</param>
/// <param name="reason">What is wrong with the value.</param>
/// <param name="cause">The conversion failure, or <see langword="null"/>.</param>
internal sealed class YamlBindingException(Mark start, string reason, Exception? cause)
    : YamlException(start, start, reason, cause!);

/// <summary>
///     Reads YAML text into a tree of <see cref="YamlNode"/> objects with SharpYaml's parser, under fixed limits.
/// </summary>
/// <remarks>
///     <para>
///     The tree keeps what the configuration readers need and no more: the raw text of every scalar, its tag, its
///     style, and the position of every node. The readers (<see cref="YamlBinder"/>) turn the text into numbers,
///     flags, and names.
///     </para>
///     <para>
///     The text is read as strict YAML 1.2 with the Core schema and is never relaxed or pre-processed. A second
///     document, a syntax error, a key that a mapping holds twice, a merge key (a plain <c>&lt;&lt;</c> key), a tag
///     outside the Core schema, a Core tag that does not match the node it is on, a nesting deeper than
///     <see cref="MaxNestingDepth"/> levels, and aliases that expand to more than
///     <see cref="MaxAliasExpansion"/> nodes are all failures with a position. An alias with no anchor before it,
///     or inside the collection it names, becomes a <see cref="YamlUnresolvedAlias"/>, which fails when a reader
///     uses it. A tag never converts a value: the text of a scalar is always kept as written.
///     </para>
///     <para>
///     SharpYaml counts lines and columns from zero. <see cref="PositionOf(Mark)"/> is the one place that turns a
///     position into the one-based line and column of a diagnostic.
///     </para>
/// </remarks>
internal static partial class YamlLoader
{
    /// <summary>
    ///     The fixed limit on the nesting of mappings and sequences.
    /// </summary>
    /// <remarks>
    ///     A deeper document fails with its position instead of overflowing the stack of the process.
    /// </remarks>
    internal const int MaxNestingDepth = 64;

    /// <summary>
    ///     The fixed limit on the number of nodes that the aliases of a document may expand to.
    /// </summary>
    internal const long MaxAliasExpansion = 100_000;

    /// <summary>
    ///     Longest anchor name that a message quotes.
    /// </summary>
    private const int MaxQuotedNameLength = 64;

    /// <summary>
    ///     The prefix of the tags of the YAML Core schema.
    /// </summary>
    private const string CoreTagPrefix = "tag:yaml.org,2002:";

    /// <summary>
    ///     The Core tag of a null.
    /// </summary>
    internal const string NullTag = CoreTagPrefix + "null";

    /// <summary>
    ///     The Core tag of a text.
    /// </summary>
    internal const string StringTag = CoreTagPrefix + "str";

    /// <summary>
    ///     The Core tag of a whole number.
    /// </summary>
    internal const string IntegerTag = CoreTagPrefix + "int";

    /// <summary>
    ///     The Core tag of a flag.
    /// </summary>
    internal const string BooleanTag = CoreTagPrefix + "bool";

    /// <summary>
    ///     The Core tag of a floating-point number.
    /// </summary>
    private const string FloatTag = CoreTagPrefix + "float";

    /// <summary>
    ///     The Core tag of a sequence.
    /// </summary>
    private const string SequenceTag = CoreTagPrefix + "seq";

    /// <summary>
    ///     The Core tag of a mapping.
    /// </summary>
    private const string MapTag = CoreTagPrefix + "map";

    /// <summary>
    ///     The reason given for a key that a mapping holds twice.
    /// </summary>
    private const string DuplicateKeyReason = "Duplicate key";

    /// <summary>
    ///     The reason given for a merge key, which YAML 1.2 does not define.
    /// </summary>
    private const string MergeKeyReason = "The merge key '<<' is not supported";

    /// <summary>
    ///     The text of a null in the Core schema.
    /// </summary>
    [GeneratedRegex(@"\A(|~|null|Null|NULL)\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreNull();

    /// <summary>
    ///     The text of a flag in the Core schema.
    /// </summary>
    [GeneratedRegex(@"\A(true|True|TRUE|false|False|FALSE)\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreBool();

    /// <summary>
    ///     The text of a whole number in the Core schema: decimal, octal (<c>0o</c>), or hexadecimal (<c>0x</c>).
    /// </summary>
    [GeneratedRegex(@"\A([-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreInt();

    /// <summary>
    ///     The text of a floating-point number in the Core schema, including infinity and not-a-number.
    /// </summary>
    [GeneratedRegex(
        @"\A([-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?|[-+]?\.(inf|Inf|INF)|\.(nan|NaN|NAN))\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex CoreFloat();

    /// <summary>
    ///     Reads the first document of the text.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>
    ///     The tree of the first document as far as it could be read, and the failure that stopped the reading,
    ///     if any. A text with no content has no root; a document that holds only a marker (<c>---</c>) is an
    ///     empty plain scalar. A failure is a <see cref="YamlException"/>: the text is not valid YAML, holds more
    ///     than one document, repeats a key in a mapping, has a merge key, has a tag outside the Core schema or a
    ///     Core tag that does not match its node, is nested deeper than <see cref="MaxNestingDepth"/> levels, or
    ///     expands aliases to more than <see cref="MaxAliasExpansion"/> nodes.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="yaml"/> is <see langword="null"/>.</exception>
    internal static YamlDocument Load(string yaml)
    {
        ArgumentNullException.ThrowIfNull(yaml);

        // The text is parsed as a string, never as a stream, so that a byte that cannot be decoded has already
        // been replaced by the file reader and cannot make the parser throw
        using var reader = new StringReader(yaml);
        var parser = Parser.CreateParser(reader, MaxNestingDepth);
        var builder = new TreeBuilder();
        try
        {
            while (parser.MoveNext())
            {
                builder.Add(parser.Current);
            }
        }
        catch (YamlException ex)
        {
            return builder.Finish(ex);
        }

        return builder.Finish(null);
    }

    /// <summary>
    ///     Reads a text and binds the value of its first document with a reader, in the order of the text: the
    ///     problems of the values that come before a failure of the YAML itself are raised first.
    /// </summary>
    /// <typeparam name="T">The type that the reader produces.</typeparam>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="read">Binds the root node; it is not called for a text with no content.</param>
    /// <returns>The bound value; <see langword="null"/> for a text with no content or a null value.</returns>
    /// <exception cref="YamlException">The text is not valid YAML or a value cannot be bound.</exception>
    internal static T? Read<T>(string yaml, Func<YamlNode, T?> read)
        where T : class
    {
        var document = Load(yaml);
        var value = document.Root is null ? null : read(document.Root);
        document.ThrowIfFailed();
        return value;
    }
    /// <summary>
    ///     Gets the one-based line and column of a position, as a diagnostic gives them.
    /// </summary>
    /// <remarks>
    ///     SharpYaml counts lines and columns from zero; this is the one place where they become one-based.
    /// </remarks>
    /// <param name="mark">The position, counted from zero.</param>
    /// <returns>The line and the column, both counted from one.</returns>
    internal static (int Line, int Column) PositionOf(Mark mark) => (mark.Line + 1, mark.Column + 1);

    /// <summary>
    ///     Describes a failure to read YAML for a message: the reason, then the one-based position.
    /// </summary>
    /// <remarks>
    ///     The <see cref="Exception.Message"/> of a SharpYaml failure starts with its own zero-based position, so the
    ///     message uses <see cref="YamlException.Reason"/> and adds the one-based position.
    /// </remarks>
    /// <param name="failure">The failure.</param>
    /// <returns>The description; the message of the failure when it has no reason.</returns>
    internal static string Describe(Exception failure)
    {
        if (failure is not YamlException { Reason.Length: > 0 } yamlFailure)
        {
            return failure.Message;
        }

        var (line, column) = PositionOf(yamlFailure.Start);
        return $"{yamlFailure.Reason} (line {line}, column {column})";
    }


    /// <summary>
    ///     Builds the tree from the parsing events, one at a time.
    /// </summary>
    private sealed class TreeBuilder
    {
        /// <summary>The anchors of the document so far.</summary>
        private readonly Dictionary<string, YamlNode> _anchors = new(StringComparer.Ordinal);

        /// <summary>The collections that are open, innermost first.</summary>
        private readonly Stack<YamlNode> _open = new();

        /// <summary>For each open collection, the key that waits for its value; null when none does.</summary>
        private readonly Stack<YamlNode?> _pendingKeys = new();

        /// <summary>For each open collection, the texts of the keys read so far; null for a sequence.</summary>
        private readonly Stack<HashSet<string>?> _keyTexts = new();

        /// <summary>The root node of the document.</summary>
        private YamlNode? _root;

        /// <summary>The number of documents started.</summary>
        private int _documents;

        /// <summary>The number of nodes that the aliases have expanded to.</summary>
        private long _expanded;

        /// <summary>
        ///     Adds one parsing event to the tree.
        /// </summary>
        /// <param name="current">The event.</param>
        /// <exception cref="YamlException">
        ///     The event is a second document, a key that is repeated, a merge key, a tag that is not allowed on its
        ///     node, or an alias that expands to too many nodes.
        /// </exception>
        public void Add(ParsingEvent? current)
        {
            switch (current)
            {
                case DocumentStart start:
                    if (++_documents > 1)
                    {
                        throw new YamlException(
                            start.Start, start.End, "The YAML text holds more than one document");
                    }

                    _anchors.Clear();
                    break;

                case Scalar scalar:
                    CheckTag(scalar.Tag, scalar);
                    var scalarNode = new YamlScalar(
                        scalar.Start, NormalizeTag(scalar.Tag), scalar.Value, scalar.Style == ScalarStyle.Plain);
                    Register(scalar.Anchor, scalarNode);
                    Attach(scalarNode, scalar.Start);
                    break;

                case SequenceStart sequenceStart:
                    CheckTag(sequenceStart.Tag, sequenceStart);
                    Open(sequenceStart.Anchor, new YamlSequence(sequenceStart.Start, NormalizeTag(sequenceStart.Tag)));
                    break;

                case MappingStart mappingStart:
                    CheckTag(mappingStart.Tag, mappingStart);
                    Open(mappingStart.Anchor, new YamlMapping(mappingStart.Start, NormalizeTag(mappingStart.Tag)));
                    break;

                case SequenceEnd:
                case MappingEnd:
                    Close();
                    break;

                case AnchorAlias alias:
                    // An alias is not a NodeEvent, so it is handled on its own
                    AddAlias(alias);
                    break;
            }
        }

        /// <summary>
        ///     Ends the tree.
        /// </summary>
        /// <param name="failure">The failure that stopped the reading, or <see langword="null"/>.</param>
        /// <returns>The document.</returns>
        public YamlDocument Finish(YamlException? failure)
        {
            // Collections that the failure cut short stay in the tree, each marked with the failure
            while (_open.Count > 0)
            {
                var node = _open.Pop();
                _pendingKeys.Pop();
                _keyTexts.Pop();
                switch (node)
                {
                    case YamlSequence sequence:
                        sequence.Failure = failure;
                        break;
                    case YamlMapping mapping:
                        mapping.Failure = failure;
                        break;
                }

                Attach(node, checkKey: false);
            }

            return new YamlDocument(_root, failure);
        }

        /// <summary>
        ///     Turns the explicit tag of an event into <see langword="null"/> when it has none.
        /// </summary>
        /// <param name="tag">The tag of the event.</param>
        /// <returns>The tag, or <see langword="null"/>.</returns>
        private static string? NormalizeTag(string? tag) => string.IsNullOrEmpty(tag) ? null : tag;

        /// <summary>
        ///     Records the node that an anchor names; a later anchor of the same name replaces the earlier one.
        /// </summary>
        /// <param name="anchor">The anchor of the event, or <see langword="null"/>.</param>
        /// <param name="node">The node the anchor names.</param>
        private void Register(string? anchor, YamlNode node)
        {
            if (!string.IsNullOrEmpty(anchor))
            {
                _anchors[anchor] = node;
            }
        }

        /// <summary>
        ///     Starts a collection.
        /// </summary>
        /// <param name="anchor">The anchor of the event, or <see langword="null"/>.</param>
        /// <param name="node">The collection.</param>
        private void Open(string? anchor, YamlNode node)
        {
            Register(anchor, node);
            _open.Push(node);
            _pendingKeys.Push(null);
            _keyTexts.Push(node is YamlMapping ? new HashSet<string>(StringComparer.Ordinal) : null);
        }

        /// <summary>
        ///     Ends the collection that is open.
        /// </summary>
        private void Close()
        {
            var finished = _open.Pop();
            _pendingKeys.Pop();
            _keyTexts.Pop();
            switch (finished)
            {
                case YamlSequence sequence:
                    sequence.IsClosed = true;
                    break;
                case YamlMapping mapping:
                    mapping.IsClosed = true;
                    break;
            }

            Attach(finished);
        }

        /// <summary>
        ///     Adds the node that an alias refers to.
        /// </summary>
        /// <param name="alias">The alias event.</param>
        /// <exception cref="YamlException">The aliases expand to too many nodes.</exception>
        private void AddAlias(AnchorAlias alias)
        {
            var name = alias.Value.Length > MaxQuotedNameLength
                ? alias.Value[..MaxQuotedNameLength] + "..."
                : alias.Value;

            // No anchor before the alias, or an alias inside the collection it names (which would never end
            // when it is read): the failure is raised when a reader uses the node
            if (!_anchors.TryGetValue(alias.Value, out var target))
            {
                Attach(new YamlUnresolvedAlias(alias.Start, $"The alias '*{name}' has no anchor before it"));
                return;
            }

            if (target is YamlSequence { IsClosed: false } or YamlMapping { IsClosed: false })
            {
                Attach(new YamlUnresolvedAlias(alias.Start, $"The alias '*{name}' is inside the collection it names"));
                return;
            }

            _expanded += target.Size;
            if (_expanded > MaxAliasExpansion)
            {
                throw new YamlException(
                    alias.Start,
                    alias.End,
                    $"The aliases of the YAML text expand to more than {MaxAliasExpansion:N0} nodes");
            }

            Attach(target, alias.Start);
        }

        /// <summary>
        ///     Adds a finished node to the collection that is open, or makes it the root of the document.
        /// </summary>
        /// <param name="node">The node.</param>
        /// <param name="at">
        ///     Where the node is written, which is not where it starts when it is an alias; the position that a
        ///     repeated key is reported at.
        /// </param>
        /// <param name="checkKey">
        ///     Whether a node that becomes a key is checked. A collection that a failure cut short is not, so that the
        ///     failure that stopped the reading stays the one that is reported.
        /// </param>
        /// <exception cref="YamlException">
        ///     The node is a key that is not a scalar, a key that the mapping already holds, or a merge key.
        /// </exception>
        private void Attach(YamlNode node, Mark? at = null, bool checkKey = true)
        {
            if (_open.Count == 0)
            {
                _root ??= node;
                return;
            }

            var parent = _open.Peek();
            parent.Size += node.Size;
            if (parent is YamlSequence sequence)
            {
                sequence.Items.Add(node);
                return;
            }

            // A mapping alternates between a key and its value
            var mapping = (YamlMapping)parent;
            var key = _pendingKeys.Pop();
            if (key is null)
            {
                _pendingKeys.Push(node);
                if (checkKey)
                {
                    CheckKey(node, at ?? node.Start);
                }
            }
            else
            {
                mapping.Pairs.Add(new KeyValuePair<YamlNode, YamlNode>(key, node));
                _pendingKeys.Push(null);
            }
        }

        /// <summary>
        ///     Checks a key of the open mapping: it is a scalar, it is not a merge key, and the mapping does not hold it
        ///     already.
        /// </summary>
        /// <remarks>
        ///     A key that is an alias stands for the node it names. A key that is a sequence or a mapping is refused,
        ///     because the readers use the text of a key and a collection has none, so two equal collection keys
        ///     could not be told apart. An alias that cannot be resolved is left to the reader that uses it. The
        ///     texts are compared as written, whatever the style or the tag.
        /// </remarks>
        /// <param name="key">The key.</param>
        /// <param name="at">Where the key is written.</param>
        /// <exception cref="YamlException">
        ///     The key is not a scalar, is a merge key, or the mapping holds it already.
        /// </exception>
        private void CheckKey(YamlNode key, Mark at)
        {
            if (key is YamlSequence)
            {
                throw new YamlException(at, at, "Expected a scalar key but found a sequence");
            }

            if (key is YamlMapping)
            {
                throw new YamlException(at, at, "Expected a scalar key but found a mapping");
            }

            if (key is YamlScalar { IsPlain: true, Tag: null, Value: "<<" })
            {
                throw new YamlException(at, at, MergeKeyReason);
            }

            if (key is YamlScalar scalar && !_keyTexts.Peek()!.Add(scalar.Value))
            {
                throw new YamlException(at, at, DuplicateKeyReason);
            }
        }
    }

    /// <summary>
    ///     Checks that the tag of a node is in the YAML Core schema and fits the node.
    /// </summary>
    /// <remarks>
    ///     A tag never converts a value: <c>!!null</c>, <c>!!bool</c>, <c>!!int</c>, and <c>!!float</c> are accepted
    ///     only on a scalar whose text the Core schema reads as that type, <c>!!seq</c> only on a sequence,
    ///     <c>!!map</c> only on a mapping, and <c>!!str</c> on any scalar. Any other tag, including
    ///     <c>!!timestamp</c>, is refused.
    /// </remarks>
    /// <param name="tag">The tag of the event; null or empty when it has none.</param>
    /// <param name="node">The event that carries the tag.</param>
    /// <exception cref="YamlException">The tag is not allowed on the node.</exception>
    private static void CheckTag(string? tag, NodeEvent node)
    {
        if (string.IsNullOrEmpty(tag))
        {
            return;
        }

        if (tag is not (NullTag or StringTag or IntegerTag or BooleanTag or FloatTag or SequenceTag or MapTag))
        {
            throw new YamlException(node.Start, node.End, $"Encountered an unresolved tag '{tag}'");
        }

        var fits = node switch
        {
            Scalar scalar => ScalarFitsTag(tag, scalar.Value),
            SequenceStart => tag == SequenceTag,
            _ => tag == MapTag
        };

        if (!fits)
        {
            throw new YamlException(node.Start, node.End, $"The tag '{tag}' does not match the value");
        }
    }

    /// <summary>
    ///     Tells whether the text of a scalar is a value of the type that a Core tag names.
    /// </summary>
    /// <param name="tag">The Core tag.</param>
    /// <param name="text">The text of the scalar.</param>
    /// <returns><see langword="true"/> when the tag fits the text.</returns>
    private static bool ScalarFitsTag(string tag, string? text)
    {
        text ??= string.Empty;
        return tag switch
        {
            StringTag => true,
            NullTag => CoreNull().IsMatch(text),
            BooleanTag => CoreBool().IsMatch(text),
            IntegerTag => CoreInt().IsMatch(text),
            FloatTag => CoreFloat().IsMatch(text),
            _ => false
        };
    }
}
