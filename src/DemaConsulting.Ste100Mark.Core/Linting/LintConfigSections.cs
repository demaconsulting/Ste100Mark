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

using DemaConsulting.FileScope;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Identifies the writing style a Markdown file (or a glob-matched group of files) is checked
///     against, since ASD-STE100 applies different sentence word-count limits to procedural and
///     descriptive writing.
/// </summary>
/// <remarks>
///     In a YAML configuration the values are written as <c>Procedure</c> and <c>Descriptive</c>
///     under <c>default-mode</c> or a profile's <c>mode</c> key.
/// </remarks>
public enum LintMode
{
    /// <summary>
    ///     Step-by-step instructional writing (Rule 4.1: 20-word sentence limit).
    /// </summary>
    Procedure,

    /// <summary>
    ///     Narrative/explanatory writing (Rule 4.1: 25-word sentence limit).
    /// </summary>
    Descriptive
}

/// <summary>
///     Mechanical and advisory rule tuning knobs, the in-code form of the <c>rules:</c> section of
///     <c>.ste100mark.yaml</c>.
/// </summary>
/// <remarks>
///     Defaults are the 20/25-word official sentence limits, no semicolons, no contractions, a
///     6-sentence advisory paragraph cap, and <see cref="Severity.Warn"/> for the advisory
///     passive-voice, complex-verb, and <c>-ing</c> form heuristics. The mechanical rules (word
///     limit, semicolons, contractions) are official STE100 rules and always report as errors;
///     only the advisory checks have a configurable severity. Instances are plain mutable data:
///     not thread-safe while being edited, but a <see cref="Linter"/> copies the values it is
///     given, so later edits never affect an existing linter.
/// </remarks>
public sealed class RulesConfig
{
    /// <summary>
    ///     Gets or sets the maximum words per sentence in <see cref="LintMode.Procedure"/> mode
    ///     (Rule 4.1). Default 20. YAML key: <c>max-words-procedure</c>.
    /// </summary>
    public int MaxWordsProcedure { get; set; } = 20;

    /// <summary>
    ///     Gets or sets the maximum words per sentence in <see cref="LintMode.Descriptive"/> mode
    ///     (Rule 4.1). Default 25. YAML key: <c>max-words-descriptive</c>.
    /// </summary>
    public int MaxWordsDescriptive { get; set; } = 25;

    /// <summary>
    ///     Gets or sets a value indicating whether the official semicolon ban (Rule 8.1) is
    ///     disabled. Default <see langword="false"/>. YAML key: <c>allow-semicolons</c>.
    /// </summary>
    public bool AllowSemicolons { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the official contraction ban (Rule 4.2) is
    ///     disabled. Default <see langword="false"/>. YAML key: <c>allow-contractions</c>.
    /// </summary>
    public bool AllowContractions { get; set; }

    /// <summary>
    ///     Gets or sets the advisory maximum number of sentences per paragraph. A value of 0
    ///     disables the check. Default 6. This is not an official STE100 rule. YAML key:
    ///     <c>max-sentences-paragraph</c>.
    /// </summary>
    public int MaxSentencesParagraph { get; set; } = 6;

    /// <summary>
    ///     Gets or sets the severity of the advisory passive-voice heuristic. Default
    ///     <see cref="Severity.Warn"/>. A best-effort heuristic that can produce false positives
    ///     and negatives. YAML key: <c>passive-voice</c>.
    /// </summary>
    public Severity PassiveVoice { get; set; } = Severity.Warn;

    /// <summary>
    ///     Gets or sets the severity of the advisory complex-verb heuristic (perfect and
    ///     modal-perfect tense detection). Default <see cref="Severity.Warn"/>. A best-effort
    ///     heuristic that can produce false positives and negatives. YAML key:
    ///     <c>complex-verb</c>.
    /// </summary>
    public Severity ComplexVerb { get; set; } = Severity.Warn;

    /// <summary>
    ///     Gets or sets the severity of the advisory <c>-ing</c> form heuristic. Default
    ///     <see cref="Severity.Warn"/>. A best-effort heuristic that can produce false positives
    ///     and negatives. YAML key: <c>ing-form</c>.
    /// </summary>
    public Severity IngForm { get; set; } = Severity.Warn;

    /// <summary>
    ///     Returns a copy of this configuration with every non-null field of
    ///     <paramref name="overrideValues"/> applied on top, used to layer a matching
    ///     <see cref="Profile"/>'s <c>rules</c> deltas over the global defaults.
    /// </summary>
    /// <param name="overrideValues">Partial rule overrides from a matching profile, or <see langword="null"/>.</param>
    /// <returns>This instance when there is nothing to apply; otherwise a new instance with the overrides layered on top.</returns>
    internal RulesConfig WithOverrides(RulesOverride? overrideValues)
    {
        if (overrideValues is null)
        {
            return this;
        }

        return new RulesConfig
        {
            MaxWordsProcedure = overrideValues.MaxWordsProcedure ?? MaxWordsProcedure,
            MaxWordsDescriptive = overrideValues.MaxWordsDescriptive ?? MaxWordsDescriptive,
            AllowSemicolons = overrideValues.AllowSemicolons ?? AllowSemicolons,
            AllowContractions = overrideValues.AllowContractions ?? AllowContractions,
            MaxSentencesParagraph = overrideValues.MaxSentencesParagraph ?? MaxSentencesParagraph,
            PassiveVoice = overrideValues.PassiveVoice ?? PassiveVoice,
            ComplexVerb = overrideValues.ComplexVerb ?? ComplexVerb,
            IngForm = overrideValues.IngForm ?? IngForm
        };
    }

    /// <summary>
    ///     Copies every value of <paramref name="source"/> into this instance.
    /// </summary>
    /// <param name="source">The instance to copy from.</param>
    internal void CopyFrom(RulesConfig source)
    {
        MaxWordsProcedure = source.MaxWordsProcedure;
        MaxWordsDescriptive = source.MaxWordsDescriptive;
        AllowSemicolons = source.AllowSemicolons;
        AllowContractions = source.AllowContractions;
        MaxSentencesParagraph = source.MaxSentencesParagraph;
        PassiveVoice = source.PassiveVoice;
        ComplexVerb = source.ComplexVerb;
        IngForm = source.IngForm;
    }
}

/// <summary>
///     Partial rule tuning deltas of a <see cref="Profile"/>: every property is nullable so a
///     profile only states the knobs it changes.
/// </summary>
/// <remarks>
///     A property that stays <see langword="null"/> falls through to the global
///     <see cref="LintConfig.Rules"/> value (or to an earlier matching profile). Instances are
///     plain mutable data and not thread-safe while being edited.
/// </remarks>
public sealed class RulesOverride
{
    /// <summary>Gets or sets the override of <see cref="RulesConfig.MaxWordsProcedure"/> for matching files, when set.</summary>
    public int? MaxWordsProcedure { get; set; }

    /// <summary>Gets or sets the override of <see cref="RulesConfig.MaxWordsDescriptive"/> for matching files, when set.</summary>
    public int? MaxWordsDescriptive { get; set; }

    /// <summary>Gets or sets the override of <see cref="RulesConfig.AllowSemicolons"/> for matching files, when set.</summary>
    public bool? AllowSemicolons { get; set; }

    /// <summary>Gets or sets the override of <see cref="RulesConfig.AllowContractions"/> for matching files, when set.</summary>
    public bool? AllowContractions { get; set; }

    /// <summary>Gets or sets the override of <see cref="RulesConfig.MaxSentencesParagraph"/> for matching files, when set.</summary>
    public int? MaxSentencesParagraph { get; set; }

    /// <summary>Gets or sets the override of <see cref="RulesConfig.PassiveVoice"/> for matching files, when set.</summary>
    public Severity? PassiveVoice { get; set; }

    /// <summary>Gets or sets the override of <see cref="RulesConfig.ComplexVerb"/> for matching files, when set.</summary>
    public Severity? ComplexVerb { get; set; }

    /// <summary>Gets or sets the override of <see cref="RulesConfig.IngForm"/> for matching files, when set.</summary>
    public Severity? IngForm { get; set; }

    /// <summary>
    ///     Creates an independent copy of this instance.
    /// </summary>
    /// <returns>The copy.</returns>
    internal RulesOverride Clone() => (RulesOverride)MemberwiseClone();
}

/// <summary>
///     Partial dictionary deltas of a <see cref="Profile"/>, the in-code form of a profile's
///     <c>dictionary:</c> section.
/// </summary>
/// <remarks>
///     Unlike <see cref="DictionaryConfig"/>, a profile cannot supply a dictionary file, inline
///     disallow entries, or the embedded-dictionary switch (those stay global so the merged
///     term-to-sense mapping is the same everywhere). It can only add allowances for the files it
///     matches, for example to permit "shall" in a requirements folder. Instances are plain
///     mutable data and not thread-safe while being edited.
/// </remarks>
public sealed class DictionaryOverride
{
    /// <summary>
    ///     Gets or sets the additional terms to allow (not report) for files matching the profile,
    ///     unioned with <see cref="DictionaryConfig.Allow"/>. A <see langword="null"/> value is
    ///     treated as empty.
    /// </summary>
    public IList<string> Allow { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets the additional terms to ignore for files matching the profile, unioned with
    ///     <see cref="DictionaryConfig.Ignore"/>; applied exactly like <see cref="Allow"/>. A
    ///     <see langword="null"/> value is treated as empty.
    /// </summary>
    public IList<string> Ignore { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets the additional phrase-scoped allowances for files matching the profile,
    ///     unioned with <see cref="DictionaryConfig.AllowInPhrase"/>. A <see langword="null"/> value
    ///     is treated as empty.
    /// </summary>
    public IList<string> AllowInPhrase { get; set; } = new List<string>();

    /// <summary>
    ///     Creates an independent copy of this instance.
    /// </summary>
    /// <returns>The copy.</returns>
    internal DictionaryOverride Clone() =>
        new()
        {
            Allow = [.. Allow ?? []],
            Ignore = [.. Ignore ?? []],
            AllowInPhrase = [.. AllowInPhrase ?? []]
        };
}

/// <summary>
///     Maps a glob pattern to a <see cref="LintMode"/> and/or a set of rule and dictionary deltas
///     for the files that match it, overriding <see cref="LintConfig.DefaultMode"/>,
///     <see cref="LintConfig.Rules"/>, and <see cref="LintConfig.Dictionary"/> for those files.
/// </summary>
/// <remarks>
///     A profile lets a project vary linting by document type or location without duplicating the
///     whole configuration, for example a shorter sentence limit for procedures, or a requirements
///     folder that legitimately uses "shall". <see cref="Mode"/> is resolved by
///     first-declared-match-wins, while <see cref="Rules"/> and <see cref="Dictionary"/> deltas
///     from every matching profile are layered together, so a file can take its mode from one
///     profile and a dictionary allowance from another. The glob is matched against the file's
///     path relative to the base directory of the lint run, written with forward slashes.
///     Instances are plain mutable data and not thread-safe while being edited.
/// </remarks>
public sealed class Profile
{
    /// <summary>
    ///     Compiled form of <see cref="Glob"/>, kept with the text it was compiled from so that a
    ///     changed <see cref="Glob"/> is compiled again.
    /// </summary>
    private CompiledGlob? _compiled;

    /// <summary>
    ///     Gets or sets the glob pattern that selects the files this profile applies to, for
    ///     example <c>docs/user_guide/procedures/**/*.md</c>.
    /// </summary>
    /// <remarks>
    ///     The glob is one relative pattern written with forward slashes. <c>*</c>, <c>**</c>,
    ///     <c>?</c>, and <c>[...]</c> classes are wildcards; names are compared ignoring case;
    ///     dot files are matched like any other. A trailing <c>/</c> does not select the files
    ///     below a folder (write <c>docs/**</c>). Absolute, drive-relative, and root-relative forms
    ///     are not allowed. An empty or invalid glob raises a
    ///     <see cref="LintConfigurationException"/> when the configuration is loaded from YAML or
    ///     when a <see cref="Linter"/> is created from it.
    /// </remarks>
    public string Glob { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the mode applied to files matching <see cref="Glob"/>, or
    ///     <see langword="null"/> to leave the mode to the default mode or another matching profile.
    /// </summary>
    public LintMode? Mode { get; set; }

    /// <summary>
    ///     Gets or sets the partial rule deltas applied on top of <see cref="LintConfig.Rules"/>
    ///     for files matching <see cref="Glob"/>, or <see langword="null"/> for no rule changes.
    /// </summary>
    public RulesOverride? Rules { get; set; }

    /// <summary>
    ///     Gets or sets the additional dictionary allowances applied for files matching
    ///     <see cref="Glob"/>, or <see langword="null"/> for no dictionary changes.
    /// </summary>
    public DictionaryOverride? Dictionary { get; set; }

    /// <summary>
    ///     Immutable pairing of glob text and its compiled pattern; swapped in with a single
    ///     reference write so a shared configuration never exposes a half-written cache entry.
    /// </summary>
    /// <param name="Text">Glob text that was compiled.</param>
    /// <param name="Pattern">Compiled pattern.</param>
    private sealed record CompiledGlob(string Text, GlobPattern Pattern);

    /// <summary>
    ///     Tests whether <paramref name="relativeFilePath"/> matches <see cref="Glob"/>. The
    ///     comparison uses the path text only and reads no file system.
    /// </summary>
    /// <param name="relativeFilePath">File path to test, relative to the base directory of the run.</param>
    /// <returns><see langword="true"/> if the glob matches.</returns>
    /// <exception cref="LintConfigurationException"><see cref="Glob"/> is empty, rooted, or malformed.</exception>
    internal bool Matches(string relativeFilePath) => Compile().IsMatch(relativeFilePath);

    /// <summary>
    ///     Compiles <see cref="Glob"/> once and returns the cached result on later calls.
    /// </summary>
    /// <returns>The compiled glob pattern.</returns>
    /// <exception cref="LintConfigurationException"><see cref="Glob"/> is empty, rooted, or malformed.</exception>
    internal GlobPattern Compile()
    {
        var glob = Glob;
        if (_compiled is { } cached && string.Equals(cached.Text, glob, StringComparison.Ordinal))
        {
            return cached.Pattern;
        }

        if (string.IsNullOrWhiteSpace(glob))
        {
            throw new LintConfigurationException(
                "The profile glob is missing or empty. Set 'glob' to a relative glob pattern.");
        }

        try
        {
            if (FsPath.Classify(glob) != PathForm.Relative)
            {
                throw new LintConfigurationException(
                    $"The profile glob '{glob}' is not a relative path. Write it relative to the working directory.");
            }

            var pattern = GlobPattern.Parse(glob);
            _compiled = new CompiledGlob(glob, pattern);
            return pattern;
        }
        catch (PathException ex)
        {
            throw new LintConfigurationException($"The profile glob '{glob}' is not valid: {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Creates an independent, already compiled copy of this profile.
    /// </summary>
    /// <returns>The copy.</returns>
    /// <exception cref="LintConfigurationException"><see cref="Glob"/> is empty, rooted, or malformed.</exception>
    internal Profile Snapshot()
    {
        var copy = new Profile
        {
            Glob = Glob,
            Mode = Mode,
            Rules = Rules is null ? null : Rules.Clone(),
            Dictionary = Dictionary is null ? null : Dictionary.Clone()
        };
        copy.Compile();
        return copy;
    }
}

/// <summary>
///     How strictly glossary entries decide a term's part of speech
///     (YAML key <c>dictionary.glossary-mode</c>).
/// </summary>
public enum GlossaryModeSetting
{
    /// <summary>The glossary tag is forced; the tagger cannot disagree. Recommended for curated files.</summary>
    Hard,

    /// <summary>The glossary tag is a boost; the tagger may disagree when it is clearly sure.</summary>
    Soft
}

/// <summary>
///     The parts of speech a glossary term may take (the YAML <c>pos</c> values of a glossary entry).
/// </summary>
public enum GlossaryPartOfSpeech
{
    /// <summary>A common noun (YAML <c>noun</c>); the default when a term states no part of speech.</summary>
    Noun,

    /// <summary>A verb (YAML <c>verb</c>).</summary>
    Verb,

    /// <summary>An adjective (YAML <c>adjective</c>).</summary>
    Adjective,

    /// <summary>An adverb (YAML <c>adverb</c>).</summary>
    Adverb,

    /// <summary>A proper noun (YAML <c>proper-noun</c>).</summary>
    ProperNoun
}

/// <summary>
///     One approved project term of the inline glossary, the in-code form of a glossary entry
///     (<c>term: "definition"</c> or <c>term: {definition, pos, variants, visible}</c>).
/// </summary>
/// <remarks>
///     The term itself is the key of <see cref="DictionaryConfig.Glossary"/>. An approved term (and
///     each variant) is never reported by the dictionary check and steers the part-of-speech
///     tagger. A term and its variants may not also be a dictionary entry or a deprecated term;
///     such conflicts raise a <see cref="LintConfigurationException"/> when a <see cref="Linter"/>
///     is created. Instances are plain mutable data and not thread-safe while being edited.
/// </remarks>
public sealed class GlossaryEntry
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="GlossaryEntry"/> class with no definition;
    ///     set <see cref="Definition"/> before creating a <see cref="Linter"/>.
    /// </summary>
    public GlossaryEntry()
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="GlossaryEntry"/> class with a definition.
    /// </summary>
    /// <param name="definition">The required, non-empty definition of the term.</param>
    public GlossaryEntry(string definition)
    {
        Definition = definition;
    }

    /// <summary>
    ///     Gets or sets the definition of the term. Required and must not be empty or white space
    ///     when a <see cref="Linter"/> is created.
    /// </summary>
    public string Definition { get; set; } = string.Empty;

    /// <summary>
    ///     Gets the parts of speech the head word of the term may take. When empty (the default)
    ///     the term is a <see cref="GlossaryPartOfSpeech.Noun"/>. Never <see langword="null"/>.
    /// </summary>
    public IList<GlossaryPartOfSpeech> PartsOfSpeech { get; } = new List<GlossaryPartOfSpeech>();

    /// <summary>
    ///     Gets the variant spellings of the whole term (for example a plural). Never
    ///     <see langword="null"/>.
    /// </summary>
    public IList<string> Variants { get; } = new List<string>();

    /// <summary>
    ///     Gets or sets a value indicating whether the entry is visible in a published glossary.
    ///     Default <see langword="true"/>. Ste100Mark reads invisible entries exactly like visible
    ///     ones; the flag only matters to tools that publish the glossary.
    /// </summary>
    public bool Visible { get; set; } = true;

    /// <summary>
    ///     Creates an independent copy of this entry.
    /// </summary>
    /// <returns>The copy.</returns>
    internal GlossaryEntry Snapshot()
    {
        var copy = new GlossaryEntry(Definition) { Visible = Visible };
        foreach (var pos in PartsOfSpeech)
        {
            copy.PartsOfSpeech.Add(pos);
        }

        foreach (var variant in Variants)
        {
            copy.Variants.Add(variant);
        }

        return copy;
    }
}

/// <summary>
///     Dictionary and vocabulary configuration, the in-code form of the <c>dictionary:</c> section
///     of <c>.ste100mark.yaml</c>.
/// </summary>
/// <remarks>
///     <para>
///     The effective dictionary is merged in this order, later sources overriding earlier ones by
///     term (case-insensitively): the embedded default dictionary (unless
///     <see cref="UseEmbedded"/> is <see langword="false"/>), the project dictionary
///     <see cref="File"/>, the inline <see cref="Disallow"/> entries, and the deprecated terms from
///     <see cref="DeprecatedFiles"/>. Finally every <see cref="Allow"/> and <see cref="Ignore"/>
///     term is removed. The embedded default dictionary is a small illustrative example, not the
///     licensed ASD-STE100 dictionary; projects that need full compliance supply their own through
///     <see cref="File"/>.
///     </para>
///     <para>
///     Relative paths in <see cref="File"/>, <see cref="GlossaryFiles"/>, and
///     <see cref="DeprecatedFiles"/> resolve against <see cref="LinterOptions.ConfigDirectory"/>
///     (the folder of the configuration file when it is loaded with
///     <see cref="Linter.FromConfigFile"/>). Instances are plain mutable data and not thread-safe
///     while being edited; a <see cref="Linter"/> copies the values it is given.
///     </para>
/// </remarks>
public sealed class DictionaryConfig
{
    /// <summary>
    ///     Gets or sets a value indicating whether the dictionary check (<c>STE100-DICT</c>) runs.
    ///     Default <see langword="true"/>. When <see langword="false"/> no dictionary, glossary, or
    ///     deprecated-terms file is loaded or evaluated, so only the structural checks run. YAML
    ///     key: <c>enabled</c>.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     Gets or sets the path (relative to the configuration directory, or absolute) of a
    ///     project dictionary file in the same YAML schema as the embedded dictionary, or
    ///     <see langword="null"/> for none. Entries override embedded entries of the same term.
    ///     YAML key: <c>file</c>.
    /// </summary>
    public string? File { get; set; }

    /// <summary>
    ///     Gets or sets the inline disallowed terms and their part-of-speech tagged senses, merged
    ///     over both the embedded and the project dictionary (a full per-term replacement). A
    ///     <see langword="null"/> value is treated as empty. YAML key: <c>disallow</c>.
    /// </summary>
    public IDictionary<string, List<DictionarySense>> Disallow { get; set; } =
        new Dictionary<string, List<DictionarySense>>();

    /// <summary>
    ///     Gets or sets the terms to remove from the merged disallow list, whichever source supplied
    ///     them. A <see langword="null"/> value is treated as empty. YAML key: <c>allow</c>.
    /// </summary>
    public IList<string> Allow { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets the terms to exclude from the dictionary check entirely (for example product
    ///     names); applied exactly like <see cref="Allow"/>. A <see langword="null"/> value is
    ///     treated as empty. YAML key: <c>ignore</c>.
    /// </summary>
    public IList<string> Ignore { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets the multi-word phrases (for example <c>"trail mix"</c>) inside which a
    ///     disallowed term is not reported, while the same term is still reported everywhere else.
    ///     Matching is case-insensitive and tolerant of extra white space. A <see langword="null"/>
    ///     value is treated as empty. YAML key: <c>allow-in-phrase</c>.
    /// </summary>
    public IList<string> AllowInPhrase { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets a value indicating whether the embedded illustrative dictionary is loaded.
    ///     Default <see langword="true"/>. YAML key: <c>use-embedded</c>.
    /// </summary>
    public bool UseEmbedded { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether a disallowed term is also matched in its
    ///     inflected forms (third-person, past, past participle, and <c>-ing</c> forms of a verb
    ///     sense; plural forms of a noun sense). Default <see langword="true"/>. Adjective, adverb,
    ///     and any-role senses are never inflected. YAML key: <c>match-word-forms</c>.
    /// </summary>
    public bool MatchWordForms { get; set; } = true;

    /// <summary>
    ///     Gets or sets the paths or glob patterns of project glossary YAML files of approved terms.
    ///     Relative patterns resolve against the configuration directory; absolute and UNC paths
    ///     are used as is; <c>${VAR}</c> references are expanded from the environment, and an
    ///     undefined variable raises a <see cref="LintConfigurationException"/>. A missing file or
    ///     a pattern that matches nothing is an error, never an empty glossary. A
    ///     <see langword="null"/> value is treated as empty. YAML key: <c>glossary-file</c> (one
    ///     path or a list).
    /// </summary>
    public IList<string> GlossaryFiles { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets the paths or glob patterns of deprecated-terms YAML files
    ///     (<c>term: {use: ..., where: ...}</c>), resolved exactly like
    ///     <see cref="GlossaryFiles"/>. A <see langword="null"/> value is treated as empty. YAML
    ///     key: <c>deprecated-file</c> (one path or a list).
    /// </summary>
    public IList<string> DeprecatedFiles { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets how strictly glossary entries decide the part of speech of their terms.
    ///     Default <see cref="GlossaryModeSetting.Hard"/>. YAML key: <c>glossary-mode</c>.
    /// </summary>
    public GlossaryModeSetting GlossaryMode { get; set; } = GlossaryModeSetting.Hard;

    /// <summary>
    ///     Gets or sets the inline glossary entries keyed by term. They follow the same conflict
    ///     rule as glossary files. A <see langword="null"/> value is treated as empty. YAML key:
    ///     <c>glossary</c>.
    /// </summary>
    public IDictionary<string, GlossaryEntry> Glossary { get; set; } =
        new Dictionary<string, GlossaryEntry>(StringComparer.Ordinal);

    /// <summary>
    ///     Gets or sets the first shape error found in the YAML glossary keys while the
    ///     configuration was loaded; it is raised only when the dictionary check is enabled, so a
    ///     disabled dictionary check never reads the glossary keys, as before.
    /// </summary>
    internal LintConfigurationException? DeferredError { get; set; }

    /// <summary>
    ///     Normalizes a scalar-or-sequence YAML value into a list of non-empty path strings.
    /// </summary>
    /// <param name="value">The bound value: <see langword="null"/>, a string, or a list of strings.</param>
    /// <param name="key">Configuration key name used in error messages.</param>
    /// <returns>The path patterns in declaration order; empty when <paramref name="value"/> is <see langword="null"/>.</returns>
    /// <exception cref="LintConfigurationException">Thrown when the value is neither a string nor a list of strings.</exception>
    internal static IReadOnlyList<string> NormalizePathList(object? value, string key)
    {
        switch (value)
        {
            case null:
                return [];
            case string single:
                return string.IsNullOrWhiteSpace(single) ? [] : [single];
            case IEnumerable<object?> list:
                var result = new List<string>();
                foreach (var item in list)
                {
                    if (item is not string text || string.IsNullOrWhiteSpace(text))
                    {
                        throw new LintConfigurationException(
                            $"Configuration key 'dictionary.{key}' must be a path or a list of paths.");
                    }

                    result.Add(text);
                }

                return result;
            default:
                throw new LintConfigurationException(
                    $"Configuration key 'dictionary.{key}' must be a path or a list of paths.");
        }
    }

    /// <summary>
    ///     Copies every value of <paramref name="source"/> into this instance, deep-copying every
    ///     collection; a <see langword="null"/> collection counts as empty.
    /// </summary>
    /// <param name="source">The instance to copy from.</param>
    internal void CopyFrom(DictionaryConfig source)
    {
        Enabled = source.Enabled;
        File = source.File;
        UseEmbedded = source.UseEmbedded;
        MatchWordForms = source.MatchWordForms;
        GlossaryMode = source.GlossaryMode;
        DeferredError = source.DeferredError;

        Disallow = new Dictionary<string, List<DictionarySense>>();
        foreach (var (term, senses) in source.Disallow ?? new Dictionary<string, List<DictionarySense>>())
        {
            Disallow[term] = (senses ?? [])
                .Select(s => s with { Alternatives = [.. s.Alternatives ?? []] })
                .ToList();
        }

        Allow = [.. source.Allow ?? []];
        Ignore = [.. source.Ignore ?? []];
        AllowInPhrase = [.. source.AllowInPhrase ?? []];
        GlossaryFiles = [.. source.GlossaryFiles ?? []];
        DeprecatedFiles = [.. source.DeprecatedFiles ?? []];

        Glossary = new Dictionary<string, GlossaryEntry>(StringComparer.Ordinal);
        foreach (var (term, entry) in source.Glossary ?? new Dictionary<string, GlossaryEntry>())
        {
            Glossary[term] = entry.Snapshot();
        }
    }
}
