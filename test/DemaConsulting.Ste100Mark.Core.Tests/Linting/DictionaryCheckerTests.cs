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

using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

using PartOfSpeech = DemaConsulting.Ste100Mark.Core.Linting.PartOfSpeech;

/// <summary>
///     Unit tests for the DictionaryChecker class.
/// </summary>
public class DictionaryCheckerTests
{
    /// <summary>A resolver that is always inconclusive, so every sense is reported as ambiguous.</summary>
    private static readonly IPartOfSpeechResolver Inconclusive = new FixedPartOfSpeechResolver(null);

    /// <summary>
    ///     Test that a disallowed embedded term is flagged with the correct rule code and suggestion.
    /// </summary>
    [Fact]
    public void Evaluate_DisallowedEmbeddedTerm_FlagsDiagnosticWithSuggestion()
    {
        // Arrange: the embedded dictionary's "utilize" entry
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("STE100-DICT", diagnostic.RuleCode);
        Assert.Equal(Severity.Error, diagnostic.Severity);
        Assert.Equal("use", diagnostic.Suggestion);
    }

    /// <summary>
    ///     Test that a dictionary violation positioned on a later line of a multi-line paragraph
    ///     reports that sentence's own source line, not the paragraph's first line. Regression test
    ///     for the reported bug where every dictionary finding in a multi-line paragraph was
    ///     reported at the paragraph's start line regardless of where the disallowed term actually
    ///     appeared.
    /// </summary>
    [Fact]
    public void Evaluate_DisallowedTermOnLaterLineOfMultiLineParagraph_ReportsThatLine()
    {
        // Arrange: a four-line paragraph (extracted end-to-end, so line numbers are real), where
        // only the fourth line contains a disallowed embedded-dictionary term ("utilize").
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        var markdown = string.Join(
            '\n',
            "The first line has no issue.",
            "The second line has no issue.",
            "The third line has no issue.",
            "Please utilize the tool on the fourth line.");
        var segments = MarkdownProseExtractor.Extract(markdown);

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the diagnostic reports line 4 (where "utilize" appears), not line 1 (the
        // paragraph's start line).
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(4, diagnostic.Line);
    }

    /// <summary>
    ///     Test that a multi-word disallowed phrase is matched even across normal whitespace.
    /// </summary>
    [Fact]
    public void Evaluate_MultiWordPhrase_FlagsDiagnostic()
    {
        // Arrange: the embedded dictionary's "prior to" entry
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Check the oil prior to driving.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("before", diagnostic.Suggestion);
    }

    /// <summary>
    ///     Test that matching is case-insensitive.
    /// </summary>
    [Fact]
    public void Evaluate_DifferentCasing_StillFlagsDiagnostic()
    {
        // Arrange: the embedded dictionary's "utilize" entry, capitalized differently in prose
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("UTILIZE the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that matching is whole-word only: a term embedded within an unrelated longer word
    ///     is not flagged, even with word-form matching enabled.
    /// </summary>
    [Fact]
    public void Evaluate_TermEmbeddedInLongerWord_NotFlagged()
    {
        // Arrange: "utilizer" is not an inflected form of "utilize", so it must not match
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("The utilizer was ready yesterday.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that prose containing no disallowed terms produces no diagnostics.
    /// </summary>
    [Fact]
    public void Evaluate_NoDisallowedTerms_ReturnsNoDiagnostics()
    {
        // Arrange: a sentence with no disallowed vocabulary
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Open the panel and check the display.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a project-supplied dictionary override changes the reported suggestion.
    /// </summary>
    [Fact]
    public void Evaluate_InlineOverriddenTerm_UsesOverriddenSuggestion()
    {
        // Arrange: override the embedded "utilize" entry's alternative via inline config
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["utilize"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["employ"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("employ", diagnostic.Suggestion);
    }

    /// <summary>
    ///     Test that an allow-listed term is no longer flagged.
    /// </summary>
    [Fact]
    public void Evaluate_AllowListedTerm_NotFlagged()
    {
        // Arrange: allow-list "utilize"
        var config = new LintConfig { Dictionary = new DictionaryConfig { Allow = ["utilize"] } };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a term is not flagged when it appears in the per-file
    ///     <c>extraAllowedTerms</c> collection, even though the merged dictionary itself still
    ///     disallows it - the mechanism <see cref="LintConfig.ResolveAllowedTerms"/> uses to permit
    ///     "shall" for a requirements-documents profile without allow-listing it project-wide.
    /// </summary>
    [Fact]
    public void Evaluate_TermInExtraAllowedTerms_NotFlagged()
    {
        // Arrange: "utilize" remains disallowed in the merged dictionary, but is passed as a
        // per-file allowed term (simulating a matching profile's dictionary allow delta)
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, extraAllowedTerms: ["utilize"]);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that <c>extraAllowedTerms</c> matching is case-insensitive, consistent with every
    ///     other dictionary term comparison in this checker.
    /// </summary>
    [Fact]
    public void Evaluate_ExtraAllowedTermsDifferentCasing_StillSuppressesDiagnostic()
    {
        // Arrange: the extra-allowed term is supplied in a different case than the dictionary key
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, extraAllowedTerms: ["UTILIZE"]);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that supplying an unrelated <c>extraAllowedTerms</c> entry does not suppress a
    ///     different disallowed term still present in the segment.
    /// </summary>
    [Fact]
    public void Evaluate_ExtraAllowedTermsUnrelatedTerm_StillFlagsOtherDisallowedTerm()
    {
        // Arrange: allow "shall" (not present in this prose) while "utilize" remains disallowed
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, extraAllowedTerms: ["shall"]);

        // Assert: "utilize" is still reported since it was not in the extra-allowed set
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that a single-sense term is still reported using its one sense when the resolver
    ///     is inconclusive (no confident noun or verb answer), and that a single-sense entry's
    ///     message is never POS-labeled.
    /// </summary>
    [Fact]
    public void Evaluate_SingleSenseTerm_InconclusiveContext_ReportedWithoutPosLabel()
    {
        // Arrange: "utilize" is a single-sense, verb-only embedded entry; "Please" gives the
        // tagger no confident noun or verb answer for it, so the resolver is inconclusive and the
        // sole sense is reported.
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: reported with its one sense's suggestion, no POS label
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("use", diagnostic.Suggestion);
        Assert.DoesNotContain("used as a", diagnostic.Message);
        Assert.DoesNotContain("ambiguous", diagnostic.Message);
        var citation = Assert.Single(diagnostic.Citations!);
        Assert.Equal("use", citation.Term);
        Assert.Equal("verb", citation.Pos);
    }

    /// <summary>
    ///     Test that a single-sense term is suppressed (no diagnostic) when the resolver
    ///     confidently resolves a grammatical role that the term's one sense does not restrict -
    ///     the regression case for the "POS fallback never runs for single-sense entries" bug.
    /// </summary>
    [Fact]
    public void Evaluate_SingleSenseVerbOnlyTerm_ConfidentNounContext_NotFlagged()
    {
        // Arrange: "utilize" is a single-sense, verb-only embedded entry. The resolver is fixed
        // to a confident Noun, which the verb-only entry does not restrict.
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Check the utilize option.", 1, SegmentRole.Paragraph)];

        // Act: the resolver is fixed to Noun so that this test exercises the checker's sense
        // selection independently of tagger accuracy ("utilize" is not a real noun)
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Noun));

        // Assert: not disallowed in this (noun) role, so no diagnostic is reported
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a multi-sense term is suppressed (no diagnostic) when the resolver confidently
    ///     resolves a grammatical role that none of the term's senses cover (for example, an
    ///     entry with only adjective/verb senses matched in a confident noun context).
    /// </summary>
    [Fact]
    public void Evaluate_MultiSenseTerm_ConfidentRoleMatchesNoSense_NotFlagged()
    {
        // Arrange: a project-supplied entry with adjective and verb senses only (no noun sense).
        // In "Set the reverse to neutral." a confident noun role is injected (the real tagger answers
        // 0.92 here, below the minimum confidence), which matches neither sense.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["reverse"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Adjective, Alternatives = ["opposite"] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["turn around"] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Set the reverse to neutral.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Noun));

        // Assert: the confident noun role matches neither the adjective nor verb sense
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a multi-sense term in a confident noun-leaning context (preceded by an
    ///     article) reports only the noun sense.
    /// </summary>
    [Fact]
    public void Evaluate_MultiSenseTerm_NounContext_ReportsNounSense()
    {
        // Arrange: the embedded "impact" entry has a noun sense (effect) and a verb sense (affect)
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("The impact was clear.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: only the noun sense is reported
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("effect", diagnostic.Suggestion);
        Assert.Contains("used as a noun", diagnostic.Message);
        var citation = Assert.Single(diagnostic.Citations!);
        Assert.Equal("effect", citation.Term);
        Assert.Equal("noun", citation.Pos);
    }

    /// <summary>
    ///     Test that a multi-sense term in a confident verb-leaning context (preceded by a modal
    ///     auxiliary) reports only the verb sense.
    /// </summary>
    [Fact]
    public void Evaluate_MultiSenseTerm_VerbContext_ReportsVerbSense()
    {
        // Arrange: the embedded "impact" entry has a noun sense (effect) and a verb sense (affect)
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("This will impact the results.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: only the verb sense is reported
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("affect", diagnostic.Suggestion);
        Assert.Contains("used as a verb", diagnostic.Message);
        var citation = Assert.Single(diagnostic.Citations!);
        Assert.Equal("affect", citation.Term);
        Assert.Equal("verb", citation.Pos);
    }

    /// <summary>
    ///     Test that a multi-sense term with no confidently-resolving context signal reports every
    ///     sense, labeled as ambiguous.
    /// </summary>
    [Fact]
    public void Evaluate_MultiSenseTerm_AmbiguousContext_ReportsAllSensesAmbiguous()
    {
        // Arrange: no signal word around the match; adding a finite verb elsewhere in the segment
        // keeps the whole-segment noun signal from firing here.
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("They discuss Impact sometimes. The team operates daily.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: Inconclusive);

        // Assert: both senses are reported, clearly labeled as ambiguous
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains(
            "Ambiguous part of speech for 'Impact' \u2014 possible corrections: as a noun, use 'effect'; as a verb, use 'affect'.",
            diagnostic.Message);
        Assert.Contains("effect", diagnostic.Suggestion);
        Assert.Contains("affect", diagnostic.Suggestion);
        Assert.NotNull(diagnostic.Citations);
        Assert.Equal(2, diagnostic.Citations.Count);
        Assert.Contains(diagnostic.Citations, c => c is { Term: "effect", Pos: "noun" });
        Assert.Contains(diagnostic.Citations, c => c is { Term: "affect", Pos: "verb" });
    }

    /// <summary>
    ///     Test that an ambiguous multi-sense term, where one candidate sense has no alternatives
    ///     at all (a pure role restriction with no suggested replacement word), does not leave a
    ///     stray leading-space/bare-part-of-speech fragment (for example " (adjective)") in the
    ///     combined suggestion string, while its role restriction remains visible in the
    ///     diagnostic message. Regression test for a reported defect where such a fragment leaked
    ///     formatting into the suggestion data.
    /// </summary>
    [Fact]
    public void Evaluate_AmbiguousTerm_CandidateWithNoAlternatives_SuggestionHasNoEmptyFragment()
    {
        // Arrange: a project-supplied entry with a noun sense offering a real alternative, and an
        // adjective sense that is simply disallowed with no suggested replacement word. Ambiguous
        // context (no confident noun or verb answer) reports both candidates together.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["gauge"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["dial"] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Adjective, Alternatives = [] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("They discuss Gauge sometimes. The team operates daily.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: Inconclusive);

        // Assert: the alternatives-less candidate contributes no leading-space/empty-term
        // fragment to the suggestion, but its role restriction is still preserved in the message.
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("as a noun, use 'dial'", diagnostic.Message);
        Assert.Contains("as a adjective", diagnostic.Message);
        Assert.NotNull(diagnostic.Suggestion);
        Assert.DoesNotContain(" (adjective)", diagnostic.Suggestion);
        Assert.DoesNotContain("; (adjective)", diagnostic.Suggestion);
        Assert.Equal("dial (noun)", diagnostic.Suggestion);
        var citation = Assert.Single(diagnostic.Citations!);
        Assert.Equal("dial", citation.Term);
        Assert.Equal("noun", citation.Pos);
    }

    /// <summary>
    ///     Test that a confidently-resolved (single-sense) term with no alternatives at all -
    ///     disallowed outright with no suggested replacement word, and not purely
    ///     self-referential (there is no alternative list containing the headword to trigger that
    ///     path) - reports the generic "not an approved ASD-STE100-style term" message with both
    ///     <see cref="Diagnostic.Suggestion"/> and <see cref="Diagnostic.Citations"/> null.
    /// </summary>
    [Fact]
    public void Evaluate_ConfidentSingleSenseTermWithNoAlternatives_SuggestionAndCitationsAreNull()
    {
        // Arrange: "widget" is a single-sense noun entry that is simply disallowed with no
        // suggested replacement word.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["widget"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = [] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("The widget failed during the test.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the generic no-alternatives wording is used, and neither Suggestion nor
        // Citations offers a (nonexistent) replacement word.
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("it is not an approved ASD-STE100-style term", diagnostic.Message);
        Assert.Null(diagnostic.Suggestion);
        Assert.Null(diagnostic.Citations);
    }

    /// <summary>
    ///     Test that a confidently-resolved sense with exactly one alternative embeds it plainly,
    ///     with no "or" joining word.
    /// </summary>
    [Fact]
    public void Evaluate_ConfidentSenseSingleAlternative_NoOrInMessage()
    {
        // Arrange: the embedded "utilize" entry has a single alternative ("use")
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the single alternative is embedded with no "or" joining word
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("use 'use' instead", diagnostic.Message);
        Assert.DoesNotContain(" or ", diagnostic.Message);
    }

    /// <summary>
    ///     Test that a confidently-resolved sense with two alternatives joins them with "or" and no
    ///     Oxford comma.
    /// </summary>
    [Fact]
    public void Evaluate_ConfidentSenseTwoAlternatives_JoinsWithOrNoOxfordComma()
    {
        // Arrange: override "utilize" with a single, deterministic 2-alternative verb sense
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["utilize"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["employ", "use"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Please utilize the tool.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the two alternatives are joined with "or" and no Oxford comma
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("Avoid 'utilize'; use 'employ' or 'use' instead.", diagnostic.Message);
    }

    /// <summary>
    ///     Test that a confidently-resolved sense with three or more alternatives joins them with an
    ///     Oxford comma before the final "or", while the separate <see cref="Diagnostic.Suggestion"/>
    ///     field remains a plain comma-separated list.
    /// </summary>
    [Fact]
    public void Evaluate_ConfidentSenseThreeOrMoreAlternatives_JoinsWithOxfordCommaBeforeOr()
    {
        // Arrange: the new embedded "produce" entry has four alternatives (single-sense, no POS label)
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("They produce a lot of heat.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the message uses an Oxford comma before "or"; the suggestion stays a plain list
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("Avoid 'produce'; use 'cause', 'give', 'make', or 'supply' instead.", diagnostic.Message);
        Assert.Equal("cause, give, make, supply", diagnostic.Suggestion);
    }

    /// <summary>
    ///     Test that an ambiguous multi-sense term groups each sense's alternatives per part of
    ///     speech, applying both the 2-alternative and 3+-alternative join rules within the same
    ///     message.
    /// </summary>
    [Fact]
    public void Evaluate_AmbiguousMultiSenseTerm_GroupsAlternativesPerSenseWithNaturalJoin()
    {
        // Arrange: a fictitious, originally-authored term with a 2-alt noun sense and a 3-alt verb
        // sense, in a bare context with no confidently-resolving signal
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["deploy"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["setup", "arrangement"] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["place", "set up", "install"] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Deploy happens soon. The team operates daily.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: Inconclusive);

        // Assert: both senses are grouped and joined per the natural-language join rules
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(
            "Ambiguous part of speech for 'Deploy' \u2014 possible corrections: as a noun, use 'setup' or 'arrangement'; as a verb, use 'place', 'set up', or 'install'.",
            diagnostic.Message);
    }

    /// <summary>
    ///     Test that a single-sense, <c>pos: any</c> connector-phrase term is always reported
    ///     unconditionally, unaffected by any heuristic signal.
    /// </summary>
    [Fact]
    public void Evaluate_AnyPosSingleSenseTerm_AlwaysReported()
    {
        // Arrange: the embedded "prior to" entry is a single-sense, pos: any connector phrase
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Check the oil prior to driving.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: reported unconditionally with its one sense's suggestion
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("before", diagnostic.Suggestion);
        Assert.DoesNotContain("ambiguous", diagnostic.Message);
    }

    /// <summary>
    ///     Test that a disallowed term appearing only inside an inline code span is not flagged,
    ///     since inline code content is excluded from the dictionary check.
    /// </summary>
    [Fact]
    public void Evaluate_DisallowedTermOnlyInsideInlineCode_NotFlagged()
    {
        // Arrange: "utilize" appears only inside an inline code span
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Run the `utilize` flag.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a disallowed term appearing both inside an inline code span and in
    ///     surrounding prose in the same segment is flagged only for the prose occurrence.
    /// </summary>
    [Fact]
    public void Evaluate_DisallowedTermInsideAndOutsideInlineCode_FlagsOnlyProseOccurrence()
    {
        // Arrange: "utilize" appears once inside an inline code span and once as prose
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
        [
            new ProseSegment("Please utilize the tool, not the `utilize` flag.", 1, SegmentRole.Paragraph)
        ];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: exactly one diagnostic, for the prose occurrence
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Shared verbless-segment noun-signal fixture: <c>wash</c>, <c>pump</c> and <c>probe</c>
    ///     each have a single verb-only sense, while <c>arrangement</c> and <c>state</c> each have
    ///     a noun sense - matching the reported ASD-STE100 corpus false-positive shape (verb-only
    ///     entries used as nouns in verbless fragments alongside genuine noun-sense findings in
    ///     the same cell).
    /// </summary>
    private static LintDictionary VerblessSegmentFixtureDictionary()
    {
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["wash"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["clean"] }],
                    ["pump"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["move"] }],
                    ["probe"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["find"] }],
                    ["function"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["operate"] }],
                    ["arrangement"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["configuration"] }],
                    ["state"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["condition"] }]
                }
            }
        };
        return LintDictionary.Load(config, Directory.GetCurrentDirectory());
    }

    /// <summary>
    ///     Test that a verbless table-row cell using verb-only dictionary terms as a noun phrase
    ///     produces no diagnostics, for both the "wash" and "pump" terms in the same cell.
    /// </summary>
    [Fact]
    public void Evaluate_VerblessTableCellNounPhrase_NotFlagged()
    {
        // Arrange: "Wash pump" - a verbless noun-phrase cell. A resolver that confidently reports
        // a noun verifies that the checker suppresses verb-only entries in a noun phrase.
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Wash pump", 1, SegmentRole.TableRow)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Noun));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a verbless table-header cell using a verb-only dictionary term as a noun
    ///     label produces no diagnostic.
    /// </summary>
    [Fact]
    public void Evaluate_VerblessTableHeaderCell_NotFlagged()
    {
        // Arrange: "Function" as a bare table header label; a resolver that confidently reports a noun
        // verifies the checker rule (the real tagger is inconclusive on a single word)
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Function", 1, SegmentRole.TableRow)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Noun));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a verbless list-item noun-phrase fragment using a verb-only dictionary term
    ///     produces no diagnostic.
    /// </summary>
    [Fact]
    public void Evaluate_VerblessListItemNounPhrase_NotFlagged()
    {
        // Arrange: "Probe geometry and diameter." - no finite verb anywhere in the fragment; a resolver
        // that confidently reports a noun verifies the checker rule (the real tagger is inconclusive)
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Probe geometry and diameter.", 1, SegmentRole.ListItem)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Noun));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a verbless comma-separated list fragment using a verb-only dictionary term
    ///     produces no diagnostic.
    /// </summary>
    [Fact]
    public void Evaluate_VerblessCommaSeparatedListFragment_NotFlagged()
    {
        // Arrange: "Holds. Metering device, probe, coupling, fluid." - no finite verb anywhere
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Holds. Metering device, probe, coupling, fluid.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a verbless heading fragment using a verb-only dictionary term produces no
    ///     diagnostic.
    /// </summary>
    [Fact]
    public void Evaluate_VerblessHeadingFragment_NotFlagged()
    {
        // Arrange: "Wash Tower" - a heading fragment with no finite verb anywhere; a resolver that
        // confidently reports a noun verifies the checker rule (the real tagger is inconclusive)
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Wash Tower", 1, SegmentRole.Heading)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Noun));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a genuine noun-sense finding ("arrangement") is still flagged even inside a
    ///     verbless table cell that also contains verb-only terms ("wash", "pump") that must be
    ///     suppressed - the discriminator is the individual term's sense set, not the segment kind.
    /// </summary>
    [Fact]
    public void Evaluate_VerblessCellWithNounSenseTerm_StillFlagsNounSenseTerm()
    {
        // Arrange: "Drive arrangement for the wash pump" - "arrangement" has a noun sense and
        // must still be reported, while "wash" and "pump" (verb-only) must not be
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Drive arrangement for the wash pump", 1, SegmentRole.TableRow)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: only "arrangement" is reported
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("configuration", diagnostic.Suggestion);
    }

    /// <summary>
    ///     Test that a genuine noun-sense finding ("state") is still flagged in a verbless
    ///     multi-cell table row fragment.
    /// </summary>
    [Fact]
    public void Evaluate_VerblessCellWithStateNounSense_StillFlagsFinding()
    {
        // Arrange: "Bears on | State" - "state" has a noun sense and must still be reported
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("State", 1, SegmentRole.TableRow)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("condition", diagnostic.Suggestion);
    }

    /// <summary>
    ///     Test that an imperative instruction using a verb-only dictionary term in Procedure mode
    ///     is still flagged as a verb usage, even though the sentence otherwise contains no other
    ///     finite verb - the imperative signal must not be silently overridden by the
    ///     verbless-segment noun signal.
    /// </summary>
    [Fact]
    public void Evaluate_ImperativeVerblessSentenceInProcedureMode_StillFlagsVerbUsage()
    {
        // Arrange: "Wash the probe before each run." - imperative instruction, Procedure mode
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Wash the probe before each run.", 1, SegmentRole.ListItem)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: "wash" (imperative verb usage) is flagged
        Assert.Contains(diagnostics, d => d.Suggestion == "clean");
    }

    /// <summary>
    ///     Test that a determiner/finite-verb-follows sentence with a verb-only dictionary term
    ///     used as the subject remains a non-finding regression guard: "pump" is preceded by "The"
    ///     (article) and followed by "moves" (finite verb), both confident noun signals, so it is
    ///     correctly suppressed regardless of the new verbless-segment signal.
    /// </summary>
    [Fact]
    public void Evaluate_SubjectNounWithDeterminerAndFollowingVerb_NotFlagged()
    {
        // Arrange: "The pump moves fluid to the tower." - "pump" is the subject, not a verb usage
        var dictionary = VerblessSegmentFixtureDictionary();
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("The pump moves fluid to the tower.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a disallowed single-word term is suppressed only when the match falls
    ///     entirely inside a configured <c>allow-in-phrase</c> phrase, without suppressing the
    ///     same term elsewhere in the segment.
    /// </summary>
    [Fact]
    public void Evaluate_TermInsideAllowedPhrase_NotFlaggedButSameTermElsewhereStillFlagged()
    {
        // Arrange: "mix" is disallowed; "trail mix" is an approved phrase (the name of a thing),
        // while a bare "mix" elsewhere in the same segment must still be reported
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["mix"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["combination"] }]
                },
                AllowInPhrase = ["trail mix"]
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Fill the trail mix tank, then check the fuel mix.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["trail mix"]));

        // Assert: only the "fuel mix" occurrence is reported, not the "trail mix" occurrence
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("combination", diagnostic.Suggestion);
    }

    /// <summary>
    ///     Test that a single-word <c>allow-in-phrase</c> entry suppresses that exact word.
    /// </summary>
    [Fact]
    public void Evaluate_SingleWordAllowedPhrase_SuppressesDiagnostic()
    {
        // Arrange
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["mix"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["combination"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Fill the tank with the mix.", 1, SegmentRole.Paragraph)];

        // Act
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["mix"]));

        // Assert
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a disallowed punctuation term inside an approved phrase is suppressed.
    /// </summary>
    [Fact]
    public void Evaluate_PunctuationTermInsideAllowedPhrase_SuppressesOnlyThere()
    {
        // Arrange: "&" is disallowed, but "R & D" is an approved name
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["&"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["and"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("The R & D team and Acme & Zorbix agree.", 1, SegmentRole.Paragraph)];

        // Act
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["R & D"]));

        // Assert: only the "Acme & Zorbix" occurrence is reported
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that <c>allow-in-phrase</c> matching is case-insensitive, consistent with every
    ///     other dictionary term comparison in this checker.
    /// </summary>
    [Fact]
    public void Evaluate_TermInsideAllowedPhraseDifferentCasing_StillSuppressesDiagnostic()
    {
        // Arrange: the configured phrase is lower-case, but the prose capitalizes it
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["mix"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["combination"] }]
                },
                AllowInPhrase = ["trail mix"]
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Fill the Trail Mix tank.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["trail mix"]));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that an <c>allow-in-phrase</c> entry matches across normal whitespace variation,
    ///     consistent with multi-word <see cref="DictionaryConfig.Disallow"/> term matching.
    /// </summary>
    [Fact]
    public void Evaluate_AllowedPhraseMatchesAcrossWhitespace_SuppressesDiagnostic()
    {
        // Arrange: extra whitespace between the phrase's words
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["mix"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["combination"] }]
                },
                AllowInPhrase = ["trail mix"]
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Fill the trail  mix tank.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["trail mix"]));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     End-to-end regression test: an allowed phrase split across a Markdown list item's wrapped
    ///     continuation line is suppressed, using real <see cref="MarkdownProseExtractor.Extract"/>
    ///     output rather than a hand-built segment. Regression test for a reported bug where
    ///     <see cref="MarkdownProseExtractor"/> emitted the continuation line as a disconnected new
    ///     paragraph segment, so the two halves of the phrase never landed in the same segment and
    ///     the allow-in-phrase suppression could never match.
    /// </summary>
    [Fact]
    public void Evaluate_AllowedPhraseSplitAcrossListItemLineWrap_SuppressesDiagnostic()
    {
        // Arrange: a list item whose text wraps mid-phrase onto an indented continuation line.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["error"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["fault"] }]
                },
                AllowInPhrase = ["process error"]
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        var markdown = "- The following describes a process\n  error that can occur during setup.";
        var segments = MarkdownProseExtractor.Extract(markdown);

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["process error"]));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that supplying an unrelated <c>allowedPhrases</c> entry does not suppress a
    ///     disallowed term that does not occur within any configured phrase.
    /// </summary>
    [Fact]
    public void Evaluate_AllowedPhrasesUnrelatedPhrase_StillFlagsDisallowedTerm()
    {
        // Arrange: "trail mix" is an allowed phrase, but the prose never contains it
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["mix"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["combination"] }]
                },
                AllowInPhrase = ["trail mix"]
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Check the fuel mix.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["trail mix"]));

        // Assert: verify expected behavior
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that omitting <c>allowedPhrases</c> (the default) does not suppress any term, even
    ///     one that happens to appear inside what would otherwise be an allowed phrase - the
    ///     allowance only applies when explicitly resolved and passed in.
    /// </summary>
    [Fact]
    public void Evaluate_NoAllowedPhrasesSupplied_StillFlagsTermInsideWouldBePhrase()
    {
        // Arrange: no allowedPhrases argument supplied
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["mix"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["combination"] }]
                },
                AllowInPhrase = ["trail mix"]
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Fill the trail mix tank.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested (allowedPhrases omitted)
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that a self-referential entry (its alternatives list includes its own headword,
    ///     ASD-STE100's convention for "approved in the other part of speech") is not flagged when
    ///     the resolver cannot confidently resolve a role but the usage is a noun-noun compound the
    ///     dictionary term modifies.
    /// </summary>
    [Fact]
    public void Evaluate_SelfReferentialEntry_NounCompoundUsage_NotFlagged()
    {
        // Arrange: "check" is verb-only, but self-referential (alternatives include "CHECK" - the
        // noun form is approved). In this noun-noun compound the tagger gives no confident noun
        // or verb answer for "check", so the resolver is inconclusive (null) - this exercises the
        // `role is null && IsSelfReferential(entry)` suppression path directly, rather than the
        // "confident role matches no sense" rule.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["check"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["MAKE SURE", "CHECK"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
        [
            new ProseSegment(
                "The system operates continuously. Technical check status remains stable.",
                1,
                SegmentRole.Paragraph)
        ];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a self-referential entry still reports a diagnostic when the resolver
    ///     confidently resolves the disallowed grammatical role (an imperative verb usage).
    /// </summary>
    [Fact]
    public void Evaluate_SelfReferentialEntry_ConfidentDisallowedUsage_StillFlagged()
    {
        // Arrange: "check" is verb-only and self-referential; an imperative usage is confidently
        // the disallowed verb role, so it must still be reported.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["check"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["MAKE SURE", "CHECK"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Check the supply level.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that a purely self-referential entry (its only alternative is its own headword,
    ///     for example <c>test (v) -&gt; TEST</c>) is reported with role-restriction wording rather
    ///     than a nonsensical "avoid 'test'; use 'test' instead" word-swap message, when the
    ///     resolver confidently resolves the disallowed grammatical role.
    /// </summary>
    [Fact]
    public void Evaluate_PureSelfReferentialEntry_ConfidentDisallowedUsage_UsesRoleRestrictionMessage()
    {
        // Arrange: "test" is verb-only, with its only alternative being its own headword.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["test"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["TEST"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Test the pump before installation.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the message explains the role restriction instead of suggesting the same word
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("different grammatical role", diagnostic.Message);
        Assert.DoesNotContain("use 'TEST' instead", diagnostic.Message);
        Assert.Null(diagnostic.Citations);
    }

    /// <summary>
    ///     Test that a purely self-referential candidate within an ambiguous multi-sense result
    ///     is phrased as a role restriction, not a word-swap suggestion, while a genuinely
    ///     actionable candidate in the same message is unaffected.
    /// </summary>
    [Fact]
    public void Evaluate_PureSelfReferentialCandidate_WithinAmbiguousResult_UsesRoleRestrictionClause()
    {
        // Arrange: "test" has a purely self-referential verb sense and a genuinely actionable
        // noun sense; a mid-sentence usage with no local signal resolves as ambiguous.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["test"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["TEST"] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["TRIAL", "EXAMINATION"] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Reports test findings daily readers. The system operates continuously.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: Inconclusive);

        // Assert: the verb clause explains the role restriction; the noun clause still offers
        // its real alternatives.
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("only a different grammatical role is approved", diagnostic.Message);
        Assert.Contains("use 'TRIAL' or 'EXAMINATION'", diagnostic.Message);
        Assert.NotNull(diagnostic.Citations);
        Assert.Equal(2, diagnostic.Citations.Count);
        Assert.Contains(diagnostic.Citations, c => c is { Term: "TRIAL", Pos: "noun" });
        Assert.Contains(diagnostic.Citations, c => c is { Term: "EXAMINATION", Pos: "noun" });
    }

    /// <summary>
    ///     Test that a match immediately followed by a number is treated as a confident verb usage
    ///     and, against a noun-only self-referential entry (disallowing the noun sense only), is
    ///     not flagged - the verb role is the approved grammatical role for this word.
    /// </summary>
    [Fact]
    public void Evaluate_TermFollowedByNumber_ConfidentVerbUsage_NotFlagged()
    {
        // Arrange: "use" is noun-only, self-referential (alternatives include "USE"); followed by
        // a number, it is confidently a verb, which this entry does not disallow.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["use"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["OPERATION", "USE"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Blocks 1 to 5 use 0.12 ohms of resistance.", 1, SegmentRole.Paragraph)];

        // Act: the resolver is fixed to Verb (the role this scenario describes) so that this test
        // exercises the checker's sense selection independently of tagger accuracy; the real
        // tagger reads "use" here as a noun (see the design document's limitations).
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Verb));

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that an entry whose senses collectively cover more than one part of speech, and
    ///     every one of those senses lists only its own headword among its alternatives, is never
    ///     flagged - there is no part-of-speech switch that would resolve the finding, so it is
    ///     unactionable regardless of what the resolver returns. Regression test for a reported bug
    ///     where an entry like "support (n) -&gt; SUPPORT, HOLD" and "support (v) -&gt; HOLD, SUPPORT"
    ///     was still being flagged even though ASD-STE100 approves the word in every role it can
    ///     grammatically take.
    /// </summary>
    [Fact]
    public void Evaluate_UnactionableMultiPosSelfReferentialEntry_NeverFlagged()
    {
        // Arrange: "support" is approved as both a noun and a verb (each sense's alternatives list
        // its own headword), so no correction exists in either role. The fixture deliberately
        // includes confident noun and verb occurrences as well as an inconclusive occurrence, so
        // this test cannot pass merely because IsUnactionable happens to only be reached via a
        // null role; it proves the suppression is independent of whatever the resolver returns.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["support"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["SUPPORT", "HOLD"] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["HOLD", "SUPPORT"] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
        [
            new ProseSegment(
                "Software support is a must. Acme supports the switch to support gigabit.",
                1,
                SegmentRole.Paragraph)
        ];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior - none of the three occurrences (confident noun,
        // confident verb, and inconclusive) are flagged.
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a noun-only entry is not flagged for an imperative verb usage that begins a
    ///     Markdown table cell in Procedure mode.
    /// </summary>
    [Fact]
    public void Evaluate_ImperativeAtStartOfTableCell_NounOnlyEntry_NotFlagged()
    {
        // Arrange: "hold" is noun-only; "Hold at the end..." begins its own table-cell segment in
        // Procedure mode.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["hold"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["HOLD"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        var markdown = "| 8 | Metering pump | Hold at the end of the stroke while the column settles |";
        var segments = MarkdownProseExtractor.Extract(markdown);

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that the same noun-only entry still reports a genuine noun usage elsewhere in a
    ///     normal sentence, confirming the table-cell imperative fix does not suppress the entry
    ///     outright.
    /// </summary>
    [Fact]
    public void Evaluate_GenuineNounUsageOfSameNounOnlyEntry_StillFlagged()
    {
        // Arrange: "hold" is noun-only; "a hold at the end of a stroke" is a confident noun usage,
        // which this entry disallows.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["hold"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["HOLD"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Neither figure gives a hold at the end of a stroke.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that a suggestion never includes the exact flagged word itself (case-insensitive)
    ///     as one of its own alternatives, even when a sense's alternatives list includes the
    ///     entry's own headword alongside genuine other alternatives. Category F regression test.
    /// </summary>
    [Fact]
    public void Evaluate_SuggestionNeverIncludesFlaggedWordItself()
    {
        // Arrange: "check" (verb) lists its own headword "CHECK" alongside genuine alternatives
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["check"] =
                        [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["MAKE SURE", "EXAMINE", "CHECK"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("You must check the gauge reading.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: "CHECK" is filtered out of the suggestion/citations, leaving the genuine alternatives
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("MAKE SURE, EXAMINE", diagnostic.Suggestion);
        Assert.DoesNotContain("'CHECK'", diagnostic.Message);
        Assert.NotNull(diagnostic.Citations);
        Assert.DoesNotContain(diagnostic.Citations, c => string.Equals(c.Term, "CHECK", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Test that an ambiguous multi-sense term's self-filtered suggestion also excludes the
    ///     exact flagged word from every candidate sense, not only the confident-sense path.
    ///     Category F regression test.
    /// </summary>
    [Fact]
    public void Evaluate_AmbiguousSuggestionNeverIncludesFlaggedWordItself()
    {
        // Arrange: the noun sense of "mix" lists the headword "MIX" alongside a genuine
        // alternative, while the verb sense has an unrelated alternative only (so the entry is
        // not uniformly self-referential across every part of speech, and remains actionable),
        // with no confidently-resolving context signal around the match
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["mix"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Noun, Alternatives = ["BLEND", "MIX"] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["COMBINE"] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("They discuss Mix sometimes. The team operates daily.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, resolver: Inconclusive);

        // Assert: "MIX" never appears as a suggested alternative for itself
        var diagnostic = Assert.Single(diagnostics);
        Assert.NotNull(diagnostic.Suggestion);
        Assert.DoesNotContain("MIX", diagnostic.Suggestion, StringComparison.Ordinal);
        Assert.Contains("BLEND", diagnostic.Suggestion, StringComparison.Ordinal);
        Assert.Contains("COMBINE", diagnostic.Suggestion, StringComparison.Ordinal);
        Assert.NotNull(diagnostic.Citations);
        Assert.DoesNotContain(diagnostic.Citations, c => string.Equals(c.Term, "MIX", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Test that a disallowed word that is part of a known multi-word compound/technical term
    ///     (approved via the project's allow-in-phrase mechanism) is not flagged within that
    ///     phrase, while the same bare word elsewhere in the segment is still flagged. Category C
    ///     regression test, using an original compound term distinct from the existing "trail mix"
    ///     fixtures elsewhere in this file.
    /// </summary>
    [Fact]
    public void Evaluate_WordInsideApprovedCompoundPhrase_NotFlaggedButAloneElsewhereStillFlagged()
    {
        // Arrange: "power" is disallowed on its own, but approved within the compound "power supply"
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["power"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["ELECTRICITY"] }]
                },
                AllowInPhrase = ["power supply"]
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Connect the power supply, then check the power level separately.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, allowedPhrases: new PhraseIndex(["power supply"]));

        // Assert: only the standalone "power" (not inside "power supply") is flagged
        Assert.Single(diagnostics);
    }

    /// <summary>
    ///     Test that a disallowed word appearing only as a quoted mention (for example citing the
    ///     exact word of a style guideline) rather than a genuine use in the document's own prose
    ///     is not flagged. Category C regression test.
    /// </summary>
    [Fact]
    public void Evaluate_DisallowedTermInsideQuotedMention_NotFlagged()
    {
        // Arrange: "utilize" (embedded dictionary entry) appears only as a quoted mention
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("The old manual used the word \"utilize\" throughout its text.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a disallowed word appearing in a bold admonition label at the start of a block
    ///     (for example <c>**Caution.**</c>) is recognized as a label, not prose, and is not run
    ///     through the dictionary check. Category B regression test.
    /// </summary>
    [Fact]
    public void Evaluate_DisallowedTermInsideAdmonitionLabel_NotFlagged()
    {
        // Arrange: "caution" is disallowed, and appears only as the bold admonition label itself
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["caution"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["WARNING"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("**Caution.** Keep hands clear of the panel.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: verify expected behavior
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a table column header cell (for example "Use") is recognized as a label, not
    ///     prose, and is not run through the dictionary check, while the same disallowed word in an
    ///     ordinary table data cell is still flagged. Category B regression test.
    /// </summary>
    [Fact]
    public void Evaluate_DisallowedTermInTableHeaderCell_NotFlaggedButSameTermInDataCellStillFlagged()
    {
        // Arrange: "use" is disallowed entirely
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["use"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["OPERATION"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> headerSegments = [new ProseSegment("Use", 1, SegmentRole.TableHeader)];
        IReadOnlyList<ProseSegment> rowSegments = [new ProseSegment("Use", 2, SegmentRole.TableRow)];

        // Act: execute the operation being tested
        var headerDiagnostics = DictionaryChecker.Evaluate("file.md", headerSegments, dictionary);
        var rowDiagnostics = DictionaryChecker.Evaluate("file.md", rowSegments, dictionary);

        // Assert: the header cell is skipped, but the same word in a data cell is still flagged
        Assert.Empty(headerDiagnostics);
        Assert.Single(rowDiagnostics);
    }

    /// <summary>
    ///     Test that a resolver that reports a confident role matching one sense of a multi-sense
    ///     term yields only that sense's confident diagnostic.
    /// </summary>
    [Fact]
    public void Evaluate_InjectedResolverConfidentVerb_ReportsOnlyVerbSense()
    {
        // Arrange: a two-sense entry and a resolver fixed to Verb
        var dictionary = LintDictionary.Load(new LintConfig(), Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("They discuss Impact sometimes.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, resolver: new FixedPartOfSpeechResolver(PartOfSpeech.Verb));

        // Assert: only the verb sense is reported, labeled as a verb
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("affect", diagnostic.Suggestion);
        Assert.Contains("used as a verb", diagnostic.Message);
    }

    /// <summary>
    ///     Test that the default resolver is used when none is injected, and a noun role from the
    ///     real tagger suppresses a verb-only dictionary entry.
    /// </summary>
    [Fact]
    public void Evaluate_DefaultResolver_NounUsageOfVerbOnlyEntry_NotFlagged()
    {
        // Arrange: "test" disallowed as a verb only; used as a noun with an article
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["test"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["TEST"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("The test passed.", 1, SegmentRole.Paragraph)];

        // Act: execute the operation being tested
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: no finding
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a confident determiner tag does not report a role-specific dictionary sense.
    /// </summary>
    [Fact]
    public void Evaluate_DefaultResolver_DeterminerUsageOfAdjectiveEntry_NotFlagged()
    {
        // Arrange: "any" is tagged as a determiner, not as the adjective sense in this entry.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["any"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Adjective, Alternatives = ["SOME"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Any other loss of link is a failure.", 1, SegmentRole.Paragraph)];

        // Act: evaluate through the production resolver and real tagger
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the confident determiner usage is outside the configured adjective sense
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that an adjective resolution selects the adjective replacement and never leaks a
    ///     verb suggestion from the same dictionary entry.
    /// </summary>
    [Fact]
    public void Evaluate_AdjectiveResolution_Last_ReportsAdjectiveReplacementOnly()
    {
        // Arrange: "last" has distinct adjective and verb senses.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["last"] =
                    [
                        new DictionarySenseYaml { Pos = PartOfSpeech.Adjective, Alternatives = ["PREVIOUS"] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = ["END"] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("The last device in the chain is the valve.", 1, SegmentRole.Paragraph)];

        // Act: use DictionaryChecker's production default, which delegates to Tagger.Default
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: only the adjective replacement is offered
        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("PREVIOUS", diagnostic.Message);
        Assert.DoesNotContain("END", diagnostic.Message);
        Assert.Contains("adjective", diagnostic.Message);
    }

    /// <summary>
    ///     Test that a confident adjective with only its own approved replacement is suppressed.
    /// </summary>
    [Fact]
    public void Evaluate_ApprovedAdjectiveNoReplacement_IsNotFlagged()
    {
        // Arrange: a self-referential adjective sense has no actionable replacement.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["open"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Adjective, Alternatives = ["OPEN"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("The valve is open.", 1, SegmentRole.Paragraph)];

        // Act: use DictionaryChecker's production default, which delegates to Tagger.Default
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: confidently tagged adjective with no replacement is suppressed
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a confident adverb with only its own approved replacement is suppressed.
    /// </summary>
    [Fact]
    public void Evaluate_ApprovedAdverbNoReplacement_IsNotFlagged()
    {
        // Arrange: a self-referential adverb sense has no actionable replacement.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["slowly"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Adverb, Alternatives = ["SLOWLY"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("The valve closes slowly.", 1, SegmentRole.Paragraph)];

        // Act: use DictionaryChecker's production default, which delegates to Tagger.Default
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: confidently tagged adverb with no replacement is suppressed
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that the production tagger selects each supported adjective or adverb sense and
    ///     does not leak an alternative from an unrelated sense.
    /// </summary>
    [Theory]
    [InlineData("intermediate", "The probe stays at the intermediate position.", "MIDDLE", "adjective", "USE")]
    [InlineData("complete", "Press the complete set of keys.", "FINISH", "adjective", "END")]
    [InlineData("next", "The next valve failed.", "FOLLOWING", "adjective", "PROCEED")]
    [InlineData("later", "The valve failed later.", "AFTERWARDS", "adverb", "DELAY")]
    public void Evaluate_DefaultResolver_UnapprovedAdjectiveOrAdverb_ReportsMatchingSense(
        string term,
        string sentence,
        string expectedSuggestion,
        string expectedRole,
        string excludedSuggestion)
    {
        // Arrange: the entry has distinct adjective/adverb and verb senses, so the real tagger's
        // role selection must determine which replacement is reported.
        var adjectiveOrAdverb = term == "later" ? PartOfSpeech.Adverb : PartOfSpeech.Adjective;
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    [term] =
                    [
                        new DictionarySenseYaml { Pos = adjectiveOrAdverb, Alternatives = [expectedSuggestion] },
                        new DictionarySenseYaml { Pos = PartOfSpeech.Verb, Alternatives = [excludedSuggestion] }
                    ]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment(sentence, 1, SegmentRole.Paragraph)];

        // Act: evaluate without injecting a resolver, exercising Tagger.Default through the shared resolver
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: exactly the matching role and replacement are reported
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("STE100-DICT", diagnostic.RuleCode);
        Assert.Equal(expectedSuggestion, diagnostic.Suggestion);
        Assert.Contains(expectedSuggestion, diagnostic.Message);
        Assert.Contains($"used as a {expectedRole}", diagnostic.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("used as a verb", diagnostic.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(excludedSuggestion, diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an unapproved role-independent occurrence is reported by the production
    ///     resolver without introducing a false role-specific alternative.
    /// </summary>
    [Fact]
    public void Evaluate_DefaultResolver_UnapprovedBoth_ReportsGeneralSuggestion()
    {
        // Arrange: "both" is used in its determiner context and the entry is role-independent.
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["both"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["EACH"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Both valves failed.", 1, SegmentRole.Paragraph)];

        // Act: evaluate without injecting a resolver, exercising Tagger.Default through the shared resolver
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: the role-independent correction is reported exactly once
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("STE100-DICT", diagnostic.RuleCode);
        Assert.Equal("EACH", diagnostic.Suggestion);
        Assert.Contains("EACH", diagnostic.Message);
        Assert.DoesNotContain("verb", diagnostic.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Test that the production checker applies the default resolver to every adjective and
    ///     adverb sentence in the evidence set, preserving approved suppressions and selecting
    ///     the matching role for actionable findings.
    /// </summary>
    [Theory]
    [InlineData("open", "The valve is open.", "adjective", "OPEN", false)]
    [InlineData("open", "Keep the access panel open.", "adjective", "OPEN", false)]
    [InlineData("open", "The protective cover is open.", "adjective", "OPEN", false)]
    [InlineData("open", "Leave the drain port open.", "adjective", "OPEN", false)]
    [InlineData("open", "Verify that the bypass is open.", "adjective", "OPEN", false)]
    [InlineData("open", "The inspection door stays open.", "adjective", "OPEN", false)]
    [InlineData("open", "Ensure the valve is open.", "adjective", "OPEN", false)]
    [InlineData("slowly", "The valve closes slowly.", "adverb", "SLOWLY", false)]
    [InlineData("carefully", "Adjust the valve carefully.", "adverb", "WITH CARE", true)]
    [InlineData("correctly", "Install the seal correctly.", "adverb", "RIGHT", true)]
    [InlineData("directly", "Connect the hose directly.", "adverb", "STRAIGHT", true)]
    [InlineData("clearly", "Mark the switch clearly.", "adverb", "PLAINLY", true)]
    public void Evaluate_DefaultResolver_AdjectiveAndAdverbEvidence_SelectsOrSuppresses(
        string term,
        string sentence,
        string expectedRole,
        string alternative,
        bool expectsFinding)
    {
        // Arrange: use one role-specific sense so the result depends on the default production
        // resolver rather than an injected test resolver.
        var role = expectedRole == "adjective" ? PartOfSpeech.Adjective : PartOfSpeech.Adverb;
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                UseEmbedded = false,
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    [term] = [new DictionarySenseYaml { Pos = role, Alternatives = [alternative] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment(sentence, 1, SegmentRole.Paragraph)];

        // Act: evaluate through DictionaryChecker without supplying a resolver.
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary);

        // Assert: approved alternatives suppress the finding; actionable alternatives retain the
        // role-specific production finding.
        if (expectsFinding)
        {
            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("STE100-DICT", diagnostic.RuleCode);
            Assert.Equal(alternative, diagnostic.Suggestion);
            Assert.Contains(alternative, diagnostic.Message, StringComparison.Ordinal);
        }
        else
        {
            Assert.Empty(diagnostics);
        }
    }

    /// <summary>
    ///     Test that overlapping allowed phrases (starting at different positions) are both honored
    ///     by the glossary phrase index.
    /// </summary>
    [Fact]
    public void Evaluate_GlossaryPhraseIndex_OverlappingPhrasesBothHonored()
    {
        // Arrange: "test" sits inside "Test Mode"; "controller" sits inside "Mode Controller"
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["test"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["check"] }],
                    ["controller"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["unit"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        IReadOnlyList<ProseSegment> segments = [new ProseSegment("Open the Test Mode Controller now.", 1, SegmentRole.Paragraph)];

        // Act
        var diagnostics = DictionaryChecker.Evaluate(
            "file.md", segments, dictionary, glossaryPhrases: new PhraseIndex(["Test Mode", "Mode Controller"]));

        // Assert
        Assert.Empty(diagnostics);
    }

    /// <summary>
    ///     Test that a large glossary phrase set suppresses only contained hits.
    /// </summary>
    [Fact]
    public void Evaluate_ManyGlossaryPhrases_SuppressesOnlyContainedHits()
    {
        // Arrange
        var config = new LintConfig
        {
            Dictionary = new DictionaryConfig
            {
                Disallow = new Dictionary<string, List<DictionarySenseYaml>>
                {
                    ["test"] = [new DictionarySenseYaml { Pos = PartOfSpeech.Any, Alternatives = ["check"] }]
                }
            }
        };
        var dictionary = LintDictionary.Load(config, Directory.GetCurrentDirectory());
        var phrases = Enumerable.Range(0, 1000).Select(i => $"Test Zorbix {i}").ToList();
        IReadOnlyList<ProseSegment> segments =
            [new ProseSegment("Open Test Zorbix 512 now and run a test on Acme.", 1, SegmentRole.Paragraph)];

        // Act
        var diagnostics = DictionaryChecker.Evaluate("file.md", segments, dictionary, glossaryPhrases: new PhraseIndex(phrases));

        // Assert: only the standalone "test" is reported
        Assert.Single(diagnostics);
    }
}
