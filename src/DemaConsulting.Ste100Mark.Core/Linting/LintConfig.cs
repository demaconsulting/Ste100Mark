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
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Identifies the writing style a Markdown file (or a glob-matched group of files) is checked
///     against, since ASD-STE100 applies different sentence word-count limits to procedural and
///     descriptive writing.
/// </summary>
internal enum LintMode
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
///     Mechanical and advisory rule tuning knobs bound from the <c>rules:</c> section of
///     <c>.ste100mark.yaml</c>.
/// </summary>
/// <remarks>
///     Defaults mirror the values requested for the feature: 20/25-word official sentence limits,
///     no semicolons, no contractions, a 6-sentence advisory paragraph cap, and a <c>warn</c>-level
///     passive-voice heuristic. Mechanical rule severities (word limit, semicolons, contractions)
///     are intentionally not configurable to <see cref="Severity.Off"/> or <see cref="Severity.Warn"/>
///     here because they are official STE100 rules, not advisory heuristics; only the advisory
///     checks (<see cref="PassiveVoice"/>, <see cref="ComplexVerb"/>, <see cref="IngForm"/>, and
///     the boolean gate on paragraph length) are tunable.
/// </remarks>
internal sealed class RulesConfig
{
    /// <summary>
    ///     Maximum words per sentence in <see cref="LintMode.Procedure"/> mode (Rule 4.1). Default 20.
    /// </summary>
    public int MaxWordsProcedure { get; set; } = 20;

    /// <summary>
    ///     Maximum words per sentence in <see cref="LintMode.Descriptive"/> mode (Rule 4.1). Default 25.
    /// </summary>
    public int MaxWordsDescriptive { get; set; } = 25;

    /// <summary>
    ///     When <see langword="true"/>, disables the official semicolon ban (Rule 8.1). Default
    ///     <see langword="false"/>.
    /// </summary>
    public bool AllowSemicolons { get; set; }

    /// <summary>
    ///     When <see langword="true"/>, disables the official contraction ban (Rule 4.2). Default
    ///     <see langword="false"/>.
    /// </summary>
    public bool AllowContractions { get; set; }

    /// <summary>
    ///     Advisory maximum number of sentences per paragraph. A value of 0 disables the check.
    ///     Default 6. This is not an official STE100 rule.
    /// </summary>
    public int MaxSentencesParagraph { get; set; } = 6;

    /// <summary>
    ///     Severity of the advisory passive-voice heuristic. Default <see cref="Severity.Warn"/>.
    ///     This is not an official STE100 rule; it is a best-effort regex heuristic that may
    ///     produce false positives and negatives.
    /// </summary>
    public Severity PassiveVoice { get; set; } = Severity.Warn;

    /// <summary>
    ///     Severity of the advisory complex-verb heuristic (perfect and modal-perfect tense
    ///     detection), bound to <c>rules.complex-verb</c>. Default <see cref="Severity.Warn"/>.
    ///     This is not an official STE100 rule; it is a best-effort regex heuristic that may
    ///     produce false positives and negatives.
    /// </summary>
    public Severity ComplexVerb { get; set; } = Severity.Warn;

    /// <summary>
    ///     Severity of the advisory <c>-ing</c> form heuristic, bound to <c>rules.ing-form</c>.
    ///     Default <see cref="Severity.Warn"/>. This is not an official STE100 rule; it is a
    ///     best-effort regex heuristic that may produce false positives and negatives.
    /// </summary>
    public Severity IngForm { get; set; } = Severity.Warn;

    /// <summary>
    ///     Returns a copy of this configuration with every non-null field of
    ///     <paramref name="overrideValues"/> applied on top, used to layer a matching
    ///     <see cref="Profile"/>'s <c>rules</c> deltas over the global defaults. Fields left
    ///     <see langword="null"/> in <paramref name="overrideValues"/> keep this instance's value.
    /// </summary>
    /// <param name="overrideValues">Partial rule overrides from a matching profile, or <see langword="null"/>.</param>
    /// <returns>A new <see cref="RulesConfig"/> with the overrides layered on top of this instance.</returns>
    public RulesConfig WithOverrides(RulesOverride? overrideValues)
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
}

/// <summary>
///     Partial rule tuning deltas bound from a <see cref="Profile"/>'s <c>rules:</c> section.
///     Every property is nullable so that a profile only needs to state the knobs it changes;
///     unset (<see langword="null"/>) properties fall through to the global
///     <see cref="LintConfig.Rules"/> value via <see cref="RulesConfig.WithOverrides"/>.
/// </summary>
internal sealed class RulesOverride
{
    /// <summary>Overrides <see cref="RulesConfig.MaxWordsProcedure"/> for matching files, when set.</summary>
    public int? MaxWordsProcedure { get; set; }

    /// <summary>Overrides <see cref="RulesConfig.MaxWordsDescriptive"/> for matching files, when set.</summary>
    public int? MaxWordsDescriptive { get; set; }

    /// <summary>Overrides <see cref="RulesConfig.AllowSemicolons"/> for matching files, when set.</summary>
    public bool? AllowSemicolons { get; set; }

    /// <summary>Overrides <see cref="RulesConfig.AllowContractions"/> for matching files, when set.</summary>
    public bool? AllowContractions { get; set; }

    /// <summary>Overrides <see cref="RulesConfig.MaxSentencesParagraph"/> for matching files, when set.</summary>
    public int? MaxSentencesParagraph { get; set; }

    /// <summary>Overrides <see cref="RulesConfig.PassiveVoice"/> for matching files, when set.</summary>
    public Severity? PassiveVoice { get; set; }

    /// <summary>Overrides <see cref="RulesConfig.ComplexVerb"/> for matching files, when set.</summary>
    public Severity? ComplexVerb { get; set; }

    /// <summary>Overrides <see cref="RulesConfig.IngForm"/> for matching files, when set.</summary>
    public Severity? IngForm { get; set; }
}

/// <summary>
///     Partial dictionary deltas bound from a <see cref="Profile"/>'s <c>dictionary:</c> section.
///     Unlike the top-level <see cref="DictionaryConfig"/>, a profile cannot supply a
///     <c>file</c>/<c>disallow</c>/<c>use-embedded</c> source (those remain global so that the
///     merged term-to-sense mapping is identical everywhere); it can only layer additional
///     <see cref="Allow"/>/<see cref="Ignore"/> terms on top of the global dictionary for files
///     it matches, for example to permit "shall" in requirements documents.
/// </summary>
internal sealed class DictionaryOverride
{
    /// <summary>
    ///     Additional terms to allow (not report) for files matching this profile, unioned with
    ///     the global <see cref="DictionaryConfig.Allow"/> list.
    /// </summary>
    public List<string>? Allow { get; set; }

    /// <summary>
    ///     Additional terms to ignore for files matching this profile, unioned with the global
    ///     <see cref="DictionaryConfig.Ignore"/> list. Applied identically to <see cref="Allow"/>.
    /// </summary>
    public List<string>? Ignore { get; set; }

    /// <summary>
    ///     Additional phrase-scoped allowances applied for files matching this profile, unioned
    ///     with the global <see cref="DictionaryConfig.AllowInPhrase"/> list.
    /// </summary>
    public List<string>? AllowInPhrase { get; set; }
}

/// <summary>
///     Maps a glob pattern to a <see cref="LintMode"/> and/or a set of rule/dictionary deltas that
///     files matching it should be checked against, overriding <see cref="LintConfig.DefaultMode"/>,
///     <see cref="LintConfig.Rules"/>, and <see cref="LintConfig.Dictionary"/> for those files.
/// </summary>
/// <remarks>
///     A profile lets a project vary linting behavior by document type or location without
///     duplicating the whole configuration - for example, procedural documents needing the
///     shorter Rule 4.1 sentence limit, or a requirements folder that legitimately uses the word
///     "shall" and would otherwise be flagged by a project's dictionary. <see cref="Mode"/> is
///     resolved by first-declared-match-wins (see <see cref="LintConfig.ResolveMode"/>), while
///     <see cref="Rules"/> and <see cref="Dictionary"/> deltas from every matching profile are
///     layered together (see <see cref="LintConfig.ResolveRules"/> and
///     <see cref="LintConfig.ResolveAllowedTerms"/>), so a file can pick up a mode from one
///     profile and a dictionary allowance from another.
/// </remarks>
internal sealed class Profile
{
    /// <summary>
    ///     Gets or sets the glob pattern identifying the files this profile applies to, for
    ///     example <c>docs/user_guide/procedures/**/*.md</c>.
    /// </summary>
    /// <remarks>
    ///     The glob is one relative pattern, written against the working directory with forward
    ///     slashes. <c>*</c>, <c>**</c>, <c>?</c>, and <c>[...]</c> classes are wildcards; names
    ///     are compared ignoring case; dot files are matched like any other. A trailing
    ///     <c>/</c> does not select the files below a folder (write <c>docs/**</c>). Absolute,
    ///     drive-relative, and root-relative forms are not allowed. The glob is validated when the
    ///     configuration is loaded.
    /// </remarks>
    public string Glob { get; set; } = string.Empty;

    /// <summary>
    ///     Compiled form of <see cref="Glob"/>, kept with the text it was compiled from so that a
    ///     changed <see cref="Glob"/> is compiled again.
    /// </summary>
    private CompiledGlob? _compiled;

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
    /// <param name="relativeFilePath">File path to test, relative to the working directory.</param>
    /// <returns><see langword="true"/> if the glob matches.</returns>
    /// <exception cref="InvalidOperationException"><see cref="Glob"/> is empty, rooted, or malformed.</exception>
    internal bool Matches(string relativeFilePath) => Compile().IsMatch(relativeFilePath);

    /// <summary>
    ///     Compiles <see cref="Glob"/> once and returns the cached result on later calls.
    /// </summary>
    /// <returns>The compiled glob pattern.</returns>
    /// <exception cref="InvalidOperationException"><see cref="Glob"/> is empty, rooted, or malformed.</exception>
    internal GlobPattern Compile()
    {
        var glob = Glob;
        if (_compiled is { } cached && string.Equals(cached.Text, glob, StringComparison.Ordinal))
        {
            return cached.Pattern;
        }

        if (string.IsNullOrWhiteSpace(glob))
        {
            throw new InvalidOperationException(
                "The profile glob is missing or empty. Set 'glob' to a relative glob pattern.");
        }

        try
        {
            if (FsPath.Classify(glob) != PathForm.Relative)
            {
                throw new InvalidOperationException(
                    $"The profile glob '{glob}' is not a relative path. Write it relative to the working directory.");
            }

            var pattern = GlobPattern.Parse(glob);
            _compiled = new CompiledGlob(glob, pattern);
            return pattern;
        }
        catch (PathException ex)
        {
            throw new InvalidOperationException($"The profile glob '{glob}' is not valid: {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     The mode to apply to files matching <see cref="Glob"/>, or <see langword="null"/> to
    ///     leave the mode resolution to the default mode or another matching profile.
    /// </summary>
    public LintMode? Mode { get; set; }

    /// <summary>
    ///     Partial rule tuning deltas applied on top of <see cref="LintConfig.Rules"/> for files
    ///     matching <see cref="Glob"/>, or <see langword="null"/> for no rule changes.
    /// </summary>
    public RulesOverride? Rules { get; set; }

    /// <summary>
    ///     Additional dictionary allow/ignore terms applied for files matching <see cref="Glob"/>,
    ///     or <see langword="null"/> for no dictionary changes.
    /// </summary>
    public DictionaryOverride? Dictionary { get; set; }
}

/// <summary>
///     Dictionary/vocabulary configuration bound from the <c>dictionary:</c> section of
///     <c>.ste100mark.yaml</c>.
/// </summary>
internal sealed class DictionaryConfig
{
    /// <summary>
    ///     When <see langword="false"/>, the entire dictionary/vocabulary check
    ///     (<c>STE100-DICT</c>) is skipped for every file: no embedded dictionary, project
    ///     <see cref="File"/>, or inline <see cref="Disallow"/> entries are loaded or evaluated.
    ///     Default <see langword="true"/>. Use this for projects that want only the structural/
    ///     mechanical STE100 checks (sentence length, semicolons, contractions, and the advisory
    ///     heuristics) enforced, without ASD-STE100 vocabulary restrictions. Unlike
    ///     <see cref="UseEmbedded"/> (which still checks a project-supplied dictionary), this
    ///     disables the check entirely.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     Path (relative to the configuration file's directory, or absolute) to a project-supplied
    ///     dictionary file in the same YAML schema as the embedded default dictionary. Entries in
    ///     this file override embedded entries with the same term. Projects that require true
    ///     ASD-STE100 Issue 9 compliance must supply their own licensed dictionary here — the
    ///     embedded default dictionary is only a small, originally-authored, illustrative example
    ///     (see <c>Linting/DefaultDictionary.yaml</c>).
    /// </summary>
    public string? File { get; set; }

    /// <summary>
    ///     Inline disallowed terms and their POS-tagged sense list(s)
    ///     (<c>term: [{pos: noun|verb|adjective|adverb|any, alternatives: [..], note: "..."}, ...]</c>),
    ///     merged over (and overriding by term, full sense-list replacement) both the embedded and
    ///     project dictionary files.
    /// </summary>
    public Dictionary<string, List<DictionarySenseYaml>>? Disallow { get; set; }

    /// <summary>
    ///     Terms to remove from the merged disallow list, even if present in the embedded
    ///     dictionary, the project dictionary file, or <see cref="Disallow"/>.
    /// </summary>
    public List<string>? Allow { get; set; }

    /// <summary>
    ///     Terms to exclude from the dictionary check entirely (for example, product names). Applied
    ///     identically to <see cref="Allow"/> during merge; kept as a separate list purely for
    ///     documentation clarity in the configuration file.
    /// </summary>
    public List<string>? Ignore { get; set; }

    /// <summary>
    ///     Multi-word phrases (for example <c>"trail mix"</c>) whose disallowed sub-terms (for
    ///     example <c>"mix"</c>) are suppressed only when the match falls entirely inside an
    ///     occurrence of one of these phrases, leaving the same term still flagged everywhere else
    ///     it appears. Unlike <see cref="Allow"/>/<see cref="Ignore"/>, which suppress a term
    ///     project-wide regardless of context, this expresses "this exact phrase is the approved
    ///     name of a thing" without also silently permitting the disallowed word on its own.
    ///     Matching is case-insensitive and whitespace-tolerant, identical to a multi-word
    ///     <see cref="Disallow"/> term.
    /// </summary>
    public List<string>? AllowInPhrase { get; set; }

    /// <summary>
    ///     When <see langword="false"/>, the embedded illustrative default dictionary is not loaded
    ///     and only <see cref="File"/> and <see cref="Disallow"/> entries are checked. Default
    ///     <see langword="true"/>. This flag is an addition beyond the schema in the original
    ///     feature request, added to satisfy the "embedded dictionary, unless disabled" requirement.
    /// </summary>
    public bool UseEmbedded { get; set; } = true;

    /// <summary>
    ///     When <see langword="true"/> (the default), a disallowed dictionary term is also matched
    ///     in its inflected forms: third-person, past, past participle and -ing forms of a verb
    ///     sense (and of the first word of a phrasal verb), and plural forms of a noun sense.
    ///     Adjective, adverb and any-role senses are never inflected. Each inflected match still
    ///     goes through part-of-speech resolution, and an allowed spelling or an explicit
    ///     dictionary entry for the inflected spelling takes precedence. When
    ///     <see langword="false"/>, only the exact term is matched. YAML key:
    ///     <c>match-word-forms</c>.
    /// </summary>
    public bool MatchWordForms { get; set; } = true;

    /// <summary>
    ///     Path, glob pattern, or list of them (bound as a scalar or a sequence, so held as
    ///     <see cref="object"/>) naming project glossary YAML files of approved terms. Relative
    ///     patterns resolve against the configuration file's directory; absolute and UNC paths are
    ///     used as-is; <c>${VAR}</c> references are expanded from the environment. Use
    ///     <see cref="NormalizePathList"/> to read it.
    /// </summary>
    public object? GlossaryFile { get; set; }

    /// <summary>
    ///     Path, glob pattern, or list of them naming deprecated-terms YAML files
    ///     (<c>term: {use: ..., where: ...}</c>). Resolved like <see cref="GlossaryFile"/>.
    /// </summary>
    public object? DeprecatedFile { get; set; }

    /// <summary>
    ///     How strictly glossary entries decide the part of speech of their terms.
    ///     Default <see cref="GlossaryModeSetting.Hard"/>.
    /// </summary>
    public GlossaryModeSetting GlossaryMode { get; set; } = GlossaryModeSetting.Hard;

    /// <summary>
    ///     Inline glossary entries (<c>term: "definition"</c> or <c>term: {definition, pos,
    ///     variants, visible}</c>), subject to the same conflict rule as glossary files. Values are
    ///     bound loosely (string or map) and validated by <see cref="LintGlossary"/>.
    /// </summary>
    public Dictionary<string, object?>? Glossary { get; set; }

    /// <summary>
    ///     Normalizes a scalar-or-sequence YAML value into a list of non-empty path strings.
    /// </summary>
    /// <param name="value">The bound value: <see langword="null"/>, a string, or a list of strings.</param>
    /// <param name="key">Configuration key name used in error messages.</param>
    /// <returns>The path patterns in declaration order; empty when <paramref name="value"/> is <see langword="null"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is neither a string nor a list of strings.</exception>
    public static IReadOnlyList<string> NormalizePathList(object? value, string key)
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
                        throw new InvalidOperationException(
                            $"Configuration key 'dictionary.{key}' must be a path or a list of paths.");
                    }

                    result.Add(text);
                }

                return result;
            default:
                throw new InvalidOperationException(
                    $"Configuration key 'dictionary.{key}' must be a path or a list of paths.");
        }
    }
}

/// <summary>
///     How strictly glossary entries decide a term's part of speech
///     (<c>dictionary.glossary-mode</c>).
/// </summary>
internal enum GlossaryModeSetting
{
    /// <summary>The glossary tag is forced; the tagger cannot disagree. Recommended for curated files.</summary>
    Hard,

    /// <summary>The glossary tag is a boost; the tagger may disagree when it is clearly sure.</summary>
    Soft
}

/// <summary>
///     Root configuration model bound from <c>.ste100mark.yaml</c> (or the file supplied via
///     <c>--config</c>), controlling which files are linted, the default writing mode, rule tuning,
///     and dictionary sources.
/// </summary>
internal sealed class LintConfig
{
    /// <summary>
    ///     Glob patterns identifying Markdown files to lint when no positional glob arguments are
    ///     supplied on the command line. Defaults to an empty list, which <see cref="Linter"/>
    ///     treats as <c>**/*.md</c>. Patterns are relative to the working directory (or absolute),
    ///     use <c>*</c>, <c>**</c>, <c>?</c>, and <c>[...]</c> wildcards, ignore case, and may
    ///     start with <c>!</c> to exclude files; the last matching entry wins.
    /// </summary>
    public List<string> Include { get; set; } = [];

    /// <summary>
    ///     Glob patterns identifying files to exclude from <see cref="Include"/> matches. Each entry
    ///     is applied after every <see cref="Include"/> entry, so an excluded file stays excluded.
    ///     An entry must not start with <c>!</c>.
    /// </summary>
    public List<string> Exclude { get; set; } = [];

    /// <summary>
    ///     Writing mode applied to files that do not match a <see cref="Profile.Mode"/> in
    ///     <see cref="Profiles"/>. Default <see cref="LintMode.Descriptive"/>.
    /// </summary>
    public LintMode DefaultMode { get; set; } = LintMode.Descriptive;

    /// <summary>
    ///     Glob-scoped profiles evaluated in declaration order. Each profile may set a
    ///     <see cref="Profile.Mode"/> (first matching profile with a non-null mode wins) and/or
    ///     <see cref="Profile.Rules"/>/<see cref="Profile.Dictionary"/> deltas (every matching
    ///     profile's deltas are layered together; see <see cref="ResolveMode"/>,
    ///     <see cref="ResolveRules"/>, and <see cref="ResolveAllowedTerms"/>).
    /// </summary>
    public List<Profile> Profiles { get; set; } = [];

    /// <summary>
    ///     Mechanical and advisory rule tuning. Defaults to <see cref="RulesConfig"/>'s own defaults
    ///     when not specified in the configuration file.
    /// </summary>
    public RulesConfig Rules { get; set; } = new();

    /// <summary>
    ///     Dictionary/vocabulary configuration, or <see langword="null"/> to use only the embedded
    ///     default dictionary with no project overrides.
    /// </summary>
    public DictionaryConfig? Dictionary { get; set; }

    /// <summary>
    ///     Loads and parses a lint configuration file, or returns an all-defaults configuration when
    ///     <paramref name="path"/> is <see langword="null"/> (no configuration file resolved).
    /// </summary>
    /// <remarks>
    ///     A <see langword="null"/> path represents "no configuration file was found" rather than an
    ///     error — the tool is usable with zero configuration, falling back to
    ///     <c>**/*.md</c> and all rule defaults. A non-null path that does not exist on disk is
    ///     always an error, whether it came from the default <c>.ste100mark.yaml</c> lookup (which
    ///     the caller only passes through when the file exists) or an explicit <c>--config</c> value.
    /// </remarks>
    /// <param name="path">Resolved configuration file path, or <see langword="null"/>.</param>
    /// <returns>A fully populated <see cref="LintConfig"/>.</returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when <paramref name="path"/> is non-null but the file does not exist, or its
    ///     contents cannot be parsed as valid YAML matching the expected schema.
    /// </exception>
    public static LintConfig Load(string? path)
    {
        // No configuration file resolved: the tool still works with built-in defaults so that a
        // first-time user can lint Markdown without writing any configuration.
        if (path is null)
        {
            return new LintConfig();
        }

        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"Lint configuration file '{path}' not found.");
        }

        try
        {
            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(HyphenatedNamingConvention.Instance)
                .IgnoreUnmatchedProperties()
                .Build();

            var yaml = File.ReadAllText(path);

            // An empty or comment-only file deserializes to null; treat it as all-defaults rather
            // than a null-reference failure downstream.
            var config = deserializer.Deserialize<LintConfig>(yaml) ?? new LintConfig();

            // Compile every profile glob now, so a malformed, empty, or rooted glob is reported
            // here, with the configuration file named, instead of silently never matching.
            foreach (var profile in config.Profiles)
            {
                try
                {
                    profile.Compile();
                }
                catch (InvalidOperationException ex)
                {
                    throw new InvalidOperationException(
                        $"Invalid profile in lint configuration file '{path}': {ex.Message}", ex);
                }
            }

            return config;
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            // YamlDotNet throws its own exception hierarchy (YamlException and friends) for parse
            // errors; wrapping in InvalidOperationException gives the host a single exception
            // type to catch for all expected configuration failures.
            throw new InvalidOperationException($"Failed to parse lint configuration file '{path}': {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Resolves the <see cref="LintMode"/> that applies to a specific file: the first
    ///     <see cref="Profiles"/> entry (in declaration order) that both matches the file's glob
    ///     and specifies a non-null <see cref="Profile.Mode"/> wins; profiles that only carry
    ///     <see cref="Profile.Rules"/>/<see cref="Profile.Dictionary"/> deltas are skipped for mode
    ///     resolution and considered separately by <see cref="ResolveRules"/>/
    ///     <see cref="ResolveAllowedTerms"/>.
    /// </summary>
    /// <param name="relativeFilePath">
    ///     File path, relative to the same base directory the profile globs are written against
    ///     (typically the current working directory), using forward slashes.
    /// </param>
    /// <returns>
    ///     The <see cref="LintMode"/> of the first matching profile that specifies one, or
    ///     <see cref="DefaultMode"/> when no matching profile specifies a mode.
    /// </returns>
    public LintMode ResolveMode(string relativeFilePath)
    {
        foreach (var profile in Profiles)
        {
            if (profile.Mode is not { } mode || !profile.Matches(relativeFilePath))
            {
                continue;
            }

            return mode;
        }

        return DefaultMode;
    }

    /// <summary>
    ///     Resolves the effective <see cref="RulesConfig"/> for a specific file by layering every
    ///     matching <see cref="Profiles"/> entry's <see cref="Profile.Rules"/> delta, in
    ///     declaration order, on top of the global <see cref="Rules"/>.
    /// </summary>
    /// <remarks>
    ///     Unlike <see cref="ResolveMode"/> (first match wins), every matching profile contributes:
    ///     a file can match a "procedures" profile that sets <see cref="RulesOverride.MaxWordsProcedure"/>
    ///     and, separately, a "requirements" profile that sets
    ///     <see cref="RulesOverride.PassiveVoice"/>, and both deltas apply together. Later matching
    ///     profiles win over earlier ones for any single knob both set.
    /// </remarks>
    /// <param name="relativeFilePath">
    ///     File path, relative to the same base directory the profile globs are written against.
    /// </param>
    /// <returns>The effective rules for this file.</returns>
    public RulesConfig ResolveRules(string relativeFilePath)
    {
        var resolved = Rules;
        foreach (var profile in Profiles)
        {
            if (profile.Rules is null || !profile.Matches(relativeFilePath))
            {
                continue;
            }

            resolved = resolved.WithOverrides(profile.Rules);
        }

        return resolved;
    }

    /// <summary>
    ///     Resolves the additional dictionary allow/ignore terms that apply to a specific file by
    ///     unioning every matching <see cref="Profiles"/> entry's <see cref="Profile.Dictionary"/>
    ///     delta with the global <see cref="DictionaryConfig.Allow"/>/<see cref="DictionaryConfig.Ignore"/>
    ///     lists.
    /// </summary>
    /// <param name="relativeFilePath">
    ///     File path, relative to the same base directory the profile globs are written against.
    /// </param>
    /// <returns>
    ///     Every term to treat as allowed for this file: the global <see cref="Dictionary"/>'s
    ///     <see cref="DictionaryConfig.Allow"/>/<see cref="DictionaryConfig.Ignore"/> entries plus
    ///     the <see cref="DictionaryOverride.Allow"/>/<see cref="DictionaryOverride.Ignore"/>
    ///     entries of every matching profile, case-insensitively de-duplicated.
    /// </returns>
    public IReadOnlyCollection<string> ResolveAllowedTerms(string relativeFilePath)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddTerms(allowed, Dictionary?.Allow);
        AddTerms(allowed, Dictionary?.Ignore);

        foreach (var profile in Profiles)
        {
            if (profile.Dictionary is null || !profile.Matches(relativeFilePath))
            {
                continue;
            }

            AddTerms(allowed, profile.Dictionary.Allow);
            AddTerms(allowed, profile.Dictionary.Ignore);
        }

        return allowed;
    }

    /// <summary>
    ///     Identifies which <see cref="Profiles"/> entries contribute phrase-scoped allowances to a
    ///     file, so callers can cache one resolved phrase set (and anything built from it) per
    ///     distinct key instead of per file.
    /// </summary>
    /// <param name="relativeFilePath">
    ///     File path, relative to the same base directory the profile globs are written against.
    /// </param>
    /// <returns>
    ///     A key such as <c>"1,4"</c> (the zero-based indexes of the matching profiles that carry
    ///     <see cref="DictionaryOverride.AllowInPhrase"/> entries; empty when only the global list
    ///     applies). Two files with the same key have the same
    ///     <see cref="ResolveAllowedPhrases"/> result.
    /// </returns>
    public string ResolveAllowedPhraseKey(string relativeFilePath)
    {
        var indexes = new List<int>();
        for (var i = 0; i < Profiles.Count; i++)
        {
            var profile = Profiles[i];
            if (profile.Dictionary?.AllowInPhrase is { Count: > 0 } && profile.Matches(relativeFilePath))
            {
                indexes.Add(i);
            }
        }

        return string.Join(',', indexes);
    }

    /// <summary>
    ///     Resolves the phrase-scoped dictionary allowances that apply to a specific file, unioning
    ///     the global <see cref="DictionaryConfig.AllowInPhrase"/> list with every matching
    ///     <see cref="Profiles"/> entry's <see cref="Profile.Dictionary"/>
    ///     <see cref="DictionaryOverride.AllowInPhrase"/> delta.
    /// </summary>
    /// <param name="relativeFilePath">
    ///     File path, relative to the same base directory the profile globs are written against.
    /// </param>
    /// <returns>
    ///     Every phrase within which a disallowed term match should be suppressed for this file,
    ///     case-insensitively de-duplicated. See <see cref="DictionaryConfig.AllowInPhrase"/> for
    ///     matching semantics.
    /// </returns>
    public IReadOnlyCollection<string> ResolveAllowedPhrases(string relativeFilePath)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddTerms(allowed, Dictionary?.AllowInPhrase);

        foreach (var profile in Profiles)
        {
            if (profile.Dictionary is null || !profile.Matches(relativeFilePath))
            {
                continue;
            }

            AddTerms(allowed, profile.Dictionary.AllowInPhrase);
        }

        return allowed;
    }

    /// <summary>
    ///     Adds every term in <paramref name="terms"/> to <paramref name="target"/>, if any.
    /// </summary>
    /// <param name="target">Set to add to.</param>
    /// <param name="terms">Terms to add, or <see langword="null"/> for no-op.</param>
    private static void AddTerms(HashSet<string> target, IEnumerable<string>? terms)
    {
        if (terms is null)
        {
            return;
        }

        foreach (var term in terms)
        {
            target.Add(term);
        }
    }
}

