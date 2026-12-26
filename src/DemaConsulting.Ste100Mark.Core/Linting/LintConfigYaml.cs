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

using DemaConsulting.PartOfSpeech;

namespace DemaConsulting.Ste100Mark.Core.Linting;

// The classes below are the YAML binding shapes of the configuration file. YamlDotNet populates
// their properties through reflection, so static analysis cannot see the assignments; the
// suppression covers that. They are separate from the public configuration model so the public
// types can have typed, get-only collections and documented defaults, while the YAML keys stay
// exactly as they always were.
#pragma warning disable S3459, S1144, S2094

/// <summary>
///     YAML binding shape for the root of <c>.ste100mark.yaml</c>.
/// </summary>
internal sealed class LintConfigYaml
{
    /// <summary>Gets or sets the <c>include</c> patterns.</summary>
    public List<string>? Include { get; set; }

    /// <summary>Gets or sets the <c>exclude</c> patterns.</summary>
    public List<string>? Exclude { get; set; }

    /// <summary>Gets or sets the <c>default-mode</c> value.</summary>
    public LintMode DefaultMode { get; set; } = LintMode.Descriptive;

    /// <summary>Gets or sets the <c>profiles</c> list.</summary>
    public List<ProfileYaml>? Profiles { get; set; }

    /// <summary>Gets or sets the <c>rules</c> section.</summary>
    public RulesConfig? Rules { get; set; }

    /// <summary>Gets or sets the <c>dictionary</c> section.</summary>
    public DictionaryConfigYaml? Dictionary { get; set; }

    /// <summary>
    ///     Maps the bound YAML to the public configuration model.
    /// </summary>
    /// <param name="sourcePath">Path or name of the YAML source, or <see langword="null"/>; labels inline glossary entries.</param>
    /// <returns>The populated configuration.</returns>
    public LintConfig ToModel(string? sourcePath)
    {
        var config = new LintConfig { DefaultMode = DefaultMode };
        foreach (var include in Include ?? [])
        {
            config.Include.Add(include);
        }

        foreach (var exclude in Exclude ?? [])
        {
            config.Exclude.Add(exclude);
        }

        if (Rules is not null)
        {
            config.Rules.CopyFrom(Rules);
        }

        foreach (var profile in Profiles ?? [])
        {
            config.Profiles.Add(profile.ToModel());
        }

        Dictionary?.CopyTo(config.Dictionary, sourcePath);
        return config;
    }
}

/// <summary>
///     YAML binding shape for one entry of <c>profiles</c>.
/// </summary>
internal sealed class ProfileYaml
{
    /// <summary>Gets or sets the <c>glob</c> pattern.</summary>
    public string Glob { get; set; } = string.Empty;

    /// <summary>Gets or sets the <c>mode</c> override.</summary>
    public LintMode? Mode { get; set; }

    /// <summary>Gets or sets the <c>rules</c> deltas.</summary>
    public RulesOverride? Rules { get; set; }

    /// <summary>Gets or sets the <c>dictionary</c> deltas.</summary>
    public DictionaryOverrideYaml? Dictionary { get; set; }

    /// <summary>
    ///     Maps the bound YAML to a public profile.
    /// </summary>
    /// <returns>The profile.</returns>
    public Profile ToModel()
    {
        var profile = new Profile { Glob = Glob, Mode = Mode, Rules = Rules };
        if (Dictionary is not null)
        {
            var delta = new DictionaryOverride();
            foreach (var term in Dictionary.Allow ?? [])
            {
                delta.Allow.Add(term);
            }

            foreach (var term in Dictionary.Ignore ?? [])
            {
                delta.Ignore.Add(term);
            }

            foreach (var phrase in Dictionary.AllowInPhrase ?? [])
            {
                delta.AllowInPhrase.Add(phrase);
            }

            profile.Dictionary = delta;
        }

        return profile;
    }
}

/// <summary>
///     YAML binding shape for a profile's <c>dictionary</c> deltas.
/// </summary>
internal sealed class DictionaryOverrideYaml
{
    /// <summary>Gets or sets the <c>allow</c> terms.</summary>
    public List<string>? Allow { get; set; }

    /// <summary>Gets or sets the <c>ignore</c> terms.</summary>
    public List<string>? Ignore { get; set; }

    /// <summary>Gets or sets the <c>allow-in-phrase</c> phrases.</summary>
    public List<string>? AllowInPhrase { get; set; }
}

/// <summary>
///     YAML binding shape for the <c>dictionary</c> section.
/// </summary>
internal sealed class DictionaryConfigYaml
{
    /// <summary>Gets or sets the <c>enabled</c> switch.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gets or sets the project dictionary <c>file</c>.</summary>
    public string? File { get; set; }

    /// <summary>Gets or sets the inline <c>disallow</c> entries.</summary>
    public Dictionary<string, List<DictionarySenseYaml>>? Disallow { get; set; }

    /// <summary>Gets or sets the <c>allow</c> terms.</summary>
    public List<string>? Allow { get; set; }

    /// <summary>Gets or sets the <c>ignore</c> terms.</summary>
    public List<string>? Ignore { get; set; }

    /// <summary>Gets or sets the <c>allow-in-phrase</c> phrases.</summary>
    public List<string>? AllowInPhrase { get; set; }

    /// <summary>Gets or sets the <c>use-embedded</c> switch.</summary>
    public bool UseEmbedded { get; set; } = true;

    /// <summary>Gets or sets the <c>match-word-forms</c> switch.</summary>
    public bool MatchWordForms { get; set; } = true;

    /// <summary>Gets or sets the <c>glossary-file</c> value (a path, or a list of paths).</summary>
    public object? GlossaryFile { get; set; }

    /// <summary>Gets or sets the <c>deprecated-file</c> value (a path, or a list of paths).</summary>
    public object? DeprecatedFile { get; set; }

    /// <summary>Gets or sets the <c>glossary-mode</c> value.</summary>
    public GlossaryModeSetting GlossaryMode { get; set; } = GlossaryModeSetting.Hard;

    /// <summary>Gets or sets the inline <c>glossary</c> entries (a definition string or a map each).</summary>
    public Dictionary<string, object?>? Glossary { get; set; }

    /// <summary>
    ///     Maps the bound YAML into <paramref name="target"/>.
    /// </summary>
    /// <param name="target">The public dictionary configuration to fill.</param>
    /// <param name="sourcePath">Path or name of the YAML source, or <see langword="null"/>; labels inline glossary entries.</param>
    public void CopyTo(DictionaryConfig target, string? sourcePath)
    {
        target.Enabled = Enabled;
        target.File = File;
        target.UseEmbedded = UseEmbedded;
        target.MatchWordForms = MatchWordForms;
        target.GlossaryMode = GlossaryMode;

        foreach (var (term, senses) in Disallow ?? [])
        {
            target.Disallow[term] = (senses ?? [])
                .Select(s => new DictionarySense { Pos = s.Pos, Alternatives = [.. s.Alternatives ?? []], Note = s.Note })
                .ToList();
        }

        foreach (var term in Allow ?? [])
        {
            target.Allow.Add(term);
        }

        foreach (var term in Ignore ?? [])
        {
            target.Ignore.Add(term);
        }

        foreach (var phrase in AllowInPhrase ?? [])
        {
            target.AllowInPhrase.Add(phrase);
        }

        // The glossary keys are only read when the dictionary check is enabled, so a shape error
        // in them is kept and raised by the glossary loader instead of failing a configuration
        // that switches the dictionary check off.
        try
        {
            var label = LintGlossary.InlineLabel(sourcePath);
            foreach (var (term, value) in Glossary ?? [])
            {
                target.Glossary[term] = ToEntry(LintGlossary.ParseGlossaryEntry(term, value, label));
            }

            foreach (var path in DictionaryConfig.NormalizePathList(GlossaryFile, "glossary-file"))
            {
                target.GlossaryFiles.Add(path);
            }

            foreach (var path in DictionaryConfig.NormalizePathList(DeprecatedFile, "deprecated-file"))
            {
                target.DeprecatedFiles.Add(path);
            }
        }
        catch (LintConfigurationException ex)
        {
            // Name the configuration file in the structured metadata when the error has no path.
            target.DeferredError = ex.FilePath is null && sourcePath is not null
                ? new LintConfigurationException(ex.Message, sourcePath, ex.Line, ex.Column, ex.InnerException)
                : ex;
        }
    }

    /// <summary>
    ///     Converts a parsed glossary term to the public entry form.
    /// </summary>
    /// <param name="term">The parsed term.</param>
    /// <returns>The public entry.</returns>
    private static GlossaryEntry ToEntry(GlossaryTerm term)
    {
        var entry = new GlossaryEntry(term.Definition) { Visible = term.Visible };
        if (term.Pos.Contains(Upos.Noun))
        {
            entry.PartsOfSpeech.Add(GlossaryPartOfSpeech.Noun);
        }

        if (term.Pos.Contains(Upos.Verb))
        {
            entry.PartsOfSpeech.Add(GlossaryPartOfSpeech.Verb);
        }

        if (term.Pos.Contains(Upos.Adj))
        {
            entry.PartsOfSpeech.Add(GlossaryPartOfSpeech.Adjective);
        }

        if (term.Pos.Contains(Upos.Adv))
        {
            entry.PartsOfSpeech.Add(GlossaryPartOfSpeech.Adverb);
        }

        if (term.Pos.Contains(Upos.Propn))
        {
            entry.PartsOfSpeech.Add(GlossaryPartOfSpeech.ProperNoun);
        }

        foreach (var variant in term.Variants)
        {
            entry.Variants.Add(variant);
        }

        return entry;
    }
}

/// <summary>
///     YAML binding shape for one sense within a dictionary entry's sense list:
///     <c>- pos: noun|verb|adjective|adverb|any</c>, <c>alternatives: [..]</c>, <c>note: "..."</c>.
/// </summary>
/// <remarks>
///     Shared by the project dictionary file, the embedded dictionary, and the inline
///     <c>dictionary.disallow</c> section, which all use this per-term sense-list shape.
/// </remarks>
internal sealed class DictionarySenseYaml
{
    /// <summary>
    ///     Gets or sets the grammatical role this sense applies to. Default <see cref="PartOfSpeech.Any"/>.
    /// </summary>
    public PartOfSpeech Pos { get; set; } = PartOfSpeech.Any;

    /// <summary>
    ///     Gets or sets the suggested replacement word(s) or phrase(s) for this sense.
    /// </summary>
    public List<string>? Alternatives { get; set; }

    /// <summary>
    ///     Gets or sets the optional free-text explanation of why the term is disallowed in this sense.
    /// </summary>
    public string? Note { get; set; }
}

#pragma warning restore S3459, S1144, S2094
