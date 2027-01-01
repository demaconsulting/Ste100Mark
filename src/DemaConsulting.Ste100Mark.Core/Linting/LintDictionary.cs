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
using SharpYaml;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Grammatical role a disallowed term is being used in, used to select the correct sense's
///     alternative(s) at a given match site. <see cref="Any"/> marks a sense that applies
///     regardless of grammatical role (for example, connecting phrases with no verb/noun
///     distinction).
/// </summary>
/// <remarks>
///     In YAML the values are written in lower case (<c>noun</c>, <c>verb</c>, <c>adjective</c>,
///     <c>adverb</c>, <c>any</c>). This type shares its name with the
///     <c>DemaConsulting.PartOfSpeech</c> namespace; a file that imports both
///     <c>DemaConsulting.PartOfSpeech</c> and this namespace should refer to this type by its full
///     name.
/// </remarks>
public enum PartOfSpeech
{
    /// <summary>The sense applies regardless of grammatical role.</summary>
    Any,

    /// <summary>The sense applies when the term is used as a noun.</summary>
    Noun,

    /// <summary>The sense applies when the term is used as a verb.</summary>
    Verb,

    /// <summary>The sense applies when the term is used as an adjective.</summary>
    Adjective,

    /// <summary>The sense applies when the term is used as an adverb.</summary>
    Adverb,

    /// <summary>
    ///     The resolver identified a confident determiner usage. This is resolver evidence, not a
    ///     valid dictionary sense role: dictionary configuration rejects it with a
    ///     <see cref="LintConfigurationException"/>.
    /// </summary>
    Determiner
}

/// <summary>
///     One grammatical sense of a disallowed term: the part of speech it applies to, its
///     suggested alternative(s) for that sense, and an optional rationale.
/// </summary>
/// <remarks>
///     The in-code form of one <c>- pos: ..., alternatives: [...], note: ...</c> item of a
///     <c>dictionary.disallow</c> entry. A term with exactly one sense is reported unconditionally;
///     a term with several senses is reported only for the sense whose part of speech the tagger
///     resolves. Add instances to <see cref="DictionaryConfig.Disallow"/>.
/// </remarks>
public sealed record DictionarySense
{
    /// <summary>
    ///     Gets the grammatical role this sense applies to. Default <see cref="PartOfSpeech.Any"/>.
    ///     <see cref="PartOfSpeech.Determiner"/> is not valid here.
    /// </summary>
    public PartOfSpeech Pos { get; init; } = PartOfSpeech.Any;

    /// <summary>
    ///     Gets the one or more suggested replacement words or phrases for this sense. Default empty.
    /// </summary>
    public IReadOnlyList<string> Alternatives { get; init; } = [];

    /// <summary>
    ///     Gets the optional free-text explanation, or <see langword="null"/> when not provided.
    /// </summary>
    public string? Note { get; init; }
}

/// <summary>
///     A single disallowed-term entry: the term itself and one or more POS-tagged senses. A term
///     with exactly one sense is reported unconditionally, regardless of its
///     <see cref="DictionarySense.Pos"/> value, because no ambiguity is possible when only one
///     sense exists.
/// </summary>
/// <param name="Term">
///     The disallowed word or phrase, matched case-insensitively as a whole word/phrase by
///     <see cref="DictionaryChecker"/>.
/// </param>
/// <param name="Senses">One or more POS-tagged senses, in declaration order.</param>
internal sealed record DictionaryEntry(string Term, IReadOnlyList<DictionarySense> Senses);

/// <summary>
///     Merged vocabulary used by <see cref="DictionaryChecker"/>, combining the embedded
///     illustrative default dictionary, an optional project-supplied dictionary file, and inline
///     allow/disallow/ignore lists from <see cref="LintConfig"/>.
/// </summary>
/// <remarks>
///     <para>
///     <b>Copyright notice</b>: the embedded default dictionary
///     (<c>Linting/DefaultDictionary.yaml</c>) is a small, originally-authored set of
///     representative word substitutions written for this project. It is <b>not</b> the official
///     ASD-STE100 Part 2 Dictionary, which is commercially licensed by ASD. Projects that require
///     true ASD-STE100 Issue 9 compliance must supply their own licensed dictionary via the
///     <c>dictionary.file</c> configuration option.
///     </para>
///     <para>
///     Merge order (later sources override earlier ones by term, case-insensitively): embedded
///     default dictionary (unless <see cref="DictionaryConfig.UseEmbedded"/> is <see langword="false"/>),
///     then the project <see cref="DictionaryConfig.File"/>, then inline
///     <see cref="DictionaryConfig.Disallow"/>, then deprecated project terms (from the glossary
///     loader), which behave like inline disallow entries. Finally, every term in
///     <see cref="DictionaryConfig.Allow"/> or <see cref="DictionaryConfig.Ignore"/> is removed from
///     the merged set regardless of which source it came from; the allow/ignore terms are also
///     retained (see <see cref="IsAllowedSpelling"/>) so an allowed inflected spelling suppresses
///     the generated word form.
///     </para>
///     <para>
///     <see cref="MatchWordForms"/> carries the <see cref="DictionaryConfig.MatchWordForms"/> switch
///     to <see cref="DictionaryChecker"/>, which generates the inflected forms.
///     </para>
/// </remarks>
internal sealed class LintDictionary
{
    /// <summary>
    ///     Logical name of the embedded default dictionary resource, derived from the project's
    ///     root namespace and the file's folder path.
    /// </summary>
    private const string EmbeddedResourceName = "DemaConsulting.Ste100Mark.Core.Linting.DefaultDictionary.yaml";

    /// <summary>
    ///     Merged entries, keyed by term (case-insensitive).
    /// </summary>
    private readonly Dictionary<string, DictionaryEntry> _entries;

    /// <summary>
    ///     Description of the layer or file that supplied each effective entry, keyed by term
    ///     (case-insensitive).
    /// </summary>
    private readonly Dictionary<string, string> _sources;

    /// <summary>
    ///     Private constructor - use <see cref="Load"/> instead.
    /// </summary>
    /// <param name="entries">Merged entries, keyed by term (case-insensitive).</param>
    /// <param name="sources">Source description per effective entry, keyed by term (case-insensitive).</param>
    /// <param name="allowedSpellings">
    ///     Every term from the allow and ignore lists (case-insensitive), kept so that an allowed
    ///     inflected spelling can suppress a generated word form even though it is not an entry.
    /// </param>
    /// <param name="matchWordForms">Whether inflected word forms are matched.</param>
    private LintDictionary(
        Dictionary<string, DictionaryEntry> entries,
        Dictionary<string, string> sources,
        HashSet<string> allowedSpellings,
        bool matchWordForms)
    {
        _entries = entries;
        _sources = sources;
        _allowedSpellings = allowedSpellings;
        MatchWordForms = matchWordForms;
    }

    /// <summary>
    ///     Allow and ignore terms (case-insensitive), retained after the entries they name are
    ///     removed.
    /// </summary>
    private readonly HashSet<string> _allowedSpellings;

    /// <summary>
    ///     Gets a value indicating whether <see cref="DictionaryChecker"/> also matches inflected
    ///     word forms of disallowed terms (see <see cref="DictionaryConfig.MatchWordForms"/>).
    /// </summary>
    public bool MatchWordForms { get; }

    /// <summary>
    ///     Determines whether a spelling was named in the allow or ignore list, which makes it
    ///     take precedence over an inflected form generated from a disallowed term.
    /// </summary>
    /// <param name="spelling">The spelling to test (case-insensitive).</param>
    /// <returns><see langword="true"/> when the spelling is allowed or ignored.</returns>
    public bool IsAllowedSpelling(string spelling) => _allowedSpellings.Contains(spelling);

    /// <summary>
    ///     Gets the merged dictionary entries, in no particular order.
    /// </summary>
    public IReadOnlyCollection<DictionaryEntry> Entries => _entries.Values;

    /// <summary>
    ///     Builds the effective dictionary for a lint run by merging the embedded default
    ///     dictionary, an optional project dictionary file, and the inline lists from
    ///     <paramref name="config"/>.
    /// </summary>
    /// <param name="config">The resolved lint configuration.</param>
    /// <param name="configDirectory">
    ///     Directory used to resolve a relative <see cref="DictionaryConfig.File"/> path. Pass the
    ///     current working directory when no configuration file was loaded from disk.
    /// </param>
    /// <param name="deprecated">
    ///     Deprecated project terms to add as always-reported disallow entries, or
    ///     <see langword="null"/> for none.
    /// </param>
    /// <param name="scope">
    ///     The scope that reads the dictionary file, or <see langword="null"/> for a trusted scope at
    ///     <paramref name="configDirectory"/> that lasts for this call. The caller keeps ownership of a scope that it passes.
    /// </param>
    /// <returns>A merged, ready-to-query <see cref="LintDictionary"/>.</returns>
    /// <exception cref="LintConfigurationException">
    ///     Thrown when the embedded resource is missing (indicates a packaging defect), or when
    ///     <see cref="DictionaryConfig.File"/> is set but the file cannot be found, is refused by the scope, or
    ///     cannot be parsed.
    /// </exception>
    public static LintDictionary Load(
        LintConfig config,
        string configDirectory,
        IReadOnlyCollection<DeprecatedTerm>? deprecated = null,
        Scope? scope = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(configDirectory);

        var entries = new Dictionary<string, DictionaryEntry>(StringComparer.OrdinalIgnoreCase);
        var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var dictionaryConfig = config.Dictionary;

        // Layer 1: the embedded, originally-authored illustrative default dictionary (baseline),
        // unless explicitly disabled.
        if (dictionaryConfig.UseEmbedded)
        {
            foreach (var entry in LoadEmbeddedDictionary())
            {
                entries[entry.Term] = entry;
                sources[entry.Term] = "embedded default dictionary";
            }
        }

        // Layer 2: an optional project-supplied dictionary file, in the same YAML schema, which is
        // where projects needing true ASD-STE100 compliance supply their own licensed content.
        if (!string.IsNullOrWhiteSpace(dictionaryConfig.File))
        {
            string path;
            try
            {
                path = FsPath.Resolve(Path.GetFullPath(configDirectory), dictionaryConfig.File);
            }
            catch (PathException ex)
            {
                throw new LintConfigurationException(
                    $"The dictionary file path '{dictionaryConfig.File}' is not valid: {ex.Message}",
                    dictionaryConfig.File,
                    null,
                    null,
                    ex);
            }

            foreach (var entry in LoadDictionaryFile(path, dictionaryConfig.File, configDirectory, scope))
            {
                entries[entry.Term] = entry;
                sources[entry.Term] = path;
            }
        }

        // Layer 3: inline disallow entries directly in the configuration. This is a full per-term
        // replace (not a per-sense merge), matching the same "last writer wins by term" semantics
        // as every other layer.
        foreach (var (term, senses) in dictionaryConfig.Disallow)
        {
            try
            {
                entries[term] = new DictionaryEntry(term, ConvertSenses(senses));
            }
            catch (LintConfigurationException ex) when (ex.FilePath is null && config.SourcePath is not null)
            {
                throw new LintConfigurationException(ex.Message, config.SourcePath, ex.Line, ex.Column, ex.InnerException);
            }

            sources[term] = "dictionary.disallow in the configuration file";
        }

        // Layer 3b: deprecated project terms. Each becomes a single any-sense entry, which is
        // reported unconditionally with the replacement as its alternative ("use <replacement>").
        if (deprecated is not null)
        {
            foreach (var term in deprecated)
            {
                var note = term.Where is null ? null : $"Used in: {term.Where}";
                entries[term.Term] = new DictionaryEntry(
                    term.Term,
                    [new DictionarySense { Pos = PartOfSpeech.Any, Alternatives = [term.Use], Note = note }]);
                sources[term.Term] = term.Source;
            }
        }

        // Layer 4: allow/ignore lists remove terms regardless of which layer introduced them.
        RemoveTerms(entries, dictionaryConfig.Allow);
        RemoveTerms(entries, dictionaryConfig.Ignore);
        foreach (var key in sources.Keys.Where(k => !entries.ContainsKey(k)).ToList())
        {
            sources.Remove(key);
        }

        // Retain the allow/ignore spellings: removing the entries above hides an allowed
        // *inflected* spelling (for example "performed") that never was an entry.
        var allowedSpellings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        allowedSpellings.UnionWith(dictionaryConfig.Allow);
        allowedSpellings.UnionWith(dictionaryConfig.Ignore);

        return new LintDictionary(entries, sources, allowedSpellings, dictionaryConfig.MatchWordForms);
    }

    /// <summary>
    ///     Attempts to find the source that supplied the effective entry for a term.
    /// </summary>
    /// <param name="term">The term to look up (case-insensitive).</param>
    /// <param name="source">A description of the source (file path or layer), when found.</param>
    /// <returns><see langword="true"/> if the term is an effective dictionary entry.</returns>
    public bool TryGetSource(string term, out string source)
    {
        if (_sources.TryGetValue(term, out var found))
        {
            source = found;
            return true;
        }

        source = string.Empty;
        return false;
    }

    /// <summary>
    ///     Attempts to find a dictionary entry by exact term (case-insensitive).
    /// </summary>
    /// <param name="term">The term to look up.</param>
    /// <param name="entry">The matching entry, when found.</param>
    /// <returns><see langword="true"/> if a matching entry was found.</returns>
    public bool TryGetEntry(string term, out DictionaryEntry? entry) => _entries.TryGetValue(term, out entry);

    /// <summary>
    ///     Removes each term in <paramref name="terms"/> from <paramref name="entries"/>, if present.
    /// </summary>
    /// <param name="entries">Entry map to remove from.</param>
    /// <param name="terms">Terms to remove, or <see langword="null"/> for no-op.</param>
    private static void RemoveTerms(Dictionary<string, DictionaryEntry> entries, IEnumerable<string>? terms)
    {
        if (terms is null)
        {
            return;
        }

        foreach (var term in terms)
        {
            entries.Remove(term);
        }
    }

    /// <summary>
    ///     Loads the embedded illustrative default dictionary from the assembly's manifest
    ///     resources.
    /// </summary>
    /// <returns>Parsed dictionary entries.</returns>
    /// <exception cref="LintConfigurationException">
    ///     Thrown when the embedded resource cannot be located, which would indicate the assembly
    ///     was built without the expected <c>EmbeddedResource</c> item.
    /// </exception>
    private static IEnumerable<DictionaryEntry> LoadEmbeddedDictionary()
    {
        var assembly = typeof(LintDictionary).Assembly;
        using var stream = assembly.GetManifestResourceStream(EmbeddedResourceName)
                            ?? throw new LintConfigurationException(
                                $"Embedded default dictionary resource '{EmbeddedResourceName}' was not found.");

        using var reader = new StreamReader(stream);
        return ParseDictionaryYaml(reader.ReadToEnd(), EmbeddedResourceName);
    }

    /// <summary>
    ///     Loads a project-supplied dictionary file through a scope.
    /// </summary>
    /// <param name="path">The resolved, fully qualified file path.</param>
    /// <param name="configured">The path as the configuration wrote it.</param>
    /// <param name="configDirectory">The folder that anchors relative paths; the base of the scope that this method creates.</param>
    /// <param name="scope">The scope that reads the file, or <see langword="null"/> for a trusted scope at <paramref name="configDirectory"/>.</param>
    /// <returns>Parsed dictionary entries.</returns>
    /// <exception cref="LintConfigurationException">
    ///     Thrown when the file does not exist, is refused by the scope, or cannot be parsed as valid YAML.
    /// </exception>
    private static IEnumerable<DictionaryEntry> LoadDictionaryFile(
        string path,
        string configured,
        string configDirectory,
        Scope? scope)
    {
        Scope? owned = scope is null ? Scope.Trusted(Path.GetFullPath(configDirectory)) : null;
        try
        {
            string text;
            try
            {
                var reader = scope ?? owned!;
                if (!reader.FileExists(path))
                {
                    throw new LintConfigurationException($"Dictionary file '{path}' was not found.", path, null, null, null);
                }

                text = reader.ReadAllText(path);
            }
            catch (Exception ex) when (ex is PathException or PathAccessException)
            {
                throw new LintConfigurationException(
                    $"Dictionary file '{configured}' ('{path}') is refused: {ex.Message}", path, null, null, ex);
            }

            return ParseDictionaryYaml(text, path);
        }
        finally
        {
            owned?.Dispose();
        }
    }

    /// <summary>
    ///     Parses dictionary YAML text (term to sense-list mapping) into entries.
    /// </summary>
    /// <param name="yaml">Raw YAML text.</param>
    /// <param name="source">Source description used in error messages.</param>
    /// <returns>Parsed dictionary entries.</returns>
    /// <exception cref="LintConfigurationException">Thrown when the YAML cannot be parsed.</exception>
    private static List<DictionaryEntry> ParseDictionaryYaml(string yaml, string source)
    {
        try
        {
            var raw = YamlLoader.Read(yaml, root => YamlBinder.ReadMap(root, DictionarySenseYaml.ReadList)) ?? [];

            return raw
                .Select(kv => new DictionaryEntry(
                    kv.Key,
                    ConvertSenses((kv.Value ?? [])
                        .Select(s => new DictionarySense { Pos = s.Pos, Alternatives = [.. s.Alternatives ?? []], Note = s.Note })
                        .ToList())))
                .ToList();
        }
        catch (LintConfigurationException ex) when (ex.FilePath is null && source != EmbeddedResourceName)
        {
            // A validation error of an entry: keep the message and name the dictionary file.
            throw new LintConfigurationException(ex.Message, source, ex.Line, ex.Column, ex.InnerException);
        }
        catch (Exception ex) when (ex is not LintConfigurationException)
        {
            var position = ex is YamlException yamlFailure ? YamlLoader.PositionOf(yamlFailure.Start) : ((int Line, int Column)?)null;
            throw new LintConfigurationException(
                $"Failed to parse dictionary file '{source}': {YamlLoader.Describe(ex)}",
                source,
                position?.Line,
                position?.Column,
                ex);
        }
    }

    /// <summary>
    ///     Validates senses and converts them into a list of independent
    ///     <see cref="DictionarySense"/> records.
    /// </summary>
    /// <param name="raw">Senses from a dictionary source or the configuration.</param>
    /// <returns>
    ///     Converted senses in declaration order, or an empty list when <paramref name="raw"/> is
    ///     <see langword="null"/> or empty (defensive; a well-formed dictionary source always
    ///     supplies at least one sense per term).
    /// </returns>
    /// <exception cref="LintConfigurationException">A sense uses the resolver-only determiner role.</exception>
    private static IReadOnlyList<DictionarySense> ConvertSenses(IList<DictionarySense>? raw)
    {
        if (raw is null || raw.Count == 0)
        {
            return [];
        }

        if (raw.Any(sense => sense.Pos == PartOfSpeech.Determiner))
        {
            throw new LintConfigurationException(
                "The 'determiner' part-of-speech value is resolver-only and is not valid in dictionary configuration. Use any, noun, verb, adjective, or adverb.");
        }

        return raw
            .Select(sense => new DictionarySense
            {
                Pos = sense.Pos,
                Alternatives = [.. sense.Alternatives ?? []],
                Note = sense.Note
            })
            .ToList();
    }
}
