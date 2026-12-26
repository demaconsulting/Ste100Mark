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
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Composition;
using DemaConsulting.HelpCards.Loading;
using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Core.Help;

/// <summary>
///     Provides the help cards of the Ste100Mark library: the rule codes, the configuration, dictionaries and
///     glossaries, the suppression of findings, the reports, and the use of the library.
/// </summary>
/// <remarks>
///     <para>
///         The cards are Markdown files with YAML front matter that are embedded in this assembly (one file per card,
///         in folders that mirror the help tree, with the small example files next to their cards).
///         DemaConsulting.HelpCards reads, validates, links, filters, searches, and renders them. This class only says
///         which cards there are and what the <c>{{name}}</c> tokens of the cards mean: <see cref="Source"/> is the
///         source with the live defaults of the code as tokens, <see cref="Configure"/> adds it, with the closed tag
///         vocabulary of <see cref="HelpTags"/>, to a catalog builder, and <see cref="Catalog"/> is the catalog of the
///         library cards alone.
///     </para>
///     <para>
///         A host that adds its own cards creates its own source that imports <see cref="Source"/>, so that its
///         overlay cards can extend library cards with <c>extends:</c> and its links can name them, and builds one
///         catalog: <c>HelpCatalog.Create(b =&gt; Ste100MarkHelp.Configure(b).AddSource(hostSource))</c>. The
///         <c>ste100mark</c> tool does exactly this. The <c>Help</c> namespace page has the complete recipe.
///     </para>
///     <para>
///         Every member is immutable and safe to use from several threads. <see cref="Catalog"/> is built once, on
///         first use, and creating <see cref="Source"/> reads nothing.
///     </para>
/// </remarks>
/// <example>
///     Print the summary of every topic of the library, children included, and one card as text.
///     <c>Roots</c> lists only the top-level topics (<c>rules</c>, <c>configuration</c>, and so on), so a
///     program that must show every topic reads <c>Cards</c>, which lists all the visible cards depth first
///     (<c>rules</c>, <c>rules/dictionary</c>, <c>rules/length</c>, and so on), or reads
///     <c>GetChildren</c> for the subtopics of one card:
///     <code language="csharp">
///     using DemaConsulting.HelpCards.Catalog;
///     using DemaConsulting.HelpCards.Presentation;
///     using DemaConsulting.Ste100Mark.Core.Help;
///
///     HelpCatalog catalog = Ste100MarkHelp.Catalog;
///
///     // Only the top-level topics.
///     foreach (HelpCard root in catalog.Roots)
///     {
///         Console.WriteLine($"{root.Id}: {root.Summary}");
///     }
///
///     // Every topic: the roots and all their children, depth first.
///     foreach (HelpCard card in catalog.Cards)
///     {
///         Console.WriteLine($"{card.Id}: {card.Summary}");
///     }
///
///     // The subtopics of one topic, and one topic as text.
///     HelpCard? rules = catalog.Find("rules");
///     if (rules != null)
///     {
///         foreach (HelpCard child in catalog.GetChildren(rules))
///         {
///             Console.WriteLine($"  {child.Id}");
///         }
///
///         Console.WriteLine(catalog.Render(rules, new HelpRenderOptions { Format = HelpFormat.Text }));
///     }
///     </code>
/// </example>
public static class Ste100MarkHelp
{
    /// <summary>
    ///     The name of the library source: the <c>name</c> of its <c>_source.md</c>, which external links and the
    ///     <c>source</c> of the cards carry.
    /// </summary>
    public const string SourceName = "ste100mark-core";

    /// <summary>
    ///     Gets the identifiers of the root cards of the library, in the order they are listed: <c>rules</c>,
    ///     <c>configuration</c>, <c>dictionaries</c>, <c>suppressions</c>, <c>output</c>, and <c>library</c>.
    /// </summary>
    /// <remarks>
    ///     <see cref="Catalog"/> is built with exactly these roots expected, so a root card cannot be added or
    ///     removed without this list (and the tests that go with it) being updated. A host that composes the library
    ///     cards with its own lists these identifiers before its own roots, because DemaConsulting.HelpCards lists
    ///     the roots of each source in the order in which the sources were added.
    /// </remarks>
    public static IReadOnlyList<string> RootIds { get; } = Array.AsReadOnly(
    [
        "rules", "configuration", "dictionaries", "suppressions", "output", "library"
    ]);

    /// <summary>
    ///     Gets the values of the <c>{{name}}</c> tokens of the library cards, taken from the constants and defaults
    ///     of the code, so that the limits that the cards state are always the limits of this build.
    /// </summary>
    /// <remarks>
    ///     The numbers are formatted with the invariant culture and without thousands separators.
    /// </remarks>
    internal static IReadOnlyDictionary<string, string> Tokens { get; } = CreateTokens();

    /// <summary>
    ///     Gets the source of the library cards: the cards embedded in this assembly, with the tokens of the code.
    /// </summary>
    /// <remarks>
    ///     Creating the source reads nothing; the cards are read when a catalog is created from it. A host imports
    ///     this source into its own (<c>HelpSource.Imports</c>) to extend or link to the library cards.
    /// </remarks>
    public static HelpSource Source { get; } = HelpSource.FromAssembly(typeof(Ste100MarkHelp).Assembly).WithTokens(Tokens);

    /// <summary>
    ///     The catalog of the library cards, built on first use (declared after the lists it reads, so that they are
    ///     initialized first).
    /// </summary>
    private static readonly Lazy<HelpCatalog> LibraryCatalog = new(
        () => HelpCatalog.Create(builder => Configure(builder).ExpectedRoots(RootIds)),
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    ///     Gets the catalog of the library cards, built on first use and shared afterwards.
    /// </summary>
    /// <remarks>
    ///     Use <c>Filter</c> on it to give a reader only some tags (see <see cref="HelpTags"/>), <c>Find</c> to
    ///     resolve a path such as <c>rules/length</c>, and <c>Render</c> to write a card as text, Markdown, or JSON.
    ///     <c>Roots</c> holds only the top-level topics (the same as <see cref="RootIds"/>); <c>Cards</c> holds every
    ///     topic, the children too, and <c>GetChildren</c> the subtopics of one card.
    ///     The catalog is immutable, so one instance serves every thread.
    /// </remarks>
    /// <exception cref="HelpCatalogException">
    ///     Thrown when an embedded card is defective. The unit tests build the catalog, so a defect fails the build
    ///     and not a user.
    /// </exception>
    public static HelpCatalog Catalog => LibraryCatalog.Value;

    /// <summary>
    ///     Adds the library cards to a catalog builder, with the closed tag vocabulary of <see cref="HelpTags"/>.
    /// </summary>
    /// <remarks>
    ///     This is the one place that says how the library cards are composed, so the library catalog, the combined
    ///     catalog of a host, and the validation tests all compose them in the same way. Every card must have at
    ///     least one tag of <see cref="HelpTags.ScopeTags"/> and only tags of <see cref="HelpTags.All"/>. Add the
    ///     cards of the host after this call, and list <see cref="RootIds"/> first when you set the expected roots.
    /// </remarks>
    /// <param name="builder">The builder to configure. Must not be null.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder"/> is null.</exception>
    public static HelpCatalogBuilder Configure(HelpCatalogBuilder builder)
    {
        // The vocabulary belongs to the library, so a host never repeats it
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddSource(Source).TagVocabulary(HelpTags.All, HelpTags.ScopeTags);
    }

    /// <summary>
    ///     Creates the token table from the constants and defaults of the code.
    /// </summary>
    /// <returns>The token values.</returns>
    private static Dictionary<string, string> CreateTokens()
    {
        // The defaults of a new configuration are the defaults that the cards state
        var rules = new RulesConfig();
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["configFile"] = LintConfig.DefaultFileName,
            ["maxWordsDescriptive"] = Format(rules.MaxWordsDescriptive),
            ["maxWordsProcedure"] = Format(rules.MaxWordsProcedure),
            ["maxSentencesParagraph"] = Format(rules.MaxSentencesParagraph),
            ["detailedSchema"] = DiagnosticReporter.DetailedSchema,
            ["contextLinesDefault"] = Format(LinterOptions.DefaultContextLines),
            ["contextLinesMax"] = Format(LinterOptions.MaxContextLines)
        };
    }

    /// <summary>
    ///     Formats a number with the invariant culture.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The digits, without a thousands separator.</returns>
    private static string Format(IFormattable value) => value.ToString(null, CultureInfo.InvariantCulture);
}
