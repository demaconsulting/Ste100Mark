## Linting

### Verification Approach

The `Linting` subsystem is verified by a combination of unit tests and system-level tests of the
library. The unit tests exercise `MarkdownProseExtractor`, `SentenceAnalyzer`, `StructuralRules`,
`LintConfig`, `LintDictionary`, `LintGlossary`, `YamlLoader`, `WordFormInflector`, `PartOfSpeechResolver`,
`PartOfSpeechGuesser`, `PhraseIndex`, `DictionaryChecker`, `DiagnosticReporter`, `LintResult`, and
`Linter` directly with controlled inputs. The engine units are `internal`, and the test assembly
reaches them through `InternalsVisibleTo`; the public classes are tested through their public members.

The tests of the public API call `Linter`, `LintConfig`, `LintResult`, and `DiagnosticReporter` the
way a host application does. `LinterLibraryTests.cs` covers the lint methods, `LintConfigApiTests.cs`
covers the configuration model and its loaders, `LintResultTests.cs` covers the counts and the outcome,
and `DiagnosticReporterTests.cs` formats synthetic results and compares the text and JSON reports.

The older tests of the file selection, the reporting, and the exit status run the whole lint pass
through `LintRunHost`, a test host in `LintRunHost.cs`. The library has no command line, so the host
emulates the command-line loop of the tool over the public API only: it reads the same options as the tool
(globs, `--config`, `--format`, `--context-lines`, `--strict`, and `--allow-empty`), creates a `Linter` with
`Linter.FromConfigFile` or `Linter.FromDirectory`, calls `LintFiles` or `LintConfiguredFiles`, writes
`DiagnosticReporter.Format` to the console, and records an exit code of 0, 1, or 2 from
`LintResult.Outcome`. The test class `LinterTests` reaches it through using aliases of `LintRunHost` and its
helper `LintRunner`, so its calls still read `Linter.Run(context)`; that name is test code and not a member
of the library. The file selection,
reporting, and exit-code behavior are verified without the command-line tool. The command-line behavior of
the tool, including the real `Context`, which uses the same public API, is verified in the Ste100Mark
system verification.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All unit tests pass with zero failures.
- Official lint rules emit error-severity diagnostics when enabled.
- Advisory heuristics emit the configured advisory severity and only fail the run under
  strict mode or explicit error configuration.
- Configuration and dictionary files are parsed correctly, and each problem in them raises
  `LintConfigurationException` with a clear message.
- A configuration built in code and the YAML text of the same settings give identical reports.
- A string and a file with the same text give the same findings, and the display path decides the profile.
- Text and JSON output formats remain stable and machine-consumable, and the library gives the report
  of the tool.
- The outcome of a result follows the documented precedence: no files matched, failed, success.
- One linter gives the same results to concurrent callers as to a sequential run, and does not change
  when the caller edits its configuration object.
- The rule catalog contains every emitted rule code with correct official/mechanical/advisory
  and suggestion-kind classification.

### Test Scenarios

**Ste100MarkCore-PartOfSpeechResolver-NounVerbResolution** and
**Ste100MarkCore-PartOfSpeechResolver-OtherPartOfSpeech**: Twelve real-tagger sentence scenarios verify
confident adjective and adverb resolution at the 0.90 boundary, while the observed determiner
tag for `Any` is preserved as the distinct `Determiner` resolver role.
`Resolve_AdjectiveOrAdverbUsage_ReturnsMatchingRole`,
`Tagger_Default_ConfidenceSeparatesResolvedFromInconclusiveScenarios`, and
`Resolve_DeterminerUsage_ReturnsDeterminerRole` provide the evidence.

**Ste100MarkCore-Linting-DictionaryPos** and **Ste100MarkCore-Linting-DictionaryPos-Suppression**: An adjective use of
`last` selects only the adjective replacement. The real tagger also suppresses the approved adjective `open` and adverb
`slowly` entries when their only alternatives are the approved spellings.
`Evaluate_AdjectiveResolution_Last_ReportsAdjectiveReplacementOnly` and
`Evaluate_ApprovedAdjectiveNoReplacement_IsNotFlagged` omit an injected resolver and therefore exercise `Tagger.Default`
through `DictionaryChecker`; the corresponding adverb suppression is covered by
`Evaluate_ApprovedAdverbNoReplacement_IsNotFlagged`. The complete twelve-sentence production before/after record is
preserved in the production adjective/adverb evidence report.

**Ste100MarkCore-Linting-DictionaryPos**: The real tagger produces one
`STE100-DICT` finding with only the matching role and replacement for unapproved adjective uses
of `intermediate`, `complete`, and `next`, an adverb use of `later`, and the role-independent
determiner use of `both`. `Evaluate_DefaultResolver_UnapprovedAdjectiveOrAdverb_ReportsMatchingSense`,
`Evaluate_DefaultResolver_AdjectiveAndAdverbEvidence_SelectsOrSuppresses`, and
`Evaluate_DefaultResolver_UnapprovedBoth_ReportsGeneralSuggestion` provide the evidence and assert
that unrelated suggestions are absent.

**Ste100MarkCore-Linting-WordLimits**: Sentence splitting and Rule 4.1 counting are verified for
normal punctuation, colon termination, parentheticals, hyphenated words, number-plus-unit
spans, quoted text, title-style sequences, and procedure-versus-descriptive limits. This
scenario is tested by `Split_SingleSimpleSentence_ReturnsOneSentenceWithWordCount`,
`Split_MultipleSentences_ReturnsEachSentenceSeparately`,
`Split_ColonFollowedByCapital_TreatedAsSentenceTerminator`,
`CountWords_ParentheticalSpan_CountsAsOneWord`,
`Split_ParentheticalFormingCompleteSentence_ExtractedSeparately`,
`CountWords_HyphenatedWord_CountsAsOneWord`, `CountWords_NumberWithUnit_CountsAsOneWord`,
`CountWords_QuotedText_CountsAsOneWord`, `CountWords_TitleCaseSequence_CountsAsOneWord`,
`Evaluate_SentenceWithinDescriptiveLimit_NoWordLimitDiagnostic`,
`Evaluate_SentenceExceedingDescriptiveLimit_FlagsWordLimitDiagnostic`, and
`Evaluate_SentenceExceedingProcedureLimit_FlagsOnlyInProcedureMode`.

**Ste100MarkCore-Linting-Semicolons**: Rule 8.1 enforcement is verified in-process, including the
configuration path that disables the rule. This scenario is
tested by `Evaluate_Semicolon_FlagsSemicolonDiagnostic`,
`Evaluate_SemicolonWithAllowSemicolons_NoDiagnostic`, and
`Run_FileWithSemicolon_ProducesFailureExitCode`.

**Ste100MarkCore-Linting-Contractions**: Rule 4.2 contraction detection is verified with the rule
enabled and disabled. This scenario is tested by `Evaluate_Contraction_FlagsContractionDiagnostic`
and `Evaluate_ContractionWithAllowContractions_NoDiagnostic`.

**Ste100MarkCore-Linting-ParagraphAdvisory**: The advisory paragraph-length heuristic is verified for
warning output, disablement through `0`, and the exemption of heading segments. This scenario is
tested by `Evaluate_ParagraphExceedingSentenceCap_FlagsAdvisoryWarning`,
`Evaluate_ParagraphLengthDisabled_NoAdvisoryDiagnostic`, and
`Evaluate_HeadingSegment_ExemptFromParagraphLengthCheck`.

**Ste100MarkCore-Linting-PassiveVoiceAdvisory**: The passive-voice heuristic is verified for warning,
off, and error-severity configurations, plus a case proving a simple (non-perfect-tense)
passive construction is still flagged after the complex-verb precedence amendment. This
scenario is tested by `Evaluate_PassiveVoicePattern_FlagsAdvisoryAtConfiguredSeverity`,
`Evaluate_PassiveVoiceOff_NoDiagnostic`, `Evaluate_PassiveVoiceError_FlagsAtErrorSeverity`, and
`Evaluate_WasOpened_StillFlagsPassiveVoice`. The coordinated-subject/object disambiguation -
distinguishing a genuine declarative sentence with a coordinated bare-noun subject (for example
"systems and components") from a genuine imperative with a coordinated bare-noun object (for
example "gauges and valves"), including when a later coordinated verb or state-check word
follows, and a documented, intentionally-accepted false-negative limitation for the case where
both the lead word and the word after the conjunction are adjective-ambiguous (for example
"open") - is verified by `Evaluate_PassiveVoiceDeclarativeCoordinatedBareSubject_StillFlagged`,
`Evaluate_PassiveVoiceImperativeCoordinatedBareObject_NotFlagged`,
`Evaluate_PassiveVoiceImperativeCoordinatedObjectWithLaterStateCheck_NotFlagged`,
`Evaluate_PassiveVoiceImperativeSecondCoordinatedVerb_StillFlagged`,
`Evaluate_PassiveVoiceImperativeCoordinatedObjectWithAdjectiveAmbiguousVerb_NotFlagged`,
`Evaluate_PassiveVoiceImperativeCoordinatedObjectWithStopAsAdjective_NotFlagged`,
`Evaluate_PassiveVoiceImperativeAmbiguousLeadCoordinatedWithAmbiguousVerb_NotFlagged`, and
`Evaluate_PassiveVoiceDeclarativeCoordinatedAdjectivalSubject_KnownFalseNegative`. The
imperative-subordinate-clause refinement -
exempting an "is"/"are" + common stative/adjectival participle match from passive-voice
reporting when the participle is one of a curated closed-class set (for example "energized",
"closed", "seated", "unobstructed") or the sentence is led by a common imperative verb (for
example "Keep", "Confirm", "Stop"), unless an explicit "by \<agent\>" phrase immediately
follows the participle, which always restores the genuine-passive finding regardless of either
exemption - is verified by `Evaluate_PassiveVoiceStativeParticiple_NotFlagged`,
`Evaluate_PassiveVoiceImperativeMainClauseComplement_NotFlagged`,
`Evaluate_PassiveVoiceIsUnobstructed_NeverFlagged` (confirming a pure adjective with no
past-participle form is never matched at all),
`Evaluate_PassiveVoiceImperativeWithExplicitAgent_StillFlagged`, and
`Evaluate_PassiveVoiceDeclarativeSentence_StillFlagged` (a plain declarative "is/are +
participle" sentence with no imperative lead and no stative participle is still flagged, as a
recall-regression guard).

**Ste100MarkCore-Linting-ComplexVerbAdvisory**: The complex-verb (perfect/modal-perfect tense)
heuristic is verified for perfect-tense and modal-perfect-tense matches, off-configuration,
inline-code exclusion, and the precedence case proving "has been X" is reported only as a
complex-verb finding and not also as a passive-voice finding. This scenario is tested by
`Evaluate_PerfectTensePattern_FlagsComplexVerbAdvisory`,
`Evaluate_ModalPerfectTensePattern_FlagsComplexVerbAdvisory`,
`Evaluate_ComplexVerbOff_NoDiagnostic`, `Evaluate_ComplexVerbOnlyInsideInlineCode_NoDiagnostic`,
and `Evaluate_HasBeenOpened_FlagsComplexVerbOnlyNotPassiveVoice`.

**Ste100MarkCore-Linting-IngFormAdvisory**: The "-ing" form heuristic is verified for a mid-sentence
genuine verb match, off-configuration, and inline-code exclusion. This scenario is tested by
`Evaluate_IngWordMidSentence_FlagsIngFormAdvisory`, `Evaluate_IngFormOff_NoDiagnostic`, and
`Evaluate_IngWordOnlyInsideInlineCode_NoDiagnostic`. The heuristic's delegation to
`PartOfSpeechGuesser.GuessIngFormRole` - so a gerund/process noun (sentence-initial subject,
object of a preposition, a gerund complement directly after a catenative verb such as
"continue"), a material noun ending in "-ing", a participial adjective directly before a noun,
and an "-ing" word inside a `Heading`/`TableHeader` segment, an admonition label, or a
quoted/cited title are never flagged, while a genuine present-participle verb use remains
flagged - is verified by `Evaluate_IngWordFollowedByCatenativeVerb_NotFlagged` (gerund complement
after a catenative verb), `Evaluate_IngWordTouchingSentenceEndingPeriod_NotFlagged` (the last word
before a sentence-ending period, with no following word for the transitive-object/strong-noun
evidence to examine), `Evaluate_IngWordPrecededByPeriod_NotFlagged` (sentence-initial subject
gerund immediately after a preceding sentence's period),
`Evaluate_IngWordAsSentenceInitialSubject_NotFlagged`,
`Evaluate_IngWordAsObjectOfPreposition_NotFlagged`, `Evaluate_IngWordAsMaterialNoun_NotFlagged`,
`Evaluate_IngWordAsParticipialAdjectiveBeforeNoun_NotFlagged`,
`Evaluate_IngWordInHeading_NotFlagged`, `Evaluate_IngWordInTableHeader_NotFlagged`,
`Evaluate_IngWordInQuotedCitedTitle_NotFlagged`, and
`Evaluate_IngWordInsideAdmonitionLabel_NotFlagged`.

**Ste100MarkCore-Linting-Dictionary**: Dictionary merge and lookup behavior is verified for the
embedded baseline (including a multi-sense term), explicit project dictionaries, inline
overrides (including full sense-list replacement), allow/ignore removal, case-insensitive
lookup, whole-term matching, and suggestions. This scenario is tested by
`Load_DefaultConfig_IncludesEmbeddedEntries`, `Load_MultiSenseEmbeddedTerm_IncludesBothSenses`,
`Load_UseEmbeddedFalse_ExcludesEmbeddedEntries`,
`Load_InlineDisallowEntry_AddedToMergedDictionary`,
`Load_InlineDisallowOverridesEmbeddedTerm_ReplacesAllSenses`,
`Load_AllowListedTerm_RemovedFromMergedDictionary`,
`Load_IgnoreListedTerm_RemovedFromMergedDictionary`,
`Load_ProjectDictionaryFile_MergedOverEmbedded` (a relative file path resolves against the
configuration directory), `Load_AbsoluteDictionaryFilePath_UsedAsIs`,
`Load_MissingProjectDictionaryFile_ThrowsLintConfigurationException`,
`TryGetEntry_DifferentCasing_MatchesEntry`,
`Evaluate_DisallowedEmbeddedTerm_FlagsDiagnosticWithSuggestion`,
`Evaluate_MultiWordPhrase_FlagsDiagnostic`, `Evaluate_DifferentCasing_StillFlagsDiagnostic`,
`Evaluate_TermEmbeddedInLongerWord_NotFlagged`, `Evaluate_NoDisallowedTerms_ReturnsNoDiagnostics`,
`Evaluate_InlineOverriddenTerm_UsesOverriddenSuggestion`, and
`Evaluate_AllowListedTerm_NotFlagged`.

**Ste100MarkCore-Linting-DictionaryWordForms**: Inflection generation is verified directly by
`Generate_Verb_ProducesExpectedForms` (regular, doubling, y-to-ied, and irregular verbs),
`Generate_RegularVerbPastEqualsParticiple_MergesForms`, `Generate_Noun_ProducesPlural`,
`Generate_PhrasalVerb_InflectsHeadOnly`, `Generate_NotInflectedCases_ReturnEmpty`,
`Inflect_CasePattern_IsPreserved`, `Inflect_IrregularAndPhrasalAlternatives_Inflect`, and
`Inflect_UnsafeCases_ReturnNull`. Matching is verified with inline and embedded entries by
`Evaluate_VerbWordForm_FlaggedWithInflectedAlternative`, `Evaluate_EmbeddedProduceForms_Flagged`,
`Evaluate_EmbeddedPermitForms_FollowResolvedRole`,
`Evaluate_InflectedFormOfEmbeddedTerm_FlaggedWithProductionResolver`,
`Evaluate_NounPlural_GatedByResolvedRole`, `Evaluate_VerbForm_NotFlaggedWhenResolvedAsNoun`,
`Evaluate_PhrasalVerbForms_HeadVerbInflects`, `Evaluate_NonNounVerbSense_NotInflected`,
`Evaluate_InflectedFormBoundaries_RespectedAndCaseInsensitive`,
`Evaluate_LargeSegment_CompletesAndMatches`.

**Ste100MarkCore-Linting-DictionaryWordForms-ParticipleRole**: Participial gating is verified by
`Evaluate_ParticipleInNonVerbRole_NotFlagged` (a confident adjective, noun, or adverb is not
flagged), `Evaluate_ParticipleResolvedAsVerb_Flagged`, `Evaluate_IrregularParticiple_FlaggedOnlyAsVerb`,
`Evaluate_ParticipleWithInconclusiveRole_NotFlagged` (expected: no finding),
`Evaluate_ThirdPersonAndBaseWithInconclusiveRole_StillFlagged` (expected: unchanged finding),
`Evaluate_NounVerbEntryWithInconclusiveRole_ParticipialOriginDropped`,
`Evaluate_PhrasalParticiple_FlaggedOnlyForVerbHead` (head-word resolution),
`Evaluate_ParticipleWithProductionResolver_VerbFlaggedAdjectiveNot`, and
`IsParticipial_ClassifiesFlagCombinations`.

**Ste100MarkCore-Linting-DictionaryWordForms-Precedence**: Allow and explicit-key precedence is
verified by `Evaluate_AllowedInflectedSpelling_WinsOverGeneratedForm`,
`Evaluate_ExtraAllowedInflectedSpelling_WinsOverGeneratedForm`,
`Evaluate_AllowedBaseTerm_SuppressesAllForms`, `Evaluate_InflectedFormInsideAllowedPhrase_NotFlagged`,
`Evaluate_ExplicitInflectedKey_WinsOverGeneratedForm`, and
`Run_GlossaryVariantEqualsInflectedSpelling_NotFlagged`.

**Ste100MarkCore-Linting-DictionaryWordForms-Diagnostics**: Message wording is verified by
`Evaluate_BaseForm_MessageUnchanged`, `Evaluate_IrregularAlternative_InflectsForUnambiguousForm`,
and `Evaluate_IrregularAlternative_FallsBackToBaseAndSaysSo` (which also checks that citations
keep the base alternatives). The lexicon check on inflected alternatives is verified directly by
`Inflect_NounSenseWithPrepositionAlternative_ReturnsNull` ("durings"),
`Inflect_ParticipleAndAdjectiveAlternatives_ReturnNull` ("specifieds", "ables"),
`Inflect_RealNounAndVerbAlternatives_StillInflect` (ordinary alternatives still inflect), and
end to end by `Evaluate_NounPluralWithPrepositionAlternative_FallsBackToBase`.

**Ste100MarkCore-Linting-DictionaryWordForms-Switch**: The default and the `false` binding are
verified by `Load_MatchWordForms_DefaultsTrueAndBindsFalse` and
`Load_WordFormSettings_DefaultOnAndAllowedSpellingsRetained`; the effect is verified by
`Evaluate_MatchWordFormsOff_OnlyBaseTermMatches` and
`Run_MatchWordFormsSwitch_ControlsInflectedMatches`.

**Ste100MarkCore-Linting-DictionaryWordForms-FragmentGuard**: The guard is verified by
`Evaluate_ParticipleInHeadingWithoutAuxiliary_NotFlagged`,
`Evaluate_ParticipleInTableCellWithoutAuxiliary_NotFlagged`,
`Evaluate_ParticipleInHeadingWithAuxiliary_Flagged`,
`Evaluate_ParticipleInParagraphWithoutAuxiliary_StillFlagged`, and
`Evaluate_BaseAndThirdPersonInHeading_StillFlagged`.

**Ste100MarkCore-Linting-DictionaryWordForms-SplitPhrasal**: Split matching is verified by
`Evaluate_SplitPhrasalVerb_FlaggedWithFullSpan`,
`Evaluate_SplitPhrasalVerbWithPhrasalAlternative_ShownInBaseForm`,
`Evaluate_SplitPhrasalGapLimits_FourWordsNotFlagged`,
`Evaluate_SplitPhrasalGapOfThreeWords_Flagged`,
`Evaluate_SplitPhrasalWithSentencePunctuationInGap_NotFlagged`,
`Evaluate_MultiWordNonPhrasalTerm_NotSplit`, `Evaluate_SplitPhrasalOverlap_ReportsHeadWordOnce`,
and `IsPhrasalVerb_RequiresVerbTwoWordParticle`.

**Ste100MarkCore-Linting-DictionaryWordForms-HyphenatedPrefix**: Prefix matching is verified by
`Evaluate_HyphenatedPrefixForms_Flagged`, `Evaluate_HyphenatedPrefix_ResolvesOnStem`,
`Evaluate_HyphenatedParticipleWithInconclusiveRole_OnlyBaseFlagged`,
`Evaluate_HyphenatedUnlistedPrefix_NotFlagged`, `Evaluate_HyphenatedAllowedSpelling_NotFlagged`,
`Evaluate_HyphenatedPrefixOnNounEntryOrWithFormsOff_NotFlagged`, and the table-driven
`Evaluate_GenericCorpus_MeetsPerFormExpectations`.

**Ste100MarkCore-Linting-DictionaryWordForms-CompoundIrregular**: Compound forms are verified by
`Generate_CompoundIrregularVerb_UsesStemForms`, `Generate_CompoundIrregularExceptions_UseRegularRules`,
`Inflect_CompoundIrregular_Inflects`, and `Evaluate_CompoundIrregularParticiple_FlaggedAsWithstood`.

**Ste100MarkCore-Linting-DictionaryDisable**: The `dictionary.enabled: false` switch is verified
end-to-end to suppress every `STE100-DICT` finding while leaving structural/mechanical checks
(the semicolon rule) unaffected, and the default (`enabled` omitted) is verified to still run
the dictionary check. This scenario is tested by
`Run_DictionaryDisabled_SuppressesDictionaryFindingsButKeepsStructuralChecks` and
`Run_NoDictionaryConfigSection_DictionaryCheckRunsByDefault`.

**Ste100MarkCore-Linting-InlineCodeSpans**: Inline code span handling is verified for verbatim
retention in extracted prose, continued full exclusion of fenced code blocks, one-word
counting toward Rule 4.1/8.4-8.7 limits, verbatim display in a word-limit diagnostic message,
and exclusion of inline-code-span content from the semicolon (Rule 8.1), contraction
(Rule 4.2), passive-voice, complex-verb, -ing form, and dictionary checks, including a case
where the same disallowed term appears both inside a code span and in surrounding prose in the
same segment. This scenario is tested by `Extract_InlineCodeSpan_KeptVerbatimInProse`,
`Extract_FencedCodeBlock_ExcludedFromProse`, `CountWords_InlineCodeSpan_CountsAsOneWord`,
`Split_SentenceWithInlineCodeSpan_KeepsVerbatimText`,
`Evaluate_SemicolonOnlyInsideInlineCode_NoDiagnostic`,
`Evaluate_ContractionOnlyInsideInlineCode_NoDiagnostic`,
`Evaluate_PassiveVoiceOnlyInsideInlineCode_NoDiagnostic`,
`Evaluate_ComplexVerbOnlyInsideInlineCode_NoDiagnostic`,
`Evaluate_IngWordOnlyInsideInlineCode_NoDiagnostic`,
`Evaluate_WordLimitDiagnosticMessage_ShowsInlineCodeVerbatim`,
`Evaluate_DisallowedTermOnlyInsideInlineCode_NotFlagged`, and
`Evaluate_DisallowedTermInsideAndOutsideInlineCode_FlagsOnlyProseOccurrence`.

**Ste100MarkCore-Linting-FrontMatter**: A leading YAML front matter block, delimited by `---` as
the document's literal first line and closed by a later `---` or `...`, is verified to be
excluded entirely from prose extraction (so metadata such as names, titles, and keywords is
never checked as prose), while a document line after the front matter reports its true source
line number. A `---` first line with no closing delimiter, and a `---` line appearing anywhere
other than the document's first line, are both verified to fall back to ordinary paragraph
content rather than being misidentified as front matter or silently discarded. This scenario
is tested by `Extract_LeadingFrontMatter_ExcludedFromProse`,
`Extract_LeadingFrontMatterClosedWithEllipsis_ExcludedFromProse`,
`Extract_LeadingFrontMatter_SubsequentSegmentReportsTrueLineNumber`,
`Extract_LeadingHyphenLineWithoutClosingDelimiter_NotTreatedAsFrontMatter`,
`Extract_HyphenLineNotOnFirstLine_NotTreatedAsFrontMatterStart`, and
`Run_FrontMatter_ExcludedFromDictionaryCheck`.

**Ste100MarkCore-Linting-DictionaryPos**: Selection of the sense that matches a confidently resolved
role is verified through `DictionaryChecker` with an injected resolver and with the default
resolver: a confident verb in a multi-sense entry reports only the verb sense, a confident noun
reports only the noun sense, and a single-sense `pos: any` connector phrase is always reported.
The resolver itself is verified by the unit scenarios below
(`Ste100MarkCore-PartOfSpeechResolver-*`). This scenario is tested by
`Evaluate_InjectedResolverConfidentVerb_ReportsOnlyVerbSense`,
`Evaluate_MultiSenseTerm_NounContext_ReportsNounSense`,
`Evaluate_MultiSenseTerm_VerbContext_ReportsVerbSense`, and
`Evaluate_AnyPosSingleSenseTerm_AlwaysReported`. Natural "or"/Oxford-comma phrasing of a
sense's alternatives within the diagnostic message, for both the confident and ambiguous
paths, is additionally verified by `Evaluate_ConfidentSenseSingleAlternative_NoOrInMessage`,
`Evaluate_ConfidentSenseTwoAlternatives_JoinsWithOrNoOxfordComma`,
`Evaluate_ConfidentSenseThreeOrMoreAlternatives_JoinsWithOxfordCommaBeforeOr`, and
`Evaluate_AmbiguousMultiSenseTerm_GroupsAlternativesPerSenseWithNaturalJoin`. An ambiguous
candidate sense with no alternatives at all (a pure role restriction, disallowed with no
suggested replacement word) is excluded from the combined suggestion string rather than
contributing a stray leading-space/bare-part-of-speech fragment (for example " (adjective)"),
verified by `Evaluate_AmbiguousTerm_CandidateWithNoAlternatives_SuggestionHasNoEmptyFragment`.
Structured `Citations` - one `(Term, Pos)` entry per real alternative, additive alongside
`Suggestion` - are verified for the single-sense, confident multi-sense, and ambiguous
multi-sense paths, confirmed absent (`null`) when a purely self-referential sense is the sole
candidate or when a confidently-resolved sense has no alternatives at all, and confirmed to
contain only the surviving candidates' entries (omitting an alternatives-less candidate rather
than a stray/empty entry) when a diagnostic has a mix of citable and non-citable candidates, by
the `Citations` assertions within
`Evaluate_SingleSenseTerm_InconclusiveContext_ReportedWithoutPosLabel`,
`Evaluate_MultiSenseTerm_NounContext_ReportsNounSense`,
`Evaluate_MultiSenseTerm_VerbContext_ReportsVerbSense`,
`Evaluate_MultiSenseTerm_AmbiguousContext_ReportsAllSensesAmbiguous`,
`Evaluate_PureSelfReferentialEntry_ConfidentDisallowedUsage_UsesRoleRestrictionMessage` (`null`,
sole candidate is self-referential),
`Evaluate_ConfidentSingleSenseTermWithNoAlternatives_SuggestionAndCitationsAreNull` (`null`, sole
candidate is confidently resolved but has no alternatives to cite),
`Evaluate_PureSelfReferentialCandidate_WithinAmbiguousResult_UsesRoleRestrictionClause`
(non-`null`, containing only the genuinely actionable candidate's entries, omitting the
self-referential candidate), and
`Evaluate_AmbiguousTerm_CandidateWithNoAlternatives_SuggestionHasNoEmptyFragment` (non-`null`,
containing only the candidate with real alternatives, omitting the alternatives-less candidate).
Per-file dictionary allowances supplied via a matching `Profile`'s `dictionary.allow`/
`dictionary.ignore` are verified by `Evaluate_TermInExtraAllowedTerms_NotFlagged`,
`Evaluate_ExtraAllowedTermsDifferentCasing_StillSuppressesDiagnostic`, and
`Evaluate_ExtraAllowedTermsUnrelatedTerm_StillFlagsOtherDisallowedTerm`.

**Ste100MarkCore-Linting-DictionaryPos-Suppression**: A match is not reported when a confident
resolution does not fit any sense. The 100-sentence false-positive corpus (run with the real
tagger) confirms that legal noun usages of verb-only entries and legal verb usages of noun-only
entries are not flagged; a single-sense verb-only entry in a confident noun context (fixed
resolver) and a multi-sense entry with no noun sense in a confident noun context are likewise
not flagged. Confident adjective and adverb suppression is verified through the real production
tagger with `open` in `The valve is open.` and `slowly` in `The valve closes slowly.`, each with
only its own approved replacement and therefore no actionable replacement. The separate `any`
scenario remains determiner evidence: the real tagger reports `DET`, so the resolver preserves
the distinct determiner role and suppresses the adjective-only sense. This scenario is tested by
`Evaluate_LegalNounUsage_VerbOnlyDisallowedEntry_NotFlagged`,
`Evaluate_LegalVerbUsage_NounOnlyDisallowedEntry_NotFlagged`,
`Evaluate_DefaultResolver_NounUsageOfVerbOnlyEntry_NotFlagged`,
`Evaluate_SingleSenseVerbOnlyTerm_ConfidentNounContext_NotFlagged`,
`Evaluate_MultiSenseTerm_ConfidentRoleMatchesNoSense_NotFlagged`,
`Evaluate_ApprovedAdjectiveNoReplacement_IsNotFlagged`,
`Evaluate_ApprovedAdverbNoReplacement_IsNotFlagged`, and
`Evaluate_DefaultResolver_DeterminerUsageOfAdjectiveEntry_NotFlagged`.

**Ste100MarkCore-Linting-DictionaryPos-Ambiguous**: When the resolver is inconclusive, every
remaining sense is reported. A single-sense term is reported with its one sense and no
part-of-speech label, and a multi-sense term is reported once, labeled ambiguous, with every
sense's alternatives grouped per sense. This scenario is tested by
`Evaluate_SingleSenseTerm_InconclusiveContext_ReportedWithoutPosLabel`,
`Evaluate_MultiSenseTerm_AmbiguousContext_ReportsAllSensesAmbiguous`,
`Evaluate_AmbiguousMultiSenseTerm_GroupsAlternativesPerSenseWithNaturalJoin`,
`Evaluate_AmbiguousTerm_CandidateWithNoAlternatives_SuggestionHasNoEmptyFragment`, and
`Evaluate_PureSelfReferentialCandidate_WithinAmbiguousResult_UsesRoleRestrictionClause`.

**Ste100MarkCore-PartOfSpeechResolver-\* (unit requirements)**: `PartOfSpeechResolver` is verified in
two layers. Scenarios that depend on the tagger's real answers use the real
`DemaConsulting.PartOfSpeech` tagger (`Tagger.Default`): noun, verb, adjective, and adverb usage (articles,
possessives, quantifiers, prepositions, modals, the infinitive marker, progressive auxiliaries,
plural nouns, noun-phrase modifiers, and a finite verb following the match), the 26 hard cases
(imperatives, noun-noun compounds, and modals; all 26 resolve to their expected role at the
0.90 threshold), a confident noun on a word that the lexicon does not know ("turbopump", which is
inconclusive) beside a known noun that still resolves, the requested sentence of a multi-sentence
segment, and contractions and
hyphenated words. Scenarios that verify the resolver's own mapping logic use a scripted tagging
function so the tagger's answer is controlled: the requested occurrence of a repeated word, the
inclusive confidence boundary at 0.90, the rejection of parts of speech other than noun and
verb and of low-confidence answers, the rejection of confident noun and verb answers on words
that the lexicon does not know (while a confident adjective on such a word is kept), a match that
no token covers, multi-word matches,
consistent answers for repeated and concurrent queries, and argument validation. These scenarios are tested
by `Resolve_NounUsage_ReturnsNoun`, `Resolve_VerbUsage_ReturnsVerb`,
`Resolve_HardCase_ReturnsExpectedRole`, `HardCases_ContainsTwentySixCases`,
`Resolve_MatchInSecondSentence_UsesThatSentenceOnly`,
`Resolve_LowercaseContinuationAfterPeriod_StaysInSameSentence`,
`Resolve_ContractionAndHyphenWithRealTagger_ResolvesMatch`,
`Resolve_UnknownWordWithRealTagger_ReturnsNullAndKnownWordResolves` (real tagger), and, with a scripted
tagger, `Resolve_ContractionAndHyphen_TokenOffsetsMapToMatch`,
`Resolve_RepeatedWord_ResolvesRequestedOccurrence`,
`Resolve_ConfidenceThreshold_BoundaryIsInclusive`,
`MinimumConfidence_IsPackageStrictThreshold`,
`Resolve_BelowThresholdOrOtherTag_ReturnsNull`,
`Resolve_DeterminerUsage_ReturnsDeterminerRole`, `Resolve_UnsupportedPartOfSpeech_ReturnsNull`,
`Resolve_UnknownWordNounVerbOrPropnTag_ReturnsNull`, `Resolve_UnknownWordAdjectiveTag_ReturnsAdjective`,
`Resolve_NoTokensCoverMatch_ReturnsNull`,
`Resolve_MultiWordMatch_ReturnsNull`,
`Resolve_RepeatedAndConcurrentQueries_ReturnSameResult` (real tagger),
`Resolve_ConcurrentSameSentence_ClassifiesOnce`,
`Resolve_NullSegmentText_ThrowsArgumentNullException`,
`Resolve_MatchOutsideText_ThrowsArgumentOutOfRangeException`, and
`Resolve_MatchLengthIntMaxValue_ThrowsArgumentOutOfRangeException`. The unit tests of the
resolver's internal mechanisms (the sentence cache and its eviction, the shared instance, and the
constructor's null check) are not linked to a requirement.

**System-level PartOfSpeech resolution**: The system-level test of the published tool
assembly for the part-of-speech resolution of dictionary terms is part of the Ste100Mark system
verification.

**Ste100MarkCore-Linting-DictionaryPos-Suppression**: End-to-end behavior through
`DictionaryChecker`, using a fixture dictionary matching the reported ASD-STE100 corpus shape
(verb-only entries for "wash"/"pump"/"probe"/"function", and noun-sense entries for
"arrangement"/"state"), is verified for verbless table cells, table header cells, list items,
comma-separated list fragments, and heading fragments, where a verb-only term used as a noun
is not flagged. This scenario is tested by `Evaluate_VerblessTableCellNounPhrase_NotFlagged`,
`Evaluate_VerblessTableHeaderCell_NotFlagged`, `Evaluate_VerblessListItemNounPhrase_NotFlagged`,
`Evaluate_VerblessCommaSeparatedListFragment_NotFlagged`,
`Evaluate_VerblessHeadingFragment_NotFlagged`,
`Evaluate_VerblessCellWithNounSenseTerm_StillFlagsNounSenseTerm` and
`Evaluate_VerblessCellWithStateNounSense_StillFlagsFinding` (confirming that a noun-sense entry
is still reported inside the same verbless cell that suppresses adjacent verb-only entries),
`Evaluate_ImperativeVerblessSentenceInProcedureMode_StillFlagsVerbUsage` (confirming an imperative
instruction with no other finite verb is still flagged as a verb usage), and
`Evaluate_SubjectNounWithDeterminerAndFollowingVerb_NotFlagged` (a determiner/finite-verb-follows
regression guard).

**Ste100MarkCore-Linting-AccurateLineNumbers**: Diagnostics on a multi-line paragraph are verified to
report the actual violating source line rather than the paragraph's first line, for a paragraph
extracted end-to-end (not the line-1-pinned test helper) with the violation placed on a later
line, across the word-limit, semicolon, contraction, -ing form, and dictionary checks, plus the
underlying `ProseSegment.ResolveLine` offset-to-line resolution for both a multi-line paragraph
and a single-line segment. This scenario is tested by
`Extract_MultiLineParagraph_ResolveLineReportsEachLinesOwnLineNumber`,
`Extract_SingleLineSegment_ResolveLineAlwaysReturnsSegmentLine`,
`Evaluate_LongSentenceOnLaterLineOfMultiLineParagraph_ReportsThatLine`,
`Evaluate_SemicolonOnLaterLineOfMultiLineParagraph_ReportsThatLine`,
`Evaluate_ContractionOnLaterLineOfMultiLineParagraph_ReportsThatLine`,
`Evaluate_IngFormOnLaterLineOfMultiLineParagraph_ReportsThatLine`, and
`Evaluate_DisallowedTermOnLaterLineOfMultiLineParagraph_ReportsThatLine`.

**Ste100MarkCore-Linting-WrappedListItemPhraseMatching**: A list item's wrapped continuation
lines (lazy-continuation lines with no list marker of their own) are verified to merge into
the same `ListItem` segment as the item they continue, with `ResolveLine` correctly
attributing each half to its true source line, while a genuinely separate list item, a
nested (deeper-indented) list item, and an empty marker line's role/line-offset handling are
all verified not to be affected by the merge. An end-to-end `DictionaryChecker` case confirms
an allow-in-phrase entry split across such a wrap is now suppressed. This scenario is tested
by `Extract_ListItemWrappedAcrossLines_MergesIntoSingleListItemSegment`,
`Extract_TwoListItemsFirstWrapped_RemainSeparateSegments`,
`Extract_ListItemWithEmptyMarkerLineThenContinuation_KeepsListItemRole`,
`Extract_EmptyListMarkerThenSeparateItem_DoesNotLeakStaleLineOffset`,
`Extract_NestedListItem_DoesNotMergeIntoParentListItem`, and
`Evaluate_AllowedPhraseSplitAcrossListItemLineWrap_SuppressesDiagnostic`.

**Resolver Limitations (supplementary regression scenario, no linked requirement)**: The
tagger's known weaknesses are documented rather than hidden. Scenarios the tagger misreads
(for example an imperative such as "Test results daily", or a verb followed by a number as in
"Blocks 1 to 5 use 0.12 ohms") are not asserted as correct role resolutions. The interaction of
the resolver with `DictionaryChecker` for a verb followed by a number is verified with an
injected resolver by `Evaluate_TermFollowedByNumber_ConfidentVerbUsage_NotFlagged`, and the
conservative fallback when the tagger is inconclusive is verified by
`Evaluate_MultiSenseTerm_AmbiguousContext_ReportsAllSensesAmbiguous`.

**Suggestion Self-Filtering (supplementary regression scenario, no linked requirement)**: A
diagnostic's suggestion/citations never
recommend the exact word that was just flagged as one of its own alternatives, for both a
confidently-resolved single candidate sense and an ambiguous multi-sense result with no
confidently-resolving context. This scenario is tested by
`Evaluate_SuggestionNeverIncludesFlaggedWordItself` and
`Evaluate_AmbiguousSuggestionNeverIncludesFlaggedWordItself`.

**Compound-Phrase and Quoted-Mention Exclusion (supplementary regression scenario, no linked
requirement)**: A disallowed word that is part of a
project-approved multi-word compound/technical term (via the existing `allow-in-phrase`
mechanism) is not flagged within that phrase, while the same word used alone elsewhere in the
same document is still flagged; and a disallowed word appearing only as a mention inside a
quotation (not a use in the document's own prose) is not flagged. This scenario is tested by
`Evaluate_WordInsideApprovedCompoundPhrase_NotFlaggedButAloneElsewhereStillFlagged` and
`Evaluate_DisallowedTermInsideQuotedMention_NotFlagged`.

**Admonition-Label and Table-Header Exclusion (supplementary regression scenario, no linked
requirement)**: A bold admonition label at the start of a block
(for example "**Caution.**") and a table column-header cell (for example "Hazard") are
recognized as labels, not prose, and are excluded from the dictionary check entirely, while a
disallowed term in an adjacent ordinary sentence or table data cell is still flagged. This
scenario is tested by `Evaluate_DisallowedTermInsideAdmonitionLabel_NotFlagged` and
`Evaluate_DisallowedTermInTableHeaderCell_NotFlaggedButSameTermInDataCellStillFlagged`.

**Table-Header and Span-Detection Extraction (supplementary regression scenario, no linked
requirement)**: `MarkdownProseExtractor` tags a table's
header row (the row immediately followed by its `---` separator row) with the distinct
`SegmentRole.TableHeader`, while its data rows remain `SegmentRole.TableRow`, and a table row
with no following separator row (so its header-or-data status cannot be determined) remains
`SegmentRole.TableRow` rather than being misclassified. The extractor's span finders -
`FindAdmonitionLabelSpans` (a bold label at the very start of a block, not bold text appearing
mid-sentence) and `FindQuotedOrEmphasisSpans` (a double-quoted span, and a single-asterisk
emphasis span distinct from a double-asterisk bold span) - are verified directly. This scenario
is tested by `Extract_TableWithSeparatorRow_FirstRowIsTableHeader`,
`Extract_TableRowWithoutFollowingSeparator_RemainsTableRow`,
`FindAdmonitionLabelSpans_LabelAtBlockStart_ReturnsOneSpan`,
`FindAdmonitionLabelSpans_BoldTextMidSentence_ReturnsNoSpans`,
`FindQuotedOrEmphasisSpans_QuotedTitle_ReturnsSpan`, and
`FindQuotedOrEmphasisSpans_SingleAsteriskEmphasis_ReturnsSpanNotBold`.

**Ste100MarkCore-Linting-Configuration**: YAML configuration loading and resolution are verified for
defaults, malformed files, missing files, complete schemas, first-match-wins mode profiles,
profile globs (case, character classes, and the rejection of a malformed, empty, or rooted glob
when the file loads),
and layered rules/dictionary profile deltas. This scenario is tested by
`Load_NullPath_ReturnsDefaultConfiguration`,
`Load_NonExistentPath_ThrowsLintConfigurationException`,
`Load_FullConfigurationFile_ParsesAllSections`, `Load_MalformedYaml_ThrowsLintConfigurationException`,
`ResolveMode_NoMatchingProfile_ReturnsDefaultMode`,
`ResolveMode_MatchingProfileGlob_ReturnsOverriddenMode`,
`ResolveMode_MultipleProfiles_UsesFirstMatch`,
`ResolveMode_MatchingProfileWithNullMode_FallsThroughToDefault`,
`ResolveMode_ProfileGlobDifferentCase_MatchesCaseInsensitively`,
`ResolveMode_ProfileGlobWithCharacterClass_MatchesFile`,
`ResolveMode_ProfileGlobWithParentSegment_MatchesFileOutsideBase`,
`Load_ProfileGlobMalformed_ThrowsLintConfigurationExceptionNamingGlobAndFile`,
`Load_ProfileGlobRooted_ThrowsLintConfigurationException`,
`Load_ProfileGlobMissing_ThrowsLintConfigurationException`,
`ResolveMode_ProfileGlobMalformedWithoutLoad_ThrowsLintConfigurationException`,
`ResolveRules_NoMatchingProfile_ReturnsGlobalRules`,
`ResolveRules_MatchingProfile_LayersDeltaOverGlobalRules`,
`ResolveRules_MultipleMatchingProfiles_LayersAllDeltasInOrder`,
`ResolveAllowedTerms_NoMatchingProfile_ReturnsGlobalTermsOnly`,
`ResolveAllowedTerms_MatchingProfile_UnionsWithGlobalAllowList`,
`ResolveAllowedPhrases_NoMatchingProfile_ReturnsGlobalPhrasesOnly`,
`ResolveAllowedPhrases_MatchingProfile_UnionsWithGlobalPhraseList`,
`Run_ProcedureModeOverride_AppliesStricterWordLimit`, and
`Run_ProfileDictionaryAllowList_PermitsTermOnlyWithinProfileGlob`.

**Ste100MarkCore-Linting-ExplicitPhraseAllowance**: The `dictionary.allow-in-phrase`
phrase-scoped allowance is verified for suppressing a disallowed term only when the match falls
entirely inside a configured phrase while the same term elsewhere in the same segment is still
flagged, case-insensitive matching, matching across whitespace variation consistent with a
multi-word `Disallow` term, an unrelated configured phrase not suppressing an unmatched
occurrence, and omitting the `allowedPhrases` argument entirely (the default) not suppressing
any match. This scenario is tested by
`Evaluate_TermInsideAllowedPhrase_NotFlaggedButSameTermElsewhereStillFlagged`,
`Evaluate_TermInsideAllowedPhraseDifferentCasing_StillSuppressesDiagnostic`,
`Evaluate_AllowedPhraseMatchesAcrossWhitespace_SuppressesDiagnostic`,
`Evaluate_AllowedPhrasesUnrelatedPhrase_StillFlagsDisallowedTerm`, and
`Evaluate_NoAllowedPhrasesSupplied_StillFlagsTermInsideWouldBePhrase`. The matching rules of the
index that implements this allowance are verified under
**Ste100MarkCore-Linting-ExplicitPhraseAllowance** below. Configuration resolution
of the global `dictionary.allow-in-phrase` list unioned with a matching profile's
`dictionary.allow-in-phrase` delta is verified by
`ResolveAllowedPhrases_NoMatchingProfile_ReturnsGlobalPhrasesOnly` and
`ResolveAllowedPhrases_MatchingProfile_UnionsWithGlobalPhraseList` (listed above).

**Ste100MarkCore-Linting-GlossaryPhraseAllowance**: Each multi-word approved glossary term and
variant, including entries with `visible: false`, is verified as an implicit allow-in-phrase
entry: a dictionary word inside the term is not reported, the same word elsewhere is, matching is
case-insensitive, a longer deprecated term that contains the approved term and a partial overlap
are still reported, a deprecated-file entry inside an approved term is not reported there, and
nothing changes when `dictionary.enabled` is false. The glossary phrase index (`PhraseIndex`) is
verified for overlapping phrases, whitespace runs, letter case, hyphen and word-character
boundaries, punctuation tokens, text edges, and blank phrases, and a differential test compares it
with the combined lookahead regex it replaced on a randomized corpus of phrases and texts. This
scenario is tested by
`Run_GlossaryTermContainsDisallowedWord_NotFlaggedInsideTerm`,
`Run_GlossaryTermContainsDisallowedWord_StillFlaggedElsewhere`,
`Run_GlossaryVariantContainsDisallowedWord_NotFlagged`,
`Run_GlossaryVisibleFalseTerm_SuppressesContainedWord`,
`Run_GlossaryTermDifferentCasing_SuppressesContainedWord`,
`Run_GlossaryTermPartialOverlap_StillFlagged`,
`Run_DeprecatedLongerTermContainingApprovedTerm_StillFlagged`,
`Run_DeprecatedFileEntryInsideApprovedTerm_NotFlagged`,
`Run_DictionaryDisabled_GlossaryPhrasesHaveNoEffect`,
`Evaluate_GlossaryPhraseIndex_OverlappingPhrasesBothHonored`,
`Evaluate_ManyGlossaryPhrases_SuppressesOnlyContainedHits`,
`Contains_SpanInsidePhrase_ReturnsTrueOnlyInsidePhrase`,
`Contains_OverlappingPhrases_BothHonored`,
`Contains_WhitespaceRuns_Tolerated`,
`Contains_DifferentCase_Matches`,
`Contains_HyphenBeforePhrase_NotContained`,
`Contains_PhraseFollowedByWordCharacter_NotContained`,
`Contains_PhraseWithPunctuation_Matches`,
`Contains_PhraseAtTextEdges_Matches`,
`Contains_BlankPhraseOrNoPhrases_ReturnsFalse`, and
`Contains_RandomizedCorpus_MatchesPerPhraseRegexOracle`. The `LintGlossary` side is verified by
`GetAllowedPhrases_ReturnsMultiWordTermsAndVariantsIncludingHidden` and
`GetAllowedPhrases_SingleWordTerms_Excluded`. A one-off measurement (not a committed test) with
200 generated files of 200 lines each and generic synthetic glossaries of 100, 1,000, and 10,000
terms showed that the index keeps total lint time nearly flat (about 1.7 s to 3 s) where the
combined regex grew from about 2.5 s to about 10 s, and the output was identical.

**Ste100MarkCore-Linting-ExplicitPhraseAllowance**: Configured `dictionary.allow-in-phrase` entries
use the same `PhraseIndex` as glossary phrases. The index is verified for single-word entries and
their word boundaries, a literal tab or non-breaking space in a phrase (matching only itself), a
space matching a non-breaking space in the text, a double space needing at least two whitespace
characters, leading and trailing spaces needing whitespace at the edge, regular-expression
metacharacters being literal, Unicode letters ignoring case, occurrences that overlap another
occurrence of the same phrase all being honored, a span that starts with punctuation being
resolved through its first token, a punctuation-only span (such as `&` inside `R&D`) being
resolved through its neighboring tokens, and a punctuation-only phrase being ignored. The
randomized differential test compares the index with the original per-phrase regex implementation,
which is kept in the test code only as an oracle, over single-word, doubled-space, edge-space,
tab, non-breaking-space, punctuation, and self-overlapping phrases and every span in the text; the
only accepted differences are the all-occurrence behavior above and ordinal case comparison
(exotic Unicode folds such as the Kelvin sign no longer match). Per-profile isolation and reuse
of one index across files with the same sources are verified end to end by
`Run_ProfileAllowInPhrase_IsolatedPerProfileAndSharedAcrossFiles` and
`ResolveAllowedPhraseKey_DependsOnlyOnContributingProfiles`. This scenario is tested by
`Evaluate_TermInsideAllowedPhrase_NotFlaggedButSameTermElsewhereStillFlagged`,
`Evaluate_TermInsideAllowedPhraseDifferentCasing_StillSuppressesDiagnostic`,
`Evaluate_AllowedPhraseMatchesAcrossWhitespace_SuppressesDiagnostic`,
`Evaluate_SingleWordAllowedPhrase_SuppressesDiagnostic`,
`Evaluate_PunctuationTermInsideAllowedPhrase_SuppressesOnlyThere`,
`Run_ProfileAllowInPhrase_IsolatedPerProfileAndSharedAcrossFiles`,
`ResolveAllowedPhraseKey_DependsOnlyOnContributingProfiles`,
`Contains_SingleWordPhrase_MatchesWholeWordOnly`,
`Contains_LiteralTabInPhrase_MatchesOnlyTab`,
`Contains_LiteralNonBreakingSpaceInPhrase_MatchesOnlyThatCharacter`,
`Contains_SpaceInPhrase_MatchesNonBreakingSpaceInText`,
`Contains_DoubleSpaceInPhrase_RequiresTwoWhitespaceCharacters`,
`Contains_LeadingAndTrailingSpace_RequireWhitespaceAtEdges`,
`Contains_MetacharactersInPhrase_AreLiteral`,
`Contains_UnicodeLetters_MatchIgnoringCase`,
`Contains_SelfOverlappingOccurrences_AllHonored`,
`Contains_SpanStartingWithPunctuation_UsesFirstTokenInsideSpan`,
`Contains_PunctuationOnlySpan_UsesNeighboringTokens`, and
`Contains_PunctuationOnlyPhrase_Ignored`. A one-off measurement (not a committed test) with 200
generated files of 200 lines each and generic synthetic entries showed 1,000 entries linting in
about 1.7 s and 10,000 entries in about 1.8 s (previously about 32 s and 480 s with one regex per
entry, and about 2.9 s and 12 s with a combined regex), with byte-identical `json-detailed`
output to the previous implementation on a corpus that produces about 1.6 MB of findings.

**Ste100MarkCore-Linting-FileSelection**: The selection of the files of a run is verified for
positional globs that replace the configured scope. Support for glob patterns and literal file
paths that are absolute (a Windows drive letter, a UNC path, or a POSIX-style leading `/`), in
addition to patterns relative to the current directory, is verified by
`Run_PositionalGlobs_OverrideConfigInclude`,
`Run_RelativeGlobPattern_MatchesConfiguredFiles`,
`Run_AbsoluteGlobPattern_MatchesConfiguredFiles`,
`Run_RelativeLiteralFilePath_MatchesSingleFile`,
`Run_AbsoluteLiteralFilePath_MatchesSingleFile`,
`Run_AbsoluteIncludeWithRelativeExclude_ExcludesMatchedFile`,
`Run_AbsoluteIncludeWithAbsoluteExclude_ExcludesMatchedFile`, and
`Run_AbsoluteIncludeWithMismatchedCasingAndRelativeExclude_ExcludesMatchedFile`. The mismatched
casing scenario compares a literal folder prefix, which follows the case rule of the operating
system, so it is skipped on Linux and linked with the `windows@` source filter. The absolute
spelling of the working directory in these scenarios is taken from the working directory itself,
because matching of absolute patterns is lexical and does not resolve a link alias of the folder.
The glob syntax is verified by `Run_UppercaseGlobExtension_MatchesLowercaseFile` (case),
`Run_QuestionMarkAndCharacterClassGlobs_SelectMatchingFiles` (`?`, `[12]`, and `[!1]`),
`Run_BracketedFileNameWrittenAsClassEscape_SelectsLiteralName` (`[[]` for a literal bracket),
`Run_DotFilesAndDotFolders_AreMatchedByWildcards`, and
`Run_TrailingSlashGlob_SelectsNoFiles_FolderStarStarSelectsFiles` (a trailing `/` selects no
file, and `/**` selects the files below the folder). The handling of links is verified by
`Run_LinkedFolderBelowBase_IsNotEntered` (the link is not entered, so the files appear once) and
`Run_LinkedFolderNamedInPattern_IsEntered`; both are skipped when the platform cannot create a
link. A missing absolute folder gives no file and no error in
`Run_AbsoluteGlobUnderMissingFolder_ReportsNoFilesMatched`, and the order of the result is
ordinal on the relative path in `Run_ResultOrder_IsOrdinalOnRelativePath`. The parsing of
the command-line options that supply the patterns is verified in the Ste100Mark system
verification.

**Ste100MarkCore-Linting-FileSelection-Exclusions**: The `!` exclusions are verified for the
positional globs, where `Run_NegatedPositionalGlob_ExcludesMatchingFiles` shows that a `!` glob
removes the files it matches and `Run_NegatedPositionalGlobs_AreOrdered_LaterIncludeRestoresFile`
shows that a later glob restores a file. For the configuration file,
`Run_ConfigExclude_RemovesFilesMatchedByEveryInclude` shows that an `exclude` pattern removes its
files from every `include` pattern, `Run_ConfigIncludeWithNegatedEntry_ExcludesMatchingFiles`
shows that a `!` entry of the `include` list is an exclusion with the exclude patterns still
winning, and `Run_ConfigExcludeStartingWithBang_ReportsConfigurationError` shows that an `exclude`
entry that starts with `!` fails the run with an error that names the entry. An absolute include
with a relative exclude is verified by
`Run_AbsoluteIncludeWithRelativeExclude_ExcludesMatchedFile`.

**Ste100MarkCore-Linting-FileSelection-InvalidPattern**: The errors are verified for a malformed
positional glob (`Run_MalformedGlob_ReportsErrorAndFails`: exit code 1, the pattern named, no
exception), a root-relative glob on Windows (`Run_RootRelativeGlob_ReportsConfigurationError`), and
a UNC glob whose host cannot be reached on Windows (`Run_UncGlobUnreachableHost_ReportsError`),
which both use the `windows@` source filter. The exclude entry that starts with `!` is verified by
`Run_ConfigExcludeStartingWithBang_ReportsConfigurationError`. Invalid profile globs are verified
by `Load_ProfileGlobMalformed_ThrowsLintConfigurationExceptionNamingGlobAndFile`,
`Load_ProfileGlobRooted_ThrowsLintConfigurationException`,
`Load_ProfileGlobMissing_ThrowsLintConfigurationException`, and
`ResolveMode_ProfileGlobMalformedWithoutLoad_ThrowsLintConfigurationException`.

**Ste100MarkCore-Linting-OutputFormats**: Text and JSON reporting are verified at the formatter
level. The JSON tests assert the field names, their types, and the structure of the document, and a golden
comparison holds the default JSON report to a reference document of the same version; the reports of earlier
releases are not compared. This scenario is tested by
`Report_TextFormat_WritesDiagnosticLinesAndSummary`,
`Report_JsonFormat_WritesSingleJsonDocumentWithExpectedSchema`,
`Report_NoDiagnostics_WritesZeroCountSummary`,
`Report_NoFilesMatchedTrue_WritesFailureSummaryLine`,
`Report_NoFilesMatchedFalseWithZeroFilesChecked_WritesZeroCountSummary`,
`Report_JsonFormat_NoFilesMatchedTrue_IncludesNoFilesMatchedField`, and
`Report_JsonFormat_WritesCitationsForDictionaryDiagnostic`.

**Ste100MarkCore-Linting-ReportedFiles**: The JSON report's `files` array is verified to list every
file the effective selection resolved to, with its relative path and `"checked"` status, and to
omit files removed by a configured exclude pattern. This scenario is tested by
`Report_JsonFormat_WritesSingleJsonDocumentWithExpectedSchema`,
`Report_JsonFormat_NoFilesMatchedTrue_IncludesNoFilesMatchedField`, and
`Run_JsonFormat_FilesArrayListsCheckedFilesAndOmitsExcludedFiles`.

**Ste100MarkCore-Linting-DetailedOutput**: The detailed JSON format is verified at the formatter
level (schema, context lines, every default field kept, detail only on dictionary findings)
and through the linter (a heading, paragraph, list item and table cell finding, with a structural
finding without detail). This scenario is tested by
`Report_JsonDetailed_KeepsDefaultFieldsAndAddsDetail` and
`Run_JsonDetailed_ReportsDetailForEachBlockKind`.

**Ste100MarkCore-Linting-DetailedOutput-Compatibility**: The default JSON output of a fixed
scenario is held against a reference document, and the default
formats are shown to carry no detailed member. This scenario is tested by
`Report_JsonDefault_ByteIdenticalToGolden`, `Report_JsonDefaultWithDetails_IgnoresDetail`, and
`Run_JsonDetailed_ZeroContextOmitsContext_DefaultFormatsHaveNoDetail`. The default text output
and the rule listing are held against reference documents in the Ste100Mark system verification.

**Ste100MarkCore-Linting-DetailedOutput-Evidence**: Evidence collection is verified at the checker
(off by default, on for base, inflected, split, hyphenated, participle and inconclusive cases),
at the resolver (each outcome, agreement with `Resolve`, and the default interface method), and
at the detail builder (tagger fields and empty optional fields). This scenario is tested by the
unit tests listed for `Ste100MarkCore-Linting-DetailedOutput-Evidence` in `finding-detail.yaml`.

**Ste100MarkCore-Linting-DetailedOutput-Confidence**: Every row of the confidence table, including
precedence between rows, is verified with one theory case per row. This scenario is tested by
`Classify_ConfidenceTable_ReturnsClassAndReason`.

**Ste100MarkCore-Linting-DetailedOutput-SuppressionHints**: The hint options for base, generated,
third-person, split and hyphenated forms, phrase neighbors, quoting and the standing warning are
verified. This scenario is tested by `Hints_BaseTerm_HasNoGlossaryOption`,
`Hints_GlossaryOnlyForGeneratedForms`, `Hints_ThirdPersonForm_HasNoGlossaryOption`,
`Hints_AllowInPhrase_UsesNeighborWords`, `Hints_AllowInPhrase_OmittedWithoutNeighbors`,
`Hints_AllowInPhrase_SkipsPunctuationAndQuotesSpecialCharacters`,
`Hints_SplitPhrasal_AllowsBaseTermWithoutGlossary`, `Hints_Hyphenated_AllowsPrefixedSpelling`,
and `Hints_AlwaysIncludeWarning`.

**Ste100MarkCore-Linting-DetailedOutput-Context**: The sentence, its cap, the column location for
the n-th occurrence, the unverifiable and table cases, multi-line line resolution, context
clamping and capping, and the context kind are verified. This scenario is tested by
`Build_Sentence_IsTheSentenceHoldingTheSpan`, `Build_LongSentence_IsCappedAndMarkedTruncated`,
`Build_Span_LocatesNthOccurrenceColumn`, `Build_Span_ColumnsNotExactWhenSourceDiffers`,
`Build_TableCell_RequiresSingleOccurrenceInRow`, `Build_Span_UsesResolvedSourceLine`,
`Build_Context_ClampsToFileAndOmitsForZero`, `Build_Context_CapsLongLines`, and
`Build_ContextKind_FollowsSegmentRole`.

**Ste100MarkCore-Linting-ExitCode**: The outcome of a result is verified for clean files, error findings,
strict-mode warning promotion, and configuration failures. The test host maps the outcome `Success` to exit code
0 and `Failed` to exit code 1; the library itself returns `LintOutcome` and raises
`LintConfigurationException`, and does not have exit codes. A configuration that cannot be used raises
`LintConfigurationException` when the linter is created.
This scenario is tested by `Run_CleanMarkdownFile_ProducesSuccessExitCode`,
`Run_FileWithSemicolon_ProducesFailureExitCode`,
`Run_WarnOnlyFinding_WithoutStrict_ProducesSuccessExitCode`,
`Run_WarnOnlyFinding_WithStrict_ProducesFailureExitCode`,
`Run_MissingExplicitConfigFile_ReportsErrorWithoutThrowing`,
`Linter_Lint_StrictAndSeverity_GiveTheDocumentedOutcome`, and
`Linter_Creation_ConfigurationProblems_ThrowLintConfigurationException`. The exit codes and the JSON-mode failure
signaling of the real host are verified in the Ste100Mark system verification.

**Ste100MarkCore-Linting-EmptyFileSet**: The outcome `NoFilesMatched`, the JSON
`noFilesMatched` field, the distinct text wording, and the `LinterOptions.AllowEmptySelection` opt-out are
verified for both the glob and configured-include/exclude routes to zero matched files; the test host maps
the outcome to exit code 2 and the `--allow-empty` flag to the option. This scenario is
tested by
`Run_NoFilesMatchViaGlobs_ProducesNoFilesMatchedExitCode`,
`Run_NoFilesMatchViaConfigInclude_ProducesNoFilesMatchedExitCode`,
`Run_NoFilesMatchViaConfigIncludeExcludeSubtraction_ProducesNoFilesMatchedExitCode`,
`Run_NoFilesMatchWithAllowEmpty_ProducesSuccessExitCode`,
`Linter_LintFiles_NoMatchingFiles_ReportsNoFilesMatchedUnlessAllowed`,
`Report_NoFilesMatchedTrue_WritesFailureSummaryLine`,
`Report_NoFilesMatchedFalseWithZeroFilesChecked_WritesZeroCountSummary`, and
`Report_JsonFormat_NoFilesMatchedTrue_IncludesNoFilesMatchedField`.

**Ste100MarkCore-Linting-ProjectGlossary**: Glossary loading is verified by unit tests for entry
parsing (including the required, non-empty definition), path and glob resolution (the `?` and
`[...]` wildcards, a malformed glob, and on Windows a UNC glob whose host cannot be reached, which
uses the `windows@` source filter),
environment-variable expansion, unreachable sources, merge and conflict rules (independent of
file order), deprecated terms, and tagger-glossary mode. The
resolver is verified with the real tagger: a glossary changes the sense decision and makes an
unknown word resolve as a noun in hard and soft mode, and two glossaries never share cached
results. `Linter` scenarios through the test host confirm that an approved term is not
reported, that a deprecated term reports its replacement, and that a missing file or a conflict
fails the run. This scenario is tested by the tests listed for the `LintGlossary` unit
(`Load_*`, `ValidateAgainst_*`), `Resolve_GlossaryUnknownWordNoun_ResolvesNounInHardMode`,
`Resolve_SoftGlossaryMatchedToken_CountsAsKnownWord`,
`Resolve_TwoGlossaries_SameSentence_DoNotShareCache`,
`Run_GlossaryChangesSenseDecision_ReportsConfidentSense`, `Run_GlossaryTerm_IsNotFlagged`,
`Run_GlossaryFileMissing_ReportsErrorAndFails`,
`Run_GlossaryConflictsWithDictionaryKey_ReportsErrorNamingTerm`,
`Run_DictionaryDisabled_DoesNotLoadGlossary`, and `Run_DeprecatedTerm_ReportsUseReplacement`.

**Ste100MarkCore-Linting-RuleCatalog**: The rule catalog is verified to contain exactly every rule
code the linter can emit, to classify official/mechanical/advisory status and suggestion kind
correctly, to report both writing modes for every rule, and to serialize as a valid camelCase
JSON array. This scenario is tested by `RuleCatalog_Entries_ContainsEveryEmittedRuleCode`,
`RuleCatalog_Entries_ClassifiesOfficialMechanicalAndAdvisoryRulesCorrectly`,
`RuleCatalog_Entries_ClassifiesSuggestionKindCorrectly`,
`RuleCatalog_Entries_ModesIncludeBothWritingModes`, and
`RuleCatalog_ToJson_ProducesValidCamelCaseJsonArray`.

**Ste100MarkCore-Linting-CodeConfiguration**: A configuration that is built in code can express the
settings of the YAML file. A linter that is created from YAML text and one that is created from the equivalent
`LintConfig` give identical JSON reports for the same files, and the reports are not empty. The equivalent
configuration covers the include and exclude lists, the default mode, the rules, a profile with a mode, rules,
and dictionary deltas, inline `disallow` entries, `allow`, `allow-in-phrase`, an inline glossary, a glossary
file, a deprecated-terms file, and the glossary mode. A second test shows that each of these settings has
its documented effect, so the comparison covers real behavior. A third test binds every YAML key of the
file format into its counterpart in the code model. A glossary entry that is built in code approves its
term, and an entry without a definition is rejected, and a null collection or section is treated as empty or
as the defaults. This scenario is tested by
`LintConfig_CodeAndYaml_EquivalentConfigurations_GiveIdenticalReports`,
`LintConfig_FullConfiguration_AppliesGlossaryDeprecatedProfileAndPhraseSettings`,
`LintConfig_FromYaml_FullConfiguration_BindsEverySection`,
`Linter_Constructor_CodeBuiltGlossary_ApprovesTermAndValidatesDefinition`, and
`Linter_Constructor_NullCollectionsAndSections_AreTreatedAsDefaults`.

**Ste100MarkCore-Linting-YamlConfiguration**: The configuration loaders are verified for a file, for text, and
for the default file of a folder. A configuration that is loaded with `LintConfig.FromFile` has the same
values as the same text that is loaded with `LintConfig.FromYaml`, and empty text gives the defaults. A null
argument is rejected, and an empty path is rejected for `FromFile`. `Linter.FromDirectory` uses the
`.ste100mark.yaml` of a folder, and the defaults for a folder without one. A relative dictionary path
resolves against the folder of the configuration file for `Linter.FromConfigFile`, and a relative glossary
path resolves against the base directory for `Linter.FromYaml`. This scenario is tested by
`LintConfig_FromFile_SameTextAsFromYaml_BindsTheSameValues`,
`LintConfig_FromYaml_FullConfiguration_BindsEverySection`, `LintConfig_FromYaml_EmptyText_GivesDefaults`,
`LintConfig_FromFileAndFromYaml_InvalidArguments_ThrowArgumentExceptions`,
`Linter_FromDirectory_WithAndWithoutConfigurationFile_UsesFileOrDefaults`,
`Linter_FromConfigFile_RelativeDictionaryPath_ResolvesAgainstFileFolder`, and
`Linter_FromYaml_RelativeGlossaryPath_ResolvesAgainstBaseDirectory`.

The requirements of the two units that these scenarios cover are verified by the tests of their own unit.
`LintConfigApiTests.cs` holds tests of both units because they share fixtures, and it is in the review sets of both. The
tests named `LintConfig_*` that load and bind a configuration
(`LintConfig_FromYaml_FullConfiguration_BindsEverySection`, `LintConfig_FromFile_SameTextAsFromYaml_BindsTheSameValues`,
`LintConfig_FromYaml_EmptyText_GivesDefaults`, and
`LintConfig_FromFileAndFromYaml_InvalidArguments_ThrowArgumentExceptions`) verify the requirements
`Ste100MarkCore-LintConfig-CodeModel`, `-YamlFile`, and `-YamlText` of the `LintConfig` unit. The creation of a linter
from a file (`Linter_FromConfigFile_RelativeDictionaryPath_ResolvesAgainstFileFolder`), a folder
(`Linter_FromDirectory_WithAndWithoutConfigurationFile_UsesFileOrDefaults`), YAML text
(`Linter_FromYaml_RelativeGlossaryPath_ResolvesAgainstBaseDirectory`), or code
(`Linter_Constructor_CodeBuiltGlossary_ApprovesTermAndValidatesDefinition` and
`Linter_Constructor_NullCollectionsAndSections_AreTreatedAsDefaults`), and the equivalence of the code and the YAML
route (`LintConfig_CodeAndYaml_EquivalentConfigurations_GiveIdenticalReports` and
`LintConfig_FullConfiguration_AppliesGlossaryDeprecatedProfileAndPhraseSettings`), verify the requirements
`Ste100MarkCore-Linter-FromConfigFile`, `-FromDirectory`, `-FromYaml`, `-CodeConfiguration`, and
`-ConfigurationEquivalence` of the `Linter` unit. The last two tests keep the `LintConfig_` prefix of their first
release, but they lint through a `Linter`, so they are tests of the `Linter` unit.

**Ste100MarkCore-Linting-LintStrings**: A clean string passes with the default display path `document.md`
and no findings. A string with violations gives findings that carry the rule code, the severity, the line,
and the display path that the caller gave. The display path is matched against the profile globs, so a path
inside the glob of a procedure-mode profile gets the stricter word limit. A null string and an empty display
path are rejected with the argument exceptions. A file with the same content as a string gives the same
report as the string. This scenario is tested by
`Linter_Lint_CleanString_ReturnsSuccessWithoutDiagnostics`,
`Linter_Lint_StringWithViolations_ReportsRuleCodeSeverityLineAndDisplayPath`,
`Linter_Lint_DisplayPathMatchingProfileGlob_AppliesProfileMode`,
`Linter_Lint_InvalidArguments_ThrowArgumentExceptions`, and
`Linter_LintFiles_FileWithSameContentAsString_GivesSameReportAsLint`. The detailed findings option fills the
detail of dictionary findings only, and the context-line count is validated, as shown by
`Linter_Lint_DetailedFindings_FillsDetailForDictionaryFindingsOnly`,
`LinterOptions_ContextLines_OutOfRange_ThrowsArgumentOutOfRangeException`,
`LinterOptions_Defaults_MatchDocumentedValues`, and
`Linter_Options_ReflectsEffectiveOptionsAndIsNotTheCallersInstance`.

**Ste100MarkCore-Linting-LintFiles**: The file methods are verified in a temporary folder. A glob is anchored at the
base directory that the caller gives, and the display paths are relative to it. Explicit paths, `!` patterns, and
absolute paths select files. The configured include and exclude lists select files relative to the base directory, or to
the configuration folder when the linter has one, the scope has another base folder, and the caller gives no base
directory (a base directory that the caller names always wins, and with a scope in the options it must be the base
folder of that scope), an empty include list means every Markdown file below it, and an `exclude` pattern that starts
with `!` is rejected with `LintConfigurationException`. A malformed pattern raises the same exception. A token that was
canceled before the call stops the run with `OperationCanceledException`, and the argument contracts of the file methods
are enforced. A caller-supplied contained scope lints the files inside it and refuses a pattern outside it, and a
trusted scope gives the same result as the default access. This scenario is tested by
`Linter_LintFiles_GlobWithBaseDirectory_ChecksMatchingFilesWithRelativeDisplayPaths`,
`Linter_LintFiles_ExplicitPathsAndNegation_SelectFiles`,
`Linter_LintConfiguredFiles_IncludeAndExclude_SelectFilesRelativeToBaseDirectory`,
`Linter_LintConfiguredFiles_ScopeBaseNotConfigDirectory_AnchorsPatternsAtConfigDirectory`,
`Linter_LintConfiguredFiles_NoScopeInOptions_AnchorsPatternsAtBaseDirectory`,
`Linter_LintConfiguredFiles_BaseDirectoryEqualToScopeBase_AnchorsPatternsAtBaseDirectory`,
`Linter_LintConfiguredFiles_BaseDirectoryDifferentFromScopeBase_ThrowsOnlyWithScopeInOptions`,
`Linter_LintConfiguredFiles_EmptyIncludeList_ChecksAllMarkdownFiles`,
`Linter_LintConfiguredFiles_ExcludeStartingWithBang_ThrowsLintConfigurationException`,
`Linter_LintFiles_MalformedPattern_ThrowsLintConfigurationException`,
`Linter_LintFiles_CanceledToken_ThrowsOperationCanceledException`,
`Linter_LintFiles_InvalidArguments_ThrowArgumentExceptions`,
`Linter_LintFiles_ContainedScope_LintsInsideAndRefusesOutside`,
`Linter_LintConfiguredFiles_TrustedScope_GivesSameResultAsDefaultAccess`, and
`Linter_LintFiles_ExplicitTrustedScope_OverridesContainedOptionsScope`.

**Ste100MarkCore-Linting-ConfinedFiles**: Every file that the linter reads goes through a FileScope scope, which
is verified with a contained scope in `LinterOptions.Scope` over a temporary folder that holds a `root` folder
(the only root) and an `outside` folder, with links made by the FileScope `ScratchDirectory` (a junction on
Windows and a symbolic link elsewhere, and a hard link on every platform); the tests skip a kind of link that
the machine cannot create and say so. A dictionary, a glossary, and a deprecated-terms file that the
configuration names outside the root, by an absolute path, with `..`, through a folder link in both contained
modes, or as a hard link, are refused with a `LintConfigurationException` that names the path, while the same
configuration without a scope reads the file. A glob outside the root, and an include pattern outside it, through a
link, or that selects a hard-linked document, are refused, and so is a glossary or deprecated-terms glob that selects a
hard-linked file, in both contained modes. The discovery and the load of the configuration file
are confined: a folder outside the root and a hard-linked `.ste100mark.yaml` are refused, and a file inside is
loaded. Files inside the root are read in both contained modes. A trusted scope in the options gives the same
report as no scope, including a byte-order mark and CRLF line ends, and a path outside the configuration folder is
still read without a scope. An explicit scope wins over the scope in the options, a base directory that differs from
the base folder of the scope in the options is an `ArgumentException`, and the linter keeps the scope instance. A
folder that is named as the dictionary file is reported as not found, as it was before. This scenario is tested by
`Linter_FromYaml_ContainedScopeFileOutsideRoots_ThrowsNamingPath`,
`Linter_FromYaml_ContainedScopeGlobOutsideRoots_ThrowsNamingFolder`,
`Linter_FromYaml_ContainedScopeFileThroughFolderLink_ThrowsNamingPath`,
`Linter_FromYaml_ContainedScopeFileHardLinkedOutside_ThrowsNamingPath`,
`Linter_FromYaml_ContainedScopeGlobSelectsHardLinkedFile_ThrowsNamingPath`,
`Linter_LintConfiguredFiles_ContainedOptionsScopeIncludeOutside_ThrowsNamingFolder`,
`Linter_LintConfiguredFiles_ContainedOptionsScopeIncludeThroughLinks_Throws`,
`Linter_FromDirectory_ContainedScope_ConfinesDiscoveryAndLoad`,
`Linter_FromDirectory_ContainedScopeConfigHardLinked_Throws`,
`Linter_FromYaml_ContainedScopeInside_LoadsAndLints`,
`Linter_LintFiles_TrustedOptionsScope_GivesSameReportAsNoScope`,
`Linter_Options_CopiesScope_ReferenceKept`,
`Load_ContainedScopeDictionaryOutsideRoots_ThrowsAndTrustedScopeLoads`,
`Load_ContainedScopeDictionaryThroughLink_Throws`, and `Load_DictionaryFileIsFolder_ThrowsNotFound`. At the unit level,
the glossary and deprecated-terms paths, the anchoring of a relative path at the configuration folder when the scope
has another base folder, the refusal and the expansion of a `${VAR}` reference, and a name longer than 255
characters are verified by `Load_ContainedScopeFileOutsideRoots_ThrowsNamingPath`,
`Load_ContainedScopeFileThroughLink_ThrowsAndTrustedScopeReads`,
`Load_ContainedScopeWithBaseAboveConfigDirectory_AnchorsRelativePathsAtConfigDirectory`,
`Load_TrustedScopeEnvironmentVariable_IsExpanded`, and `Load_OverlongNameSegment_ThrowsLintConfigurationException`,
and the load of a configuration file through a scope by `LintConfig_FromFile_ScopeOverload_SameValuesAsPathOverload`,
`LintConfig_FromFile_ContainedScope_RefusesOutsideAndReportsMissingInside`,
`LintConfig_FromFile_ContainedScopeHardLinked_Throws`, and
`LintConfig_FromFile_ScopeOverloadInvalidArguments_ThrowArgumentExceptions`. The environment variable case of the
linter is `Linter_FromYaml_ContainedScopeEnvironmentVariableInGlossaryPath_IsRefused`.

**Ste100MarkCore-Linting-ReportParity**: The reports are formed by `DiagnosticReporter` alone, from a
`LintResult` and `ReportOptions`. The tests use synthetic results and compare the text and the JSON with
exact expectations: the finding lines and the summary line, the line and column of a finding that has a
column, the citations of a dictionary finding, the zero-count summary, and the distinct line for an empty
selection with the default advice, with a custom advice, and with an empty advice. The default JSON report of
a fixed result equals a stored reference document byte for byte. The detailed report keeps every default
field and adds the schema, the context lines, and the detail, and the default report ignores a detail that is
present. `Write` writes the string of `Format` with one line break, and a null argument is rejected. The
JSON document carries `noFilesMatched`. This scenario is tested by
`Report_TextFormat_WritesDiagnosticLinesAndSummary`,
`DiagnosticReporter_Format_DiagnosticWithColumn_WritesLineAndColumn`,
`Report_JsonFormat_WritesSingleJsonDocumentWithExpectedSchema`,
`Report_JsonFormat_WritesCitationsForDictionaryDiagnostic`,
`Report_NoDiagnostics_WritesZeroCountSummary`,
`Report_NoFilesMatchedTrue_WritesFailureSummaryLine`,
`DiagnosticReporter_Format_NoFilesMatchedWithCustomAdvice_UsesTheAdvice`,
`DiagnosticReporter_Format_NoFilesMatchedWithEmptyAdvice_OmitsTheAdvice`,
`Report_JsonFormat_NoFilesMatchedTrue_IncludesNoFilesMatchedField`,
`Report_JsonDetailed_KeepsDefaultFieldsAndAddsDetail`, `Report_JsonDefaultWithDetails_IgnoresDetail`,
`Report_JsonDefault_ByteIdenticalToGolden`,
`DiagnosticReporter_Write_WritesFormattedReportAndOneLineBreak`, and
`DiagnosticReporter_FormatAndWrite_NullArguments_ThrowArgumentNullException`.

**Ste100MarkCore-Linting-Outcome**: The counts of a result are derived from the severities of its
diagnostics. The outcome follows the precedence: no files matched when nothing was checked and an empty
selection is not accepted, then failed for an error finding or, in strict mode, a warn finding, then success.
The three values of `LintOutcome` equal the exit codes 0, 1, and 2 of the tool. A linter that lints strings
and files gives the documented outcome for each combination of severity and strict mode, and a selection that
matches no file gives the no-files outcome unless the options allow it. This scenario is tested by
`LintResult_Counts_AreDerivedFromSeverities`, `LintResult_Outcome_FollowsThePrecedenceRules`,
`LintOutcome_Values_EqualCommandLineExitCodes`, `Linter_Lint_StrictAndSeverity_GiveTheDocumentedOutcome`, and
`Linter_LintFiles_NoMatchingFiles_ReportsNoFilesMatchedUnlessAllowed`.

**Ste100MarkCore-Linting-ConfigurationErrors**: A missing configuration file, malformed YAML, a missing
dictionary file, a glossary conflict, an invalid profile glob, and an undefined environment variable in a
glossary path each raise `LintConfigurationException` when the linter is created, with the file where it is
known, which is the file that is missing or the file with the position of a YAML parse error. An invalid
profile glob in a configuration that is built in code is reported at creation, and not on the first use. A
YAML text that is malformed names its source and carries the line and the column. The unit tests of the
loaders check the same type for each problem of a configuration, a dictionary, and a glossary. This scenario
is tested by `Linter_Creation_ConfigurationProblems_ThrowLintConfigurationException`,
`Linter_Constructor_InvalidProfileGlobBuiltInCode_ThrowsAtCreation`,
`LintConfig_FromYaml_MalformedText_ThrowsWithSourceNameAndPosition`,
`Load_NonExistentPath_ThrowsLintConfigurationException`, `Load_MalformedYaml_ThrowsLintConfigurationException`,
`Load_MissingProjectDictionaryFile_ThrowsLintConfigurationException`,
`Load_GlossaryModeInvalid_ThrowsLintConfigurationException`, and
`Load_MalformedGlob_ThrowsLintConfigurationException`.

**Ste100MarkCore-Linting-ThreadSafeReuse**: A linter does not change after it is created. Editing the
configuration object after the linter was created does not change the findings of the linter, and the
options of a linter are its own copy. One linter that is shared by many threads gives, for the same
documents, exactly the results of a sequential run, for strings and for files. The tests check behavior
only and do not time the calls. This scenario is tested by
`Linter_Constructor_ConfigurationEditedAfterwards_DoesNotAffectLinter`,
`Linter_Options_ReflectsEffectiveOptionsAndIsNotTheCallersInstance`,
`Linter_Lint_SharedAcrossThreads_GivesSameResultsAsSequentialRun`, and
`Linter_LintFiles_SharedAcrossThreads_GivesSameResultsAsSequentialRun`.

**Ste100MarkCore-YamlLoader-Tree**: The `YamlLoader` unit reads the first document of a text into a tree. An empty
text and a comment-only text have no root, a marker with no content is an empty plain scalar that reads as null, and
a null text is refused. A mapping keeps its pairs in order, with the raw text of each scalar and its start position,
and the position is turned into a one-based line and column in one place. The same key in two different mappings is
not a repeated key, and an alias shares the node of its anchor. An alias with no anchor before it, and an alias
inside the collection it names, fail when a reader uses them, and are no error in a key that nothing reads. An
unknown key of the configuration is ignored. This scenario is tested by `Load_EmptyText_HasNoRootAndNoFailure`,
`Load_CommentOnlyText_HasNoRoot`, `Load_MarkerOnly_IsEmptyPlainScalarThatReadsAsNull`,
`Load_NullText_ThrowsArgumentNullException`, `Load_Mapping_KeepsPairsInOrderWithMarks`,
`PositionOf_ZeroBasedMark_GivesOneBasedLineAndColumn`, `Load_AnchorAndAlias_ShareTheAnchoredNode`,
`Load_AliasWithoutAnchor_FailsWhenAReaderUsesIt`, `Load_AliasWithoutAnchorInIgnoredKey_IsNotAnError`,
`Load_AliasInsideItsOwnCollection_FailsWhenAReaderUsesIt`, `Load_SameKeyInDifferentMappings_IsNotRepeated`, and
`LintConfig_FromYaml_UnknownKey_IsIgnored`.

**Ste100MarkCore-YamlLoader-StrictYaml**: The text is read as strict YAML 1.2 with the Core schema, and each of these is
a failure with the position of the problem. A second document fails where it starts
(`The YAML text holds more than one document`), whatever it holds, and a single document with or without its start and
end markers loads. A key that a mapping holds twice fails at the second occurrence with `Duplicate key`, whatever the
style of the keys, in a block or a flow mapping, and through an alias. A key that is a sequence or a mapping fails with
`Expected a scalar key but found a sequence` at the key, even inside a value that nothing reads, because two equal
collection keys could not be compared. A plain `<<` key fails with `The merge key '<<' is not supported`, with or
without an alias, and is not silently ignored as an unknown key; a quoted or tagged `<<` is an ordinary text key. A tag
outside the Core schema (`!foo`, `!!timestamp`, `!!binary`, `!!set`, `!!merge`, `!`) fails with
`Encountered an unresolved tag`, and a Core tag on a value that is not of that type (`!!int abc`, `!!int 1_000`,
`!!bool yes`, `!!null x`, `!!seq` on a mapping, and so on) fails with `The tag ... does not match the value`, on a
scalar, a sequence, a mapping, or a key, whether or not a reader would use the value. A Core tag on a value that fits is
accepted and the text is kept as written, so a tag never converts a value. The failure comes in the order of the text,
so a value that cannot be bound and that comes before it is reported first. The same failures, with the file and the
position, are raised for a configuration, a dictionary file, and a glossary file. This scenario is tested by
`Load_RepeatedKey_IsAFailureAtTheSecondOccurrence`, `Read_RepeatedKey_IsRaisedAsAYamlFailure`,
`Load_CollectionKey_IsAFailureAtTheKey`, `Read_CollectionKey_IsRaisedAsAYamlFailure`,
`Load_MergeKey_IsAFailureAtTheKey`, `Read_MergeKey_IsNotSilentlyIgnored`,
`Load_QuotedOrTaggedMergeText_IsAnOrdinaryKey`, `Load_SecondDocument_FailsWhereItStarts`, `Load_SingleDocument_Loads`,
`Load_TagOutsideCoreSchema_FailsAtTheNode`, `Load_CoreTagNotMatchingValue_FailsAtTheValue`,
`Load_CoreTagMatchingValue_Loads`, `Load_CoreTag_KeepsTheTextAsWritten`, `Read_RefusedTag_IsRaisedAsAYamlFailure`,
`Read_RefusedTag_StopsTheReading`, `Read_BadValueBeforeRefusedTag_RaisesTheBadValueFirst`,
`LintConfig_FromYaml_RepeatedKey_ThrowsWithPosition`, `LintConfig_FromYaml_MergeKey_ThrowsWithPosition`,
`LintConfig_FromYaml_BadTag_ThrowsWithPosition`, `LintConfig_FromYaml_MatchingCoreTags_AreAccepted`,
`Load_GlossaryFileNotStrictYaml12_ThrowsWithPosition`, and
`Load_ProjectDictionaryFileNotStrictYaml12_ThrowsWithPosition`.

**Ste100MarkCore-YamlLoader-Binding**: The binders apply the YAML 1.2 Core schema. A plain empty, tilde, or null scalar
is null, a quoted scalar is not, and a scalar that is tagged as text is text. A flag is a plain `true`, `True`, `TRUE`,
`false`, `False`, or `FALSE`, and `yes`, `no`, `on`, `off`, `y`, `n`, `tRuE`, a quoted or padded flag, and a flag tagged
as text fail at the position of the value, in a configuration and for the `visible` flag of a glossary term, inline and
in a glossary file. A number is a plain decimal integer with an optional sign (a leading zero is decimal), and `1_000`,
`0x14`, `0o17`, `0b101`, `1:30`, a quoted or padded number, a number tagged as text, and a number that does not fit in
32 bits fail at the position of the value. The name of an enumeration member is read without regard to case, and `off`
is the name `off` (`passive-voice: off` and `ing-form: off`, plain or quoted, in the rules and in a profile). A null or
a mapping where a flag, a number, or a name belongs gives the default. A text keeps the text of every scalar, and a key
that is a null spelling keeps its text, so a dictionary or glossary term such as `yes`, `no`, `on`, or `off` is a plain
text key. A value of no known type keeps its scalars as text whatever its tag, and a mapping may be tagged as a map.
This scenario is tested by `IsNull_NullSpellings_AreNull`, `IsNull_QuotedOrOtherSpelling_IsNotNull`,
`IsNull_TaggedNullSpelling_HonorsTheTag`, `ReadBool_CoreSpelling_GivesTheFlag`,
`ReadBool_NotACoreSpelling_FailsAtTheValue`, `LintConfig_FromYaml_Yaml11Flag_IsRefusedWithPosition`,
`ReadValueTypes_NullOrMapping_GiveTheDefault`, `ReadInt_DecimalSpelling_GivesTheNumber`,
`ReadInt_NotADecimalNumber_FailsAtTheValue`, `ReadInt_NotAWholeNumber_FailsAtTheValue`,
`LintConfig_FromYaml_NonDecimalNumber_IsRefusedWithPosition`, `ReadIntOrNull_NullAndNumber_GiveNullAndNumber`,
`ReadEnum_Name_GivesTheMember`, `ReadEnum_UnknownName_FailsAtTheValue`, `LintConfig_FromYaml_OffSeverity_IsTheNameOff`,
`ReadString_ScalarsOfEveryStyle_KeepTheirText`, `ReadString_SequenceOrMapping_FailsAtTheValue`,
`ReadObject_UnknownKeys_AreIgnored`, `ReadMap_NullSpellingKey_KeepsItsText`,
`ReadStringList_NullItem_StaysNullAndScalarFails`, `ReadObjectValue_NoKnownType_KeepsScalarsAsText`,
`ReadObjectValue_TaggedScalars_KeepTheirText`, `Read_MapTag_IsAccepted`,
`LintConfig_FromYaml_CoreScalarSpellings_AreAccepted`, `Load_VisibleFlag_IsACoreBoolean`,
`Load_VisibleFlagInGlossaryFile_IsACoreBoolean`, `Load_TermsThatAreYaml11FlagWords_ArePlainTextKeys`, and
`Load_ProjectDictionaryFileWithFlagWordKeys_ReadsThemAsWords`.

**Ste100MarkCore-YamlLoader-Limits**: A text nested to 64 levels loads, and a text nested one hundred thousand levels
deep is a failure with a position and does not end the process. A text whose aliases expand to millions of nodes is a
failure at the alias that crosses 100,000 nodes, and a text with a few small aliases loads. The same limits apply to a
configuration that is loaded through `LintConfig`. This scenario is tested by `Load_NestingOfSixtyFourLevels_Loads`,
`Load_NestingBeyondSixtyFourLevels_FailsWithPosition`, `Load_AliasExpansionBeyondTheLimit_FailsWithPosition`,
`Load_AliasExpansionWithinTheLimit_Loads`, `LintConfig_FromYaml_TooDeeplyNested_ThrowsWithPosition`, and
`LintConfig_FromYaml_AliasBomb_ThrowsWithPosition`.

**Ste100MarkCore-YamlLoader-Failures**: A second document is a failure at the start of the second document, after the
first document is read, and a value of the first document that cannot be bound is reported before it. A syntax error
carries its position, a value that cannot be bound and that comes before a syntax error is reported before it, and a
syntax error inside a list is raised after the items before it are bound. A failure is described by its reason and its
one-based line and column, and another exception by its message. A configuration with a syntax error gives a message
that ends with the line and the column that the exception carries. This scenario is tested by
`Load_SecondDocument_IsAFailureAtTheSecondDocument`, `Read_BadValueBeforeSecondDocument_RaisesTheBadValueFirst`,
`Load_SyntaxError_FailureCarriesPosition`, `Read_BadValueBeforeSyntaxError_RaisesTheBadValueFirst`,
`Read_SyntaxErrorInsideList_RaisedAfterTheItemsBeforeIt`, `Describe_YamlException_GivesReasonAndOneBasedPosition`,
`Describe_OtherException_GivesTheMessage`, `LintConfig_FromYaml_SecondDocument_ThrowsWithPosition`,
`LintConfig_FromYaml_SyntaxError_MessageHasReasonAndOneBasedPosition`, and
`LintConfig_FromYaml_BadValueBeforeSyntaxError_ReportsTheBadValue`.
