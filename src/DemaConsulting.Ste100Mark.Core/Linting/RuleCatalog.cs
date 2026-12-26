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

using System.Text.Json;
using System.Text.Json.Serialization;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     The machine-readable catalog of every rule code the linter can emit.
/// </summary>
/// <remarks>
///     <para>
///     This is the single source of truth for rule <em>metadata</em> (title, classification,
///     suggestion kind, applicable modes); <see cref="RuleCodes"/> holds the code <em>strings</em>.
///     The command-line tool prints <see cref="ToJson"/> for <c>--list-rules</c>. The catalog is
///     static, immutable, and thread-safe; reading it costs nothing and does not load any dictionary.
///     </para>
///     <para>
///     <b>What the catalog does not hold.</b> A <see cref="RuleCatalogEntry"/> has no default severity
///     and no long explanation. The human-readable description of a rule is
///     <see cref="RuleCatalogEntry.Title"/>. The default severity of every rule, and the setting that
///     changes it, are in the table below. The longer explanation of each rule, with examples of
///     the fix, is in the <c>rules</c> help topic and its children (<c>rules/length</c>,
///     <c>rules/punctuation</c>, <c>rules/dictionary</c>, <c>rules/verbs</c>) of
///     <c>Ste100MarkHelp.Catalog</c> in the <c>DemaConsulting.Ste100Mark.Core.Help</c> namespace.
///     </para>
///     <para>
///     <b>Rule codes, default severities, and settings.</b> A finding has the severity
///     <see cref="Severity.Error"/> or <see cref="Severity.Warn"/>, never <see cref="Severity.Off"/>:
///     <see cref="Severity.Off"/> only switches a rule off. Strict mode
///     (<see cref="LinterOptions.Strict"/>) does not change the severity of a finding. It only makes
///     <see cref="LintResult.Outcome"/> <see cref="LintOutcome.Failed"/> when a warning exists, as if
///     every warning were an error, so a warning is still reported as <c>warn</c>. The word limits
///     are 20 words (procedure) and 25 words (descriptive) by default, and the paragraph cap is 6
///     sentences.
///     </para>
///     <list type="table">
///         <listheader>
///             <term>Code (<see cref="RuleCatalogEntry.Classification"/>)</term>
///             <description>Meaning, default severity, setting that changes it, and help topic</description>
///         </listheader>
///         <item>
///             <term><c>STE100-4.1</c> (official)</term>
///             <description>
///                 A sentence has more words than the limit of its mode. Default severity: Error, always.
///                 Setting: the limits <see cref="RulesConfig.MaxWordsProcedure"/> and
///                 <see cref="RulesConfig.MaxWordsDescriptive"/>; there is no off switch. Topic: <c>rules/length</c>.
///             </description>
///         </item>
///         <item>
///             <term><c>STE100-8.1</c> (official)</term>
///             <description>
///                 The prose has a semicolon. Default severity: Error, always. Setting:
///                 <see cref="RulesConfig.AllowSemicolons"/> set to <see langword="true"/> switches the rule off.
///                 Topic: <c>rules/punctuation</c>.
///             </description>
///         </item>
///         <item>
///             <term><c>STE100-4.2</c> (official)</term>
///             <description>
///                 The prose has a contraction. Default severity: Error, always. Setting:
///                 <see cref="RulesConfig.AllowContractions"/> set to <see langword="true"/> switches the rule off.
///                 Topic: <c>rules/punctuation</c>.
///             </description>
///         </item>
///         <item>
///             <term><c>STE100-DICT</c> (mechanical)</term>
///             <description>
///                 A word or phrase of the effective dictionary, or a deprecated term, is used; the suggestion names
///                 the approved word. Default severity: Error, always (the same for a deprecated term). Setting:
///                 <see cref="DictionaryConfig.Enabled"/> set to <see langword="false"/> switches the whole check off,
///                 and the other <see cref="DictionaryConfig"/> settings change which words it reports. Where the
///                 part of speech of a word decides which dictionary sense applies, the check uses a heuristic
///                 tagger, so it can miss a word or report one in those cases.
///                 Topic: <c>rules/dictionary</c>.
///             </description>
///         </item>
///         <item>
///             <term><c>STE100-ADV-PARA</c> (advisory)</term>
///             <description>
///                 A paragraph has more sentences than the cap. Default severity: Warn, always; the severity cannot
///                 change. Setting: <see cref="RulesConfig.MaxSentencesParagraph"/> sets the cap (default 6), and 0
///                 switches the rule off. Topic: <c>rules/length</c>.
///             </description>
///         </item>
///         <item>
///             <term><c>STE100-ADV-PASSIVE</c> (advisory)</term>
///             <description>
///                 A sentence may be in the passive voice, such as "was completed" (a heuristic). Default severity:
///                 Warn. Setting: <see cref="RulesConfig.PassiveVoice"/> is <see cref="Severity.Off"/>,
///                 <see cref="Severity.Warn"/>, or <see cref="Severity.Error"/>. Topic: <c>rules/verbs</c>.
///             </description>
///         </item>
///         <item>
///             <term><c>STE100-ADV-COMPLEXVERB</c> (advisory)</term>
///             <description>
///                 A sentence uses a perfect or modal-perfect tense (a heuristic). Default severity: Warn. Setting:
///                 <see cref="RulesConfig.ComplexVerb"/> is <see cref="Severity.Off"/>,
///                 <see cref="Severity.Warn"/>, or <see cref="Severity.Error"/>. Topic: <c>rules/verbs</c>.
///             </description>
///         </item>
///         <item>
///             <term><c>STE100-ADV-INGFORM</c> (advisory)</term>
///             <description>
///                 A sentence uses an <c>-ing</c> word as a verb, such as "is checking"; a noun or an adjective is
///                 not reported (a heuristic). Default severity: Warn. Setting: <see cref="RulesConfig.IngForm"/> is
///                 <see cref="Severity.Off"/>, <see cref="Severity.Warn"/>, or <see cref="Severity.Error"/>.
///                 Topic: <c>rules/verbs</c>.
///             </description>
///         </item>
///     </list>
/// </remarks>
/// <example>
///     List the rules with their descriptions, read the longer explanation of one rule from the help
///     topic, or get the same JSON document as the <c>--list-rules</c> option of the tool:
///     <code language="csharp">
///     using DemaConsulting.HelpCards.Presentation;
///     using DemaConsulting.Ste100Mark.Core.Help;
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     foreach (RuleCatalogEntry rule in RuleCatalog.Entries)
///     {
///         Console.WriteLine($"{rule.Code} ({rule.Classification}): {rule.Title}");
///     }
///
///     var topic = Ste100MarkHelp.Catalog.Find("rules/verbs");
///     if (topic != null)
///     {
///         Console.WriteLine(Ste100MarkHelp.Catalog.Render(topic, new HelpRenderOptions { Format = HelpFormat.Text }));
///     }
///
///     string json = RuleCatalog.ToJson();
///     </code>
/// </example>
public static partial class RuleCatalog
{
    /// <summary>
    ///     Gets the full list of rule catalog entries, one per rule code the linter can emit, in a
    ///     fixed order. The list is read-only and never <see langword="null"/>.
    /// </summary>
    public static IReadOnlyList<RuleCatalogEntry> Entries { get; } =
    [
        new RuleCatalogEntry(
            RuleCodes.SentenceWordLimit,
            "Sentence word-count limit (Rules 4.1, 8.4-8.7).",
            Classification: "official",
            SuggestionKind: "advice",
            Modes: ["procedure", "descriptive"]),
        new RuleCatalogEntry(
            RuleCodes.NoSemicolons,
            "No semicolons (Rule 8.1).",
            Classification: "official",
            SuggestionKind: "advice",
            Modes: ["procedure", "descriptive"]),
        new RuleCatalogEntry(
            RuleCodes.NoContractions,
            "No contractions (Rule 4.2).",
            Classification: "official",
            SuggestionKind: "advice",
            Modes: ["procedure", "descriptive"]),
        new RuleCatalogEntry(
            RuleCodes.Dictionary,
            "Dictionary/vocabulary enforcement against the effective (default or configured) dictionary.",
            Classification: "mechanical",
            SuggestionKind: "citationForm",
            Modes: ["procedure", "descriptive"]),
        new RuleCatalogEntry(
            RuleCodes.AdvisoryParagraphLength,
            "Paragraph sentence-count cap (advisory heuristic, not an official STE100 rule).",
            Classification: "advisory",
            SuggestionKind: "advice",
            Modes: ["procedure", "descriptive"]),
        new RuleCatalogEntry(
            RuleCodes.AdvisoryPassiveVoice,
            "Passive-voice detection (advisory heuristic, not an official STE100 rule).",
            Classification: "advisory",
            SuggestionKind: "advice",
            Modes: ["procedure", "descriptive"]),
        new RuleCatalogEntry(
            RuleCodes.AdvisoryComplexVerb,
            "Perfect/modal-perfect tense detection (advisory heuristic, not an official STE100 rule).",
            Classification: "advisory",
            SuggestionKind: "advice",
            Modes: ["procedure", "descriptive"]),
        new RuleCatalogEntry(
            RuleCodes.AdvisoryIngForm,
            "-ing form detection (advisory heuristic, not an official STE100 rule).",
            Classification: "advisory",
            SuggestionKind: "advice",
            Modes: ["procedure", "descriptive"])
    ];

    /// <summary>
    ///     Serializes <see cref="Entries"/> as a single, stable-schema JSON array (camel-case
    ///     property names, indented).
    /// </summary>
    /// <returns>The JSON document text; the same text the command-line tool prints for <c>--list-rules</c>.</returns>
    public static string ToJson()
    {
        return JsonSerializer.Serialize(Entries, RuleCatalogJsonContext.Default.IReadOnlyListRuleCatalogEntry);
    }

    /// <summary>
    ///     Source-generated JSON serialization context, required for reflection-free, trimming- and
    ///     AOT-safe <see cref="JsonSerializer"/> usage.
    /// </summary>
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
    [JsonSerializable(typeof(IReadOnlyList<RuleCatalogEntry>))]
    private sealed partial class RuleCatalogJsonContext : JsonSerializerContext;
}

/// <summary>
///     A single rule catalog entry describing one rule code the linter can emit.
/// </summary>
/// <param name="Code">The stable rule identifier, for example <c>STE100-4.1</c>.</param>
/// <param name="Title">
///     Short human-readable description of what the rule checks. This is the only description property;
///     the entry has no default severity and no long explanation. The default severity of each rule is in
///     the table in the remarks of <see cref="RuleCatalog"/>, and the longer explanation is in the
///     <c>rules</c> help topic (<c>Ste100MarkHelp.Catalog.Find("rules")</c>).
/// </param>
/// <param name="Classification">
///     <c>"official"</c> for an actual ASD-STE100 numbered rule; <c>"mechanical"</c> for a
///     tool-defined check that is driven by a dictionary lookup and is not itself a numbered
///     ASD-STE100 rule (for example <c>STE100-DICT</c>); or <c>"advisory"</c> for a heuristic that
///     may under- or over-detect and is not itself a numbered ASD-STE100 rule (for example
///     <c>STE100-ADV-PASSIVE</c>). A mechanical check is predictable: the same text and
///     configuration always give the same findings. It is not exact: when the part of speech of a
///     word decides whether a dictionary sense applies, the check resolves the part of speech with
///     a heuristic tagger, so it can still miss a word or report one in those cases. A bare
///     official/advisory boolean cannot express this difference.
/// </param>
/// <param name="SuggestionKind">
///     <c>"advice"</c> when the rule's suggestion is free prose advice, or <c>"citationForm"</c>
///     when the rule's suggestion is an ASD-STE100 dictionary citation-form replacement.
/// </param>
/// <param name="Modes">The linting mode(s) (<c>"procedure"</c>, <c>"descriptive"</c>) the rule applies in.</param>
public sealed record RuleCatalogEntry(
    string Code,
    string Title,
    string Classification,
    string SuggestionKind,
    IReadOnlyList<string> Modes);
