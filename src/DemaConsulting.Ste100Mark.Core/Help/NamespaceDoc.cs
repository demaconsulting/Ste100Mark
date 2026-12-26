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
///     The help cards of the Ste100Mark library: what the rules mean, how to configure them, how to supply
///     dictionaries and glossaries, how to suppress a finding, what the reports contain, and how to use the library.
/// </summary>
/// <remarks>
///     <para>
///         Start with <see cref="Ste100MarkHelp"/> when a program shows Ste100Mark help to its users or to an AI
///         agent. <see cref="Ste100MarkHelp.Catalog"/> is a ready catalog of the library cards. A host that has its
///         own cards builds one catalog from both with <see cref="Ste100MarkHelp.Configure"/>, or imports
///         <see cref="Ste100MarkHelp.Source"/> into its own source so that its cards can extend the library cards and
///         link to them. The tags that the cards use are in <see cref="HelpTags"/>.
///     </para>
///     <para>
///         The cards are Markdown files with YAML front matter that are embedded in the assembly. The package
///         DemaConsulting.HelpCards reads, validates, links, filters, searches, and renders them, and its types
///         (<c>HelpSource</c>, <c>HelpCatalog</c>, and <c>HelpCatalogBuilder</c>) appear in the signatures of this
///         namespace.
///     </para>
/// </remarks>
/// <example>
///     Show the topics of the library, then one card as text:
///     <code language="csharp">
///     using DemaConsulting.HelpCards.Presentation;
///     using DemaConsulting.Ste100Mark.Core.Help;
///
///     var catalog = Ste100MarkHelp.Catalog;
///     foreach (var root in catalog.Roots)
///     {
///         Console.WriteLine($"{root.Id}: {root.Summary}");
///     }
///
///     var card = catalog.Find("rules");
///     if (card != null)
///     {
///         Console.WriteLine(catalog.Render(card, new HelpRenderOptions { Format = HelpFormat.Text }));
///     }
///     </code>
///     Add the library cards to the catalog of a host that has its own source:
///     <code language="csharp">
///     var combined = HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(hostSource));
///     </code>
/// </example>
internal static class NamespaceDoc
{
}
