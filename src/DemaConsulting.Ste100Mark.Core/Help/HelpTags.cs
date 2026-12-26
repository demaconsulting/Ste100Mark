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

namespace DemaConsulting.Ste100Mark.Core.Help;

/// <summary>
///     The closed vocabulary of tags that the help cards of Ste100Mark use.
/// </summary>
/// <remarks>
///     Every card of the library carries exactly one purpose tag from this vocabulary, and a host that composes its
///     own cards with the library cards (see <see cref="Ste100MarkHelp.Configure"/>) must use the same tags, because
///     the catalog rejects a tag outside <see cref="All"/>. Use the tags to filter a catalog, as in
///     <c>Ste100MarkHelp.Catalog.Filter([HelpTags.Reference])</c>. The members are constants and read-only lists, so
///     the class is safe to use from several threads.
/// </remarks>
public static class HelpTags
{
    /// <summary>
    ///     The purpose tag of a card that teaches a task step by step, such as getting started or the use of the
    ///     library.
    /// </summary>
    public const string Tutorial = "tutorial";

    /// <summary>
    ///     The purpose tag of a card that states facts to look up, such as the rule codes and the configuration keys.
    /// </summary>
    public const string Reference = "reference";

    /// <summary>
    ///     The purpose tag of a card that explains a message or a failure and its fix.
    /// </summary>
    public const string Troubleshooting = "troubleshooting";

    /// <summary>
    ///     Gets every tag of the vocabulary, in a fixed order: <see cref="Tutorial"/>, <see cref="Reference"/>, and
    ///     <see cref="Troubleshooting"/>.
    /// </summary>
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly([Tutorial, Reference, Troubleshooting]);

    /// <summary>
    ///     Gets the scope tags: the tags of which every card must have at least one. For Ste100Mark they are the
    ///     same three purpose tags as <see cref="All"/>.
    /// </summary>
    public static IReadOnlyList<string> ScopeTags { get; } = All;
}
