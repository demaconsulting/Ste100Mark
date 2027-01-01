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
using System.Text.Json;
using System.Text.RegularExpressions;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Loading;
using DemaConsulting.HelpCards.Presentation;
using DemaConsulting.HelpCards.Testing;
using DemaConsulting.Ste100Mark.Core.Help;
using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Core.Tests.Help;

/// <summary>
///     Unit tests for the Ste100MarkHelp and HelpTags classes: the library help cards build into a catalog
///     alone, so a defective card fails the build and not a user.
/// </summary>
public class Ste100MarkHelpTests
{
    /// <summary>
    ///     Matches a command-line option: two dashes, a letter, and at least one more letter, digit, or dash, not
    ///     preceded by a word character or a dash.
    /// </summary>
    private static readonly Regex CommandLineOption =
        new(@"(?<![\w-])--[a-z][a-z0-9-]+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>
    ///     Matches a C# string literal, which holds prose and no API names.
    /// </summary>
    private static readonly Regex StringLiteral =
        new("\"[^\"\\n]*\"", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>
    ///     Matches an inline code span of a card body and captures its text.
    /// </summary>
    private static readonly Regex CodeSpan =
        new(@"`([^`\n]+)`", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>
    ///     Matches a PascalCase name that starts with an upper-case letter and has a lower-case letter or a digit
    ///     after it, such as a type or a member name in a code span.
    /// </summary>
    private static readonly Regex PascalCaseName =
        new(@"\b[A-Z][A-Za-z0-9]*[a-z0-9][A-Za-z0-9]*\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>
    ///     A host overlay that extends the <c>rules</c> card and links a card of the library and one of its own.
    /// </summary>
    private const string RulesOverlay =
        "---\nextends: rules\nsee-also:\n  - widgets\n---\n\n## Host rules\n\nSee [[configuration]] and [[widgets]].";

    /// <summary>
    ///     A host card, a new root of the combined catalog.
    /// </summary>
    private const string WidgetsCard =
        "---\ntitle: Widgets\nsummary: The widgets of the host.\ntags:\n  - reference\n---\n\nThe widgets follow [[rules]].";

    /// <summary>
    ///     Test that the tag lists are the closed vocabulary: the three purpose tags, each once, and the scope tags
    ///     are the same tags.
    /// </summary>
    [Fact]
    public void HelpTags_All_IsThePurposeTagsInOrder()
    {
        // Act
        var all = HelpTags.All;

        // Assert
        Assert.Equal([HelpTags.Tutorial, HelpTags.Reference, HelpTags.Troubleshooting], all);
        Assert.Equal(["tutorial", "reference", "troubleshooting"], all);
        Assert.Equal(all, HelpTags.ScopeTags);
    }

    /// <summary>
    ///     Test that the library tokens are the live defaults of the code, formatted with the invariant culture,
    ///     and that the tool's tokens are not among them.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Tokens_AreTheCodeDefaults()
    {
        // Arrange
        var rules = new RulesConfig();

        // Act
        var tokens = Ste100MarkHelp.Tokens;

        // Assert
        Assert.Equal(LintConfig.DefaultFileName, tokens["configFile"]);
        Assert.Equal(rules.MaxWordsDescriptive.ToString(CultureInfo.InvariantCulture), tokens["maxWordsDescriptive"]);
        Assert.Equal(rules.MaxWordsProcedure.ToString(CultureInfo.InvariantCulture), tokens["maxWordsProcedure"]);
        Assert.Equal(rules.MaxSentencesParagraph.ToString(CultureInfo.InvariantCulture), tokens["maxSentencesParagraph"]);
        Assert.Equal(DiagnosticReporter.DetailedSchema, tokens["detailedSchema"]);
        Assert.Equal(LinterOptions.DefaultContextLines.ToString(CultureInfo.InvariantCulture), tokens["contextLinesDefault"]);
        Assert.Equal(LinterOptions.MaxContextLines.ToString(CultureInfo.InvariantCulture), tokens["contextLinesMax"]);
        Assert.False(tokens.ContainsKey("tool"));
    }

    /// <summary>
    ///     Test that the library source is named and holds the embedded cards: a catalog built from it alone has the
    ///     library roots and a card with its example file.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Source_LoadsTheEmbeddedCardsAndExamples()
    {
        // Act: a catalog of the source alone
        var catalog = HelpCatalog.Create(builder => builder.AddSource(Ste100MarkHelp.Source));

        // Assert: the source name, the roots, and an example read from its file next to the card
        Assert.Equal(Ste100MarkHelp.SourceName, Assert.Single(catalog.Sources).Name);
        Assert.Equal(Ste100MarkHelp.RootIds, catalog.Roots.Select(c => c.Id));
        var terms = Assert.Single(catalog.Find("dictionaries")!.Examples, e => e.Name == "terms");
        Assert.Equal("terms.yaml", terms.FileName);
        Assert.StartsWith("utilize:", terms.Content, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that the library catalog is built once, the same instance on every thread.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Catalog_IsThreadSafe_AndReturnsTheSameInstance()
    {
        // Act: read the catalog from several threads at once
        var catalogs = new HelpCatalog[8];
        Parallel.For(0, catalogs.Length, i => catalogs[i] = Ste100MarkHelp.Catalog);

        // Assert
        Assert.All(catalogs, c => Assert.Same(Ste100MarkHelp.Catalog, c));
    }

    /// <summary>
    ///     Test that the library catalog has the library roots in order, every card tagged with a purpose tag, no
    ///     command-line example, and no text that names an option of the tool.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Catalog_HasTheLibraryRootsTagsAndNoCommandLineText()
    {
        // Act
        var catalog = Ste100MarkHelp.Catalog;

        // Assert: the roots, in order
        Assert.Equal(["rules", "configuration", "dictionaries", "suppressions", "output", "library"], Ste100MarkHelp.RootIds);
        Assert.Equal(Ste100MarkHelp.RootIds, catalog.Roots.Select(c => c.Id));

        // Assert: tags, source, and the absence of command-line text on every card
        foreach (var card in catalog.Cards)
        {
            Assert.Equal(Ste100MarkHelp.SourceName, card.SourceName);
            Assert.Contains(card.Tags, HelpTags.ScopeTags.Contains);
            Assert.DoesNotContain(card.Examples, e => e.Kind == HelpExample.CommandKind);
            Assert.DoesNotMatch(CommandLineOption, UserVisibleText(card));
        }
    }

    /// <summary>
    ///     Test that the scan for command-line text covers every user-visible field of a card and the
    ///     metadata of its examples, so an option in the title, aliases, or an example description cannot hide.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_UserVisibleText_CoversEveryCardFieldAndExampleMetadata()
    {
        // Arrange: a card whose every text field and example field carries a marker
        var host = HelpSource.FromFiles(
            new Dictionary<string, string>
            {
                ["marked.md"] =
                    "---\ntitle: MarkTitle\nsummary: MarkSummary\naliases:\n  - shortcut\ntags:\n  - reference\n" +
                    "see-also:\n  - rules\nexamples:\n  - name: sample\n    kind: snippet\n    language: markdown\n" +
                    "    file: sample-file.txt\n    description: MarkDescription\n---\n\nMarkBody",
                ["sample-file.txt"] = "MarkContent"
            },
            "marked").Imports(Ste100MarkHelp.Source);
        var catalog = HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(host));

        // Act
        var text = UserVisibleText(catalog.Find("marked")!);

        // Assert: every field of the card and of its example is in the scanned text
        string[] markers =
        [
            "MarkTitle", "MarkSummary", "shortcut", "reference", "rules", "sample", "snippet", "markdown",
            "sample-file.txt", "MarkDescription", "MarkContent", "MarkBody"
        ];
        Assert.All(markers, marker => Assert.Contains(marker, text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Joins every text a reader can see on a card: the identifier, title, summary, tags, aliases, links,
    ///     extension values, and body, and for each example its name, kind, language, file name, description,
    ///     content, and expected output.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>The joined text.</returns>
    private static string UserVisibleText(HelpCard card)
    {
        var parts = new List<string?> { card.Id, card.Title, card.Summary, card.Body };
        parts.AddRange(card.Tags);
        parts.AddRange(card.Aliases);
        parts.AddRange(card.SeeAlsoIds);
        parts.AddRange(card.ChildIds);
        parts.AddRange(card.Extensions.Keys);
        parts.AddRange(card.Extensions.Values);
        foreach (var example in card.Examples)
        {
            parts.AddRange([example.Name, example.Kind, example.Language, example.FileName, example.Description, example.Content]);
            parts.AddRange(example.Expect);
        }

        return string.Join('\n', parts.Where(p => !string.IsNullOrEmpty(p)));
    }

    /// <summary>
    ///     Test that every card of the library tree has a title, a summary, and a body, and that the rules root has
    ///     its four children.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Catalog_EveryCardHasTitleSummaryAndBody()
    {
        // Act
        var catalog = Ste100MarkHelp.Catalog;

        // Assert: every card is complete, and the rules root has its four children
        Assert.All(catalog.Cards, card =>
        {
            Assert.False(string.IsNullOrWhiteSpace(card.Title));
            Assert.False(string.IsNullOrWhiteSpace(card.Summary));
            Assert.False(string.IsNullOrWhiteSpace(card.Body));
        });
        Assert.Equal(
            ["rules/dictionary", "rules/length", "rules/punctuation", "rules/verbs"],
            catalog.Find("rules")!.ChildIds.Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Test that the configuration of the library cards applies the closed tag vocabulary: a host card with a
    ///     tag outside it, or without a purpose tag, fails the catalog with the rule of HelpCards.
    /// </summary>
    /// <param name="tags">The tags of the host card, comma separated; an empty text means no tag.</param>
    /// <param name="ruleId">The rule identifier expected.</param>
    [Theory]
    [InlineData("reference,nonsense", "tag-unknown")]
    [InlineData("", "tag-required")]
    public void Ste100MarkHelp_Configure_AppliesTheTagVocabulary(string tags, string ruleId)
    {
        // Arrange: a host source with one card
        var tagLines = tags.Length == 0
            ? string.Empty
            : "tags:\n" + string.Concat(tags.Split(',').Select(t => $"  - {t}\n"));
        var host = HelpSource.FromFiles(
            new Dictionary<string, string>
            {
                ["host.md"] = $"---\ntitle: Host\nsummary: A host card.\n{tagLines}---\n\nHost text."
            },
            "host");

        // Act
        var exception = Assert.Throws<HelpCatalogException>(() =>
            HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(host)));

        // Assert
        Assert.Contains(exception.Problems, p => p.RuleId == ruleId && p.File == "host.md");
    }

    /// <summary>
    ///     Test that a null builder is refused.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Configure_NullBuilder_ThrowsArgumentNullException()
    {
        // Act / Assert
        Assert.Throws<ArgumentNullException>(() => Ste100MarkHelp.Configure(null!));
    }

    /// <summary>
    ///     Test that a filter of the library catalog with a tag that is not in the vocabulary is refused, and that a
    ///     filter with a tag of it keeps the cards that carry the tag.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Catalog_Filter_UnknownTagIsRefused_KnownTagKeepsItsCards()
    {
        // Act / Assert
        Assert.Throws<ArgumentException>(() => Ste100MarkHelp.Catalog.Filter(["nonsense"]));
        var tutorials = Ste100MarkHelp.Catalog.Filter([HelpTags.Tutorial]);
        Assert.Contains(tutorials.Cards, c => c.Id == "library");
        Assert.DoesNotContain(tutorials.Cards, c => !c.Tags.Contains(HelpTags.Tutorial));
    }

    /// <summary>
    ///     Test that every library card passes the validator of DemaConsulting.HelpCards with every warning an
    ///     error: the expected roots, the tag vocabulary, links, tokens, and examples.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_LibraryCards_PassTheStrictValidation()
    {
        // Act
        var problems = HelpCardValidator.Validate(
            builder => Ste100MarkHelp.Configure(builder).ExpectedRoots(Ste100MarkHelp.RootIds),
            new HelpValidationOptions { WarningsAreErrors = true });

        // Assert
        Assert.True(
            problems.Count == 0,
            string.Join("\n", problems.Select(p => $"{p.RuleId} {p.File}:{p.Line} {p.Message}")));
    }

    /// <summary>
    ///     Test that every card of the library renders as text and as JSON with every token and link resolved.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_Catalog_EveryCardRendersAsTextAndJson()
    {
        // Arrange
        var catalog = Ste100MarkHelp.Catalog;

        // Act and assert: each card, through its path written with spaces and in upper case
        foreach (var card in catalog.Cards)
        {
            Assert.Same(card, catalog.Find(card.Id.Replace('/', ' ').ToUpperInvariant()));

            var text = catalog.Render(card);
            Assert.StartsWith($"# {card.Title}\n", text, StringComparison.Ordinal);
            Assert.DoesNotContain("{{", text, StringComparison.Ordinal);

            using var json = JsonDocument.Parse(catalog.Render(card, new HelpRenderOptions { Format = HelpFormat.Json }));
            Assert.Equal(card.Id, json.RootElement.GetProperty("id").GetString());
        }
    }

    /// <summary>
    ///     Test that the library card names the public types that a caller needs, and that each of them is an
    ///     exported type of the library, so the card cannot describe a type that does not exist.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_LibraryCard_NamesOnlyExportedTypes()
    {
        // Arrange: the card text (body and C# examples) and the public API of the library
        var card = Ste100MarkHelp.Catalog.Find("library")!;
        var exportedTypes = typeof(Linter).Assembly.GetExportedTypes();
        var typeNames = exportedTypes.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        var memberNames = exportedTypes
            .SelectMany(t => t.GetMembers())
            .Select(m => m.Name)
            .ToHashSet(StringComparer.Ordinal);
        var text = string.Join(
            '\n',
            card.Examples.Where(e => e.Language == "csharp").Select(e => StringLiteral.Replace(e.Content, string.Empty))
                .Concat(CodeSpan.Matches(card.Body).Select(m => m.Groups[1].Value)));

        // Act: every PascalCase name in a code span or a C# snippet must be a public API name, a name of the
        // snippets from the BCL, the FileScope names of the confine snippet, or a namespace name
        string[] bclAndNamespaces =
        [
            "Console", "WriteLine", "Add", "Error", "CancellationToken", "DemaConsulting", "Ste100Mark", "Core", "Linting",
            "Help", "FileScope", "Contained"
        ];
        var names = PascalCaseName.Matches(text).Select(m => m.Value).Distinct(StringComparer.Ordinal).ToList();
        var unknown = names
            .Where(n => !typeNames.Contains(n) && !memberNames.Contains(n) && !bclAndNamespaces.Contains(n))
            .Order(StringComparer.Ordinal)
            .ToList();

        // Assert: nothing the card names is missing from the public API, and the types it relies on are named
        Assert.True(unknown.Count == 0, "Names that are not public API or known BCL names: " + string.Join(", ", unknown));
        string[] required =
        [
            "Linter", "LintConfig", "LinterOptions", "LintResult", "DiagnosticReporter", "ReportOptions",
            "RuleCatalog", "LintConfigurationException", "Ste100MarkHelp", "RulesConfig", "Profile", "DictionaryConfig",
            "LintMode", "Severity", "Diagnostic", "OutputFormat"
        ];
        Assert.All(required, name =>
        {
            Assert.Contains(name, names);
            Assert.Contains(name, typeNames);
        });
    }

    /// <summary>
    ///     Test that a host's overlay and own card, in a source that imports the library source, are layered on the
    ///     library cards, and that the library catalog does not change.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_HostSource_IsLayeredOnTheLibraryCards()
    {
        // Act
        var merged = HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(HostSource(WidgetsCard)));

        // Assert: the host card is a new root after the library roots, and the overlay is appended to the library card
        Assert.Equal("widgets", merged.Roots[^1].Id);
        var rules = merged.Find("rules")!;
        Assert.StartsWith(Ste100MarkHelp.Catalog.Find("rules")!.Body, rules.Body, StringComparison.Ordinal);
        Assert.Contains("## Host rules", rules.Body, StringComparison.Ordinal);
        Assert.Contains("widgets", rules.SeeAlsoIds);

        // Assert: the library catalog is unchanged
        Assert.Null(Ste100MarkHelp.Catalog.Find("widgets"));
        Assert.DoesNotContain("Host rules", Ste100MarkHelp.Catalog.Find("rules")!.Body, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that a host card that links a card that does not exist fails the catalog with the file of the link.
    /// </summary>
    [Fact]
    public void Ste100MarkHelp_HostSource_BrokenLink_FailsWithTheFile()
    {
        // Arrange
        var broken = WidgetsCard.Replace("[[rules]]", "[[nothing]]", StringComparison.Ordinal);

        // Act
        var exception = Assert.Throws<HelpCatalogException>(() =>
            HelpCatalog.Create(builder => Ste100MarkHelp.Configure(builder).AddSource(HostSource(broken))));

        // Assert
        var problem = Assert.Single(exception.Problems);
        Assert.Equal("widgets.md", problem.File);
        Assert.Contains("nothing", problem.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Creates the source of a host: the overlay of <c>rules</c> and a widgets card, importing the library source.
    /// </summary>
    /// <param name="widgets">The text of the widgets card.</param>
    /// <returns>The source.</returns>
    private static HelpSource HostSource(string widgets) =>
        HelpSource.FromFiles(
                new Dictionary<string, string> { ["rules.md"] = RulesOverlay, ["widgets.md"] = widgets },
                "host")
            .Imports(Ste100MarkHelp.Source);
}
