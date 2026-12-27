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

// The classes below are the YAML binding shapes of the configuration file. Each one reads its keys from the
// nodes that YamlLoader builds, through YamlBinder, which applies the rules the configuration has always used
// (kebab-case keys, keys that no property has are ignored, the last of a repeated key wins). They are separate
// from the public configuration model so the public types can have typed, get-only collections and documented
// defaults, while the YAML keys stay exactly as they always were.
/// <summary>
///     YAML binding shape for the root of <c>.ste100mark.yaml</c>.
/// </summary>
internal sealed class LintConfigYaml
{
    /// <summary>
    ///     Reads the rules section from a YAML node.
    /// </summary>
    /// <param name="node">The node of the <c>rules</c> value.</param>
    /// <returns>The rules; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static RulesConfig? ReadRules(YamlNode node)
    {
        var rules = new RulesConfig();
        return YamlBinder.ReadObject(node, (key, value) =>
        {
            switch (key)
            {
                case "max-words-procedure":
                    rules.MaxWordsProcedure = YamlBinder.ReadInt(value);
                    break;
                case "max-words-descriptive":
                    rules.MaxWordsDescriptive = YamlBinder.ReadInt(value);
                    break;
                case "allow-semicolons":
                    rules.AllowSemicolons = YamlBinder.ReadBool(value);
                    break;
                case "allow-contractions":
                    rules.AllowContractions = YamlBinder.ReadBool(value);
                    break;
                case "max-sentences-paragraph":
                    rules.MaxSentencesParagraph = YamlBinder.ReadInt(value);
                    break;
                case "passive-voice":
                    rules.PassiveVoice = YamlBinder.ReadEnum<Severity>(value);
                    break;
                case "complex-verb":
                    rules.ComplexVerb = YamlBinder.ReadEnum<Severity>(value);
                    break;
                case "ing-form":
                    rules.IngForm = YamlBinder.ReadEnum<Severity>(value);
                    break;
            }
        })
            ? rules
            : null;
    }

    /// <summary>
    ///     Reads the rule deltas of a profile from a YAML node.
    /// </summary>
    /// <param name="node">The node of the profile's <c>rules</c> value.</param>
    /// <returns>The deltas; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static RulesOverride? ReadRulesOverride(YamlNode node)
    {
        var rules = new RulesOverride();
        return YamlBinder.ReadObject(node, (key, value) =>
        {
            switch (key)
            {
                case "max-words-procedure":
                    rules.MaxWordsProcedure = YamlBinder.ReadIntOrNull(value);
                    break;
                case "max-words-descriptive":
                    rules.MaxWordsDescriptive = YamlBinder.ReadIntOrNull(value);
                    break;
                case "allow-semicolons":
                    rules.AllowSemicolons = YamlBinder.ReadBoolOrNull(value);
                    break;
                case "allow-contractions":
                    rules.AllowContractions = YamlBinder.ReadBoolOrNull(value);
                    break;
                case "max-sentences-paragraph":
                    rules.MaxSentencesParagraph = YamlBinder.ReadIntOrNull(value);
                    break;
                case "passive-voice":
                    rules.PassiveVoice = YamlBinder.ReadEnumOrNull<Severity>(value);
                    break;
                case "complex-verb":
                    rules.ComplexVerb = YamlBinder.ReadEnumOrNull<Severity>(value);
                    break;
                case "ing-form":
                    rules.IngForm = YamlBinder.ReadEnumOrNull<Severity>(value);
                    break;
            }
        })
            ? rules
            : null;
    }

    /// <summary>
    ///     Reads the configuration from the root node of a YAML document.
    /// </summary>
    /// <param name="node">The root node.</param>
    /// <returns>The bound configuration; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static LintConfigYaml? Read(YamlNode node)
    {
        var config = new LintConfigYaml();
        return YamlBinder.ReadObject(node, (key, value) =>
        {
            switch (key)
            {
                case "include":
                    config.Include = YamlBinder.ReadStringList(value);
                    break;
                case "exclude":
                    config.Exclude = YamlBinder.ReadStringList(value);
                    break;
                case "default-mode":
                    config.DefaultMode = YamlBinder.ReadEnum<LintMode>(value);
                    break;
                case "profiles":
                    config.Profiles = YamlBinder.ReadList(value, ProfileYaml.Read)!;
                    break;
                case "rules":
                    config.Rules = ReadRules(value);
                    break;
                case "dictionary":
                    config.Dictionary = DictionaryConfigYaml.Read(value);
                    break;
            }
        })
            ? config
            : null;
    }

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
    /// <summary>
    ///     Reads a profile from a YAML node.
    /// </summary>
    /// <param name="node">The node of one entry of <c>profiles</c>.</param>
    /// <returns>The bound profile; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static ProfileYaml? Read(YamlNode node)
    {
        var profile = new ProfileYaml();
        return YamlBinder.ReadObject(node, (key, value) =>
        {
            switch (key)
            {
                case "glob":
                    // An empty value is a null glob, which the profile compilation reports as an empty glob
                    profile.Glob = YamlBinder.ReadString(value)!;
                    break;
                case "mode":
                    profile.Mode = YamlBinder.ReadEnumOrNull<LintMode>(value);
                    break;
                case "rules":
                    profile.Rules = LintConfigYaml.ReadRulesOverride(value);
                    break;
                case "dictionary":
                    profile.Dictionary = DictionaryOverrideYaml.Read(value);
                    break;
            }
        })
            ? profile
            : null;
    }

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
    /// <summary>
    ///     Reads the dictionary deltas of a profile from a YAML node.
    /// </summary>
    /// <param name="node">The node of the profile's <c>dictionary</c> value.</param>
    /// <returns>The bound deltas; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static DictionaryOverrideYaml? Read(YamlNode node)
    {
        var delta = new DictionaryOverrideYaml();
        return YamlBinder.ReadObject(node, (key, value) =>
        {
            switch (key)
            {
                case "allow":
                    delta.Allow = YamlBinder.ReadStringList(value);
                    break;
                case "ignore":
                    delta.Ignore = YamlBinder.ReadStringList(value);
                    break;
                case "allow-in-phrase":
                    delta.AllowInPhrase = YamlBinder.ReadStringList(value);
                    break;
            }
        })
            ? delta
            : null;
    }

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
    /// <summary>
    ///     Reads the dictionary section from a YAML node.
    /// </summary>
    /// <param name="node">The node of the <c>dictionary</c> value.</param>
    /// <returns>The bound section; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static DictionaryConfigYaml? Read(YamlNode node)
    {
        var section = new DictionaryConfigYaml();
        return YamlBinder.ReadObject(node, (key, value) =>
        {
            switch (key)
            {
                case "enabled":
                    section.Enabled = YamlBinder.ReadBool(value);
                    break;
                case "file":
                    section.File = YamlBinder.ReadString(value);
                    break;
                case "disallow":
                    section.Disallow = YamlBinder.ReadMap(value, DictionarySenseYaml.ReadList)!;
                    break;
                case "allow":
                    section.Allow = YamlBinder.ReadStringList(value);
                    break;
                case "ignore":
                    section.Ignore = YamlBinder.ReadStringList(value);
                    break;
                case "allow-in-phrase":
                    section.AllowInPhrase = YamlBinder.ReadStringList(value);
                    break;
                case "use-embedded":
                    section.UseEmbedded = YamlBinder.ReadBool(value);
                    break;
                case "match-word-forms":
                    section.MatchWordForms = YamlBinder.ReadBool(value);
                    break;
                case "glossary-file":
                    section.GlossaryFile = YamlBinder.ReadObjectValue(value);
                    break;
                case "deprecated-file":
                    section.DeprecatedFile = YamlBinder.ReadObjectValue(value);
                    break;
                case "glossary-mode":
                    section.GlossaryMode = YamlBinder.ReadEnum<GlossaryModeSetting>(value);
                    break;
                case "glossary":
                    section.Glossary = YamlBinder.ReadMap(value, YamlBinder.ReadObjectValue);
                    break;
            }
        })
            ? section
            : null;
    }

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
    ///     Reads one sense from a YAML node.
    /// </summary>
    /// <param name="node">The node of one item of a sense list.</param>
    /// <returns>The bound sense; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static DictionarySenseYaml? Read(YamlNode node)
    {
        var sense = new DictionarySenseYaml();
        return YamlBinder.ReadObject(node, (key, value) =>
        {
            switch (key)
            {
                case "pos":
                    sense.Pos = YamlBinder.ReadEnum<PartOfSpeech>(value);
                    break;
                case "alternatives":
                    sense.Alternatives = YamlBinder.ReadStringList(value);
                    break;
                case "note":
                    sense.Note = YamlBinder.ReadString(value);
                    break;
            }
        })
            ? sense
            : null;
    }

    /// <summary>
    ///     Reads the sense list of one dictionary term from a YAML node.
    /// </summary>
    /// <remarks>
    ///     An item that is null stays <see langword="null"/>, so the loader that uses the list fails on it as it
    ///     always has.
    /// </remarks>
    /// <param name="node">The node of the sense list.</param>
    /// <returns>The senses; <see langword="null"/> for a null node.</returns>
    /// <exception cref="YamlBindingException">The node or a value in it cannot be bound.</exception>
    internal static List<DictionarySenseYaml>? ReadList(YamlNode node) => YamlBinder.ReadList(node, Read)!;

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
