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
///         namespace. <c>HelpCatalog.Roots</c> lists only the top-level topics; <c>HelpCatalog.Cards</c> lists every
///         topic, children included.
///     </para>
///     <para>
///         <b>Adding the cards of a host.</b> A host composes its own cards with the library cards in three steps:
///         create a <c>HelpSource</c> with its own cards and import <see cref="Ste100MarkHelp.Source"/> into it,
///         create one catalog with <see cref="Ste100MarkHelp.Configure"/> and the host source, and render a topic.
///         The minimum for the host cards is a <c>_source.md</c> file with a <c>name:</c> line (without a name the
///         catalog fails), and one Markdown file for each topic, with the front matter keys <c>title</c> and
///         <c>summary</c> and a <c>tags</c> list with at least one tag of <see cref="HelpTags"/> (<c>tutorial</c>,
///         <c>reference</c>, or <c>troubleshooting</c>), because <see cref="Ste100MarkHelp.Configure"/> sets that
///         vocabulary. The path of a file is the id of the card (<c>getting-started.md</c> is the card
///         <c>getting-started</c>; <c>a/b.md</c> needs <c>a.md</c>). A card can link to a library card with
///         <c>[[rules]]</c>. The complete card format (every key, links, tokens, examples, and the embedding in an
///         assembly) is on the <c>DemaConsulting.HelpCards.Loading</c> page of the API reference in the
///         DemaConsulting.HelpCards package (<c>api/DemaConsulting.HelpCards.Loading.md</c>). A shipped application
///         keeps its cards in a <c>Help</c> folder with a <c>_source.md</c> and uses
///         <c>HelpSource.FromAssembly(typeof(Program).Assembly)</c>; that needs its own <c>PackageReference</c> to
///         DemaConsulting.HelpCards, whose build files embed the folder.
///     </para>
/// </remarks>
/// <example>
///     Show every topic of the library, then one card as text. <c>Roots</c> has only the top-level topics, and
///     <c>Cards</c> has all of them:
///     <code language="csharp">
///     using DemaConsulting.HelpCards.Catalog;
///     using DemaConsulting.HelpCards.Presentation;
///     using DemaConsulting.Ste100Mark.Core.Help;
///
///     HelpCatalog catalog = Ste100MarkHelp.Catalog;
///     foreach (HelpCard topic in catalog.Cards)
///     {
///         Console.WriteLine($"{topic.Id}: {topic.Summary}");
///     }
///
///     HelpCard? card = catalog.Find("rules");
///     if (card != null)
///     {
///         Console.WriteLine(catalog.Render(card, new HelpRenderOptions { Format = HelpFormat.Text }));
///     }
///     </code>
///     A complete recipe for a host with its own cards. The cards are in memory here, so that the example needs no
///     files; a shipped application embeds a <c>Help</c> folder and uses <c>HelpSource.FromAssembly</c> instead:
///     <code language="csharp">
///     using DemaConsulting.HelpCards.Catalog;
///     using DemaConsulting.HelpCards.Loading;
///     using DemaConsulting.HelpCards.Presentation;
///     using DemaConsulting.Ste100Mark.Core.Help;
///
///     // 1. The host cards, by path below the help root, and the import of the library cards.
///     //    Equivalent for a shipped application:
///     //    HelpSource.FromAssembly(typeof(Program).Assembly).Imports(Ste100MarkHelp.Source)
///     HelpSource hostSource = HelpSource.FromFiles(
///             new Dictionary&lt;string, string&gt;
///             {
///                 // The source needs a name.
///                 ["_source.md"] = "---\nname: my-tool\n---\n",
///
///                 // A card needs title, summary, and a tag of HelpTags; [[rules]] links to a library card.
///                 ["getting-started.md"] = """
///                     ---
///                     title: Getting started
///                     summary: Run the tool for the first time.
///                     tags:
///                       - tutorial
///                     ---
///                     Run `my-tool check docs`. See [[rules]] for the rule codes.
///                     """
///             })
///         .Imports(Ste100MarkHelp.Source);
///
///     // 2. One catalog: the library cards first, then the host cards.
///     HelpCatalog combined = HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(hostSource));
///
///     // 3. Render a topic of the host, or of the library.
///     HelpCard? topic = combined.Find("getting-started");
///     if (topic != null)
///     {
///         Console.WriteLine(combined.Render(topic, new HelpRenderOptions { Format = HelpFormat.Text }));
///     }
///
///     // The library topics are in the same catalog, for example combined.Find("rules/length").
///     </code>
/// </example>
internal static class NamespaceDoc
{
}
