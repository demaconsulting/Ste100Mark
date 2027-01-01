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
///     The lint configuration: which files are linted, the default writing mode, rule tuning,
///     profiles, and dictionary sources. Build it in code, or load it from a
///     <c>.ste100mark.yaml</c> file or YAML text.
/// </summary>
/// <remarks>
///     <para>
///     Everything the YAML file can express is available as a property, so a configuration built in
///     code and the equivalent YAML text produce the same lint results. The YAML keys are
///     <c>include</c>, <c>exclude</c>, <c>default-mode</c>, <c>profiles</c>, <c>rules</c>, and
///     <c>dictionary</c>; unknown keys are ignored. Options that are not part of the YAML file (the
///     <c>--strict</c> promotion, the empty-selection policy, detailed findings) live in
///     <see cref="LinterOptions"/>.
///     </para>
///     <para>
///     A <see cref="LintConfig"/> is plain mutable data and is not thread-safe while it is being
///     edited. Pass it to a <see cref="Linter"/>: the linter takes a private copy, so later edits to
///     this object never change an existing linter.
///     </para>
///     <para>
///     <see cref="FromFile(string)"/> and <see cref="FromYaml"/> read files only for the YAML itself; the
///     dictionary, glossary, and deprecated-terms files that the configuration names are read when a
///     <see cref="Linter"/> is created. <see cref="FromFile(DemaConsulting.FileScope.Scope, string)"/> reads the
///     file through a <see cref="DemaConsulting.FileScope.Scope"/>, so a caller can confine it. The loaders raise a
///     <see cref="LintConfigurationException"/> for a missing or refused file, malformed YAML, or an invalid
///     profile glob.
///     </para>
/// </remarks>
/// <example>
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     var config = new LintConfig { DefaultMode = LintMode.Procedure };
///     config.Include.Add("docs/**/*.md");
///     config.Exclude.Add("docs/generated/**");
///     config.Rules.MaxWordsProcedure = 18;
///     config.Dictionary.Allow.Add("utilize");
///
///     var sameConfig = LintConfig.FromYaml("""
///         include: [docs/**/*.md]
///         exclude: [docs/generated/**]
///         default-mode: Procedure
///         rules:
///           max-words-procedure: 18
///         dictionary:
///           allow: [utilize]
///         """);
///     </code>
/// </example>
public sealed class LintConfig
{
    /// <summary>
    ///     The conventional name of the configuration file that <see cref="Linter.FromDirectory"/>
    ///     looks for.
    /// </summary>
    public const string DefaultFileName = ".ste100mark.yaml";

    /// <summary>
    ///     Default include pattern used when the <see cref="Include"/> list is empty.
    /// </summary>
    internal const string DefaultIncludePattern = "**/*.md";

    /// <summary>
    ///     Longest part of a YAML line that an error message quotes.
    /// </summary>
    private const int MaxQuotedLineLength = 120;

    /// <summary>
    ///     Gets or sets the glob patterns that select the Markdown files to lint when the caller
    ///     names no patterns. An empty list means <c>**/*.md</c>. Patterns are relative to the base
    ///     directory of the run (or absolute), use <c>*</c>, <c>**</c>, <c>?</c>, and <c>[...]</c>
    ///     wildcards, ignore case, and may start with <c>!</c> to exclude files; the last matching
    ///     entry wins. A <see langword="null"/> value is treated as empty. YAML key: <c>include</c>.
    /// </summary>
    public IList<string> Include { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets the glob patterns of files to exclude from the <see cref="Include"/>
    ///     matches. Each entry is applied after every include entry, so an excluded file stays
    ///     excluded. An entry must not start with <c>!</c>; such an entry raises a
    ///     <see cref="LintConfigurationException"/> when the files are selected. A
    ///     <see langword="null"/> value is treated as empty. YAML key: <c>exclude</c>.
    /// </summary>
    public IList<string> Exclude { get; set; } = new List<string>();

    /// <summary>
    ///     Gets or sets the writing mode for files that no <see cref="Profile.Mode"/> selects.
    ///     Default <see cref="LintMode.Descriptive"/>. YAML key: <c>default-mode</c>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///     The effective mode of a document is decided in this order: the <see cref="Profile.Mode"/>
    ///     of the first entry of <see cref="Profiles"/>, in declaration order, whose
    ///     <see cref="Profile.Glob"/> matches the display path of the document and whose mode is not
    ///     <see langword="null"/>; otherwise this default. A matching profile without a mode is skipped
    ///     for this decision, but it still adds its rule and dictionary changes. Later profiles that
    ///     also match are ignored for the mode, even when their mode is different.
    ///     </para>
    ///     <para>
    ///     The display path is the <c>displayPath</c> of <see cref="Linter.Lint"/> (<c>document.md</c>
    ///     when it is omitted), or, for files, the path relative to the base directory of the run;
    ///     both are written with forward slashes. The mode only selects the sentence word limit:
    ///     <see cref="RulesConfig.MaxWordsProcedure"/> or <see cref="RulesConfig.MaxWordsDescriptive"/>.
    ///     A <see cref="LintResult"/> has no property for the mode that applied; the message of a
    ///     <c>STE100-4.1</c> finding names it, for example "exceeding the 20-word limit for procedure mode".
    ///     </para>
    /// </remarks>
    public LintMode DefaultMode { get; set; } = LintMode.Descriptive;

    /// <summary>
    ///     Gets or sets the glob-scoped profiles, evaluated in declaration order. A
    ///     <see langword="null"/> value is treated as empty. YAML key: <c>profiles</c>.
    /// </summary>
    /// <remarks>
    ///     Each profile is matched against the display path of the document (see
    ///     <see cref="Profile.Glob"/>). The first matching profile that has a
    ///     <see cref="Profile.Mode"/> decides the mode (see <see cref="DefaultMode"/>); the
    ///     <see cref="Profile.Rules"/> and <see cref="Profile.Dictionary"/> changes of every
    ///     matching profile apply, in declaration order, with the later profile winning for a rule
    ///     both set.
    /// </remarks>
    public IList<Profile> Profiles { get; set; } = new List<Profile>();

    /// <summary>
    ///     Gets or sets the mechanical and advisory rule tuning. A <see langword="null"/> value is
    ///     treated as the defaults. YAML key: <c>rules</c>.
    /// </summary>
    public RulesConfig Rules { get; set; } = new();

    /// <summary>
    ///     Gets or sets the dictionary and vocabulary configuration; the defaults check the embedded
    ///     dictionary with word forms. A <see langword="null"/> value is treated as the defaults.
    ///     YAML key: <c>dictionary</c>.
    /// </summary>
    public DictionaryConfig Dictionary { get; set; } = new();

    /// <summary>
    ///     Gets the path or name the configuration was loaded from, used in messages; null when it
    ///     was built in code.
    /// </summary>
    internal string? SourcePath { get; private set; }

    /// <summary>
    ///     Loads a configuration from a YAML file.
    /// </summary>
    /// <param name="path">
    ///     Path of the <c>.ste100mark.yaml</c> file, absolute or relative to the current directory.
    ///     Must not be null or empty.
    /// </param>
    /// <returns>A new, fully populated configuration; an empty or comment-only file gives the defaults.</returns>
    /// <remarks>
    ///     Reads the file once. Relative paths inside the file are not resolved here; they resolve
    ///     against <see cref="LinterOptions.ConfigDirectory"/> when a <see cref="Linter"/> is
    ///     created (<see cref="Linter.FromConfigFile"/> sets it to the folder of this file).
    ///     Thread-safe: every call returns an independent instance.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or white space.</exception>
    /// <exception cref="LintConfigurationException">
    ///     The file does not exist, cannot be read, is not valid YAML, has a value of the wrong type,
    ///     or has an invalid profile glob. YAML parse errors carry <see cref="LintConfigurationException.Line"/>
    ///     and <see cref="LintConfigurationException.Column"/>.
    /// </exception>
    public static LintConfig FromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Load(path);
    }

    /// <summary>
    ///     Loads a configuration from a YAML file, reading it through a <see cref="DemaConsulting.FileScope.Scope"/>.
    /// </summary>
    /// <param name="scope">
    ///     The scope that resolves <paramref name="path"/> and reads the file. A contained scope refuses a path outside
    ///     its roots (absolute, with <c>..</c>, or through a link) and a hard-linked file. Must not be null. The caller
    ///     owns the scope; this method does not dispose it.
    /// </param>
    /// <param name="path">
    ///     Path of the <c>.ste100mark.yaml</c> file, absolute or relative to
    ///     <see cref="DemaConsulting.FileScope.Scope.BaseDirectory"/>. Must not be null or empty.
    /// </param>
    /// <returns>A new, fully populated configuration; an empty or comment-only file gives the defaults.</returns>
    /// <remarks>
    ///     Reads the file once, and only through <paramref name="scope"/>. Relative paths inside the file are not
    ///     resolved here; see <see cref="FromFile(string)"/>. Thread-safe as far as the scope is.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="scope"/> or <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or white space.</exception>
    /// <exception cref="LintConfigurationException">
    ///     The file does not exist, is refused by the scope, cannot be read, is not valid YAML, has a value of the
    ///     wrong type, or has an invalid profile glob.
    /// </exception>
    public static LintConfig FromFile(DemaConsulting.FileScope.Scope scope, string path)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Load(path, scope);
    }

    /// <summary>
    ///     Loads a configuration from YAML text.
    /// </summary>
    /// <param name="yaml">The YAML text of a <c>.ste100mark.yaml</c> file. Must not be null; an empty string gives the defaults.</param>
    /// <param name="sourceName">
    ///     An optional name for the text, used in error messages and in the
    ///     <see cref="LintConfigurationException.FilePath"/> of a failure; <see langword="null"/> for none.
    /// </param>
    /// <returns>A new, fully populated configuration.</returns>
    /// <remarks>
    ///     Reads no file. Pair it with <see cref="Linter.FromYaml"/> when relative dictionary and
    ///     glossary paths need a base directory. Thread-safe: every call returns an independent instance.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="yaml"/> is <see langword="null"/>.</exception>
    /// <exception cref="LintConfigurationException">
    ///     The text is not valid YAML, has a value of the wrong type, or has an invalid profile glob.
    /// </exception>
    public static LintConfig FromYaml(string yaml, string? sourceName = null)
    {
        ArgumentNullException.ThrowIfNull(yaml);
        var subject = sourceName is null ? "lint configuration YAML text" : $"lint configuration '{sourceName}'";
        return Parse(() => yaml, subject, sourceName);
    }

    /// <summary>
    ///     Loads and parses a lint configuration file, or returns an all-defaults configuration when
    ///     <paramref name="path"/> is <see langword="null"/> (no configuration file resolved).
    /// </summary>
    /// <param name="path">Resolved configuration file path, or <see langword="null"/>.</param>
    /// <returns>A fully populated <see cref="LintConfig"/>.</returns>
    /// <param name="scope">
    ///     The scope that reads the file, or <see langword="null"/> for a trusted scope at the working directory that
    ///     lasts for this call. The caller keeps ownership of a scope that it passes.
    /// </param>
    /// <exception cref="LintConfigurationException">
    ///     Thrown when <paramref name="path"/> is non-null but the file does not exist or is refused by the scope,
    ///     or its contents cannot be parsed as valid YAML matching the expected schema.
    /// </exception>
    internal static LintConfig Load(string? path, DemaConsulting.FileScope.Scope? scope = null)
    {
        // No configuration file resolved: the library still works with built-in defaults so that a
        // first-time user can lint Markdown without writing any configuration.
        if (path is null)
        {
            return new LintConfig();
        }

        var ownedScope = scope is null ? DemaConsulting.FileScope.Scope.Trusted() : null;
        try
        {
            var reader = scope ?? ownedScope!;
            bool exists;
            try
            {
                exists = reader.FileExists(path);
            }
            catch (Exception ex) when (ex is PathException or PathAccessException)
            {
                throw Refused(path, ex);
            }

            if (!exists)
            {
                throw new LintConfigurationException(
                    $"Lint configuration file '{path}' not found.", path, null, null, null);
            }

            return Parse(() => ReadText(reader, path), $"lint configuration file '{path}'", path);
        }
        finally
        {
            ownedScope?.Dispose();
        }
    }

    /// <summary>
    ///     Reads the text of a configuration file through a scope, reporting a refusal as a configuration error.
    /// </summary>
    /// <param name="scope">The scope that reads the file.</param>
    /// <param name="path">The path as written.</param>
    /// <returns>The file text.</returns>
    /// <exception cref="LintConfigurationException">The scope refuses the path.</exception>
    private static string ReadText(DemaConsulting.FileScope.Scope scope, string path)
    {
        try
        {
            return scope.ReadAllText(path);
        }
        catch (Exception ex) when (ex is PathException or PathAccessException)
        {
            throw Refused(path, ex);
        }
    }

    /// <summary>
    ///     Builds the error for a configuration file that the scope refuses.
    /// </summary>
    /// <param name="path">The path as written.</param>
    /// <param name="failure">The FileScope exception.</param>
    /// <returns>The configuration error.</returns>
    private static LintConfigurationException Refused(string path, Exception failure) =>
        new($"Lint configuration file '{path}' is refused: {failure.Message}", path, null, null, failure);

    /// <summary>
    ///     Reads and parses configuration YAML, binds it to the model, and compiles every profile glob.
    /// </summary>
    /// <param name="readYaml">Supplies the YAML text; called inside the error handling so read failures are reported like parse failures.</param>
    /// <param name="subject">Description of the source for messages.</param>
    /// <param name="sourcePath">Path or name of the source, or <see langword="null"/>.</param>
    /// <returns>The populated configuration.</returns>
    /// <exception cref="LintConfigurationException">The YAML cannot be read, parsed, or validated.</exception>
    private static LintConfig Parse(Func<string> readYaml, string subject, string? sourcePath)
    {
        // Kept outside the try block so the error handling can quote the line of a bad value
        string? yaml = null;
        try
        {
            yaml = readYaml();

            // An empty or comment-only document reads as null; treat it as all-defaults
            // rather than a null-reference failure downstream.
            var document = YamlLoader.Read(yaml, LintConfigYaml.Read) ?? new LintConfigYaml();
            var config = document.ToModel(sourcePath);
            config.SourcePath = sourcePath;
            config.CompileProfiles(subject);
            return config;
        }
        catch (Exception ex) when (ex is not LintConfigurationException)
        {
            // SharpYaml throws its own exception (YamlException and its subclasses) for parse errors, and
            // the binding of a value throws a YamlBindingException; wrapping gives the host a single
            // exception type to catch for all expected configuration failures, with the position when the
            // parser knows it.
            var position = ex as YamlException;
            (int Line, int Column)? where = position is null ? null : YamlLoader.PositionOf(position.Start);
            throw new LintConfigurationException(
                $"Failed to parse {subject}: {DescribeFailure(ex, where, yaml)}",
                sourcePath,
                where?.Line,
                where?.Column,
                ex);
        }
    }

    /// <summary>
    ///     Describes why configuration YAML failed to load, in a form that names the offending key and value.
    /// </summary>
    /// <remarks>
    ///     A value of the wrong type (an unknown enum name such as <c>glossary-mode: strict</c>, text where a
    ///     number is expected) is reported with the reason that the conversion gave, and the line of the YAML at
    ///     the reported position names the key, so both go into the message. Plain YAML syntax errors carry
    ///     their position after the reason and are not changed.
    /// </remarks>
    /// <param name="failure">The exception that stopped the load.</param>
    /// <param name="position">The one-based YAML position of the failure, or <see langword="null"/> when it has none.</param>
    /// <param name="yaml">The YAML text, or <see langword="null"/> when it could not be read.</param>
    /// <returns>The description of the failure.</returns>
    private static string DescribeFailure(Exception failure, (int Line, int Column)? position, string? yaml)
    {
        if (failure is not YamlBindingException binding || position is not { } at)
        {
            return YamlLoader.Describe(failure);
        }

        var where = $"line {at.Line}, column {at.Column}";

        // Quote the line of the bad value (trimmed and bounded) so that the key is named too
        var lines = yaml?.Split('\n');
        if (lines is not null && at.Line >= 1 && at.Line <= lines.Length)
        {
            var text = lines[at.Line - 1].Trim();
            where += $": '{(text.Length > MaxQuotedLineLength ? text[..MaxQuotedLineLength] + "..." : text)}'";
        }

        return $"{binding.Reason} ({where})";
    }

    /// <summary>
    ///     Compiles every profile glob now, so a malformed, empty, or rooted glob is reported here,
    ///     with the source named, instead of silently never matching.
    /// </summary>
    /// <param name="subject">Description of the source for messages.</param>
    /// <exception cref="LintConfigurationException">A profile glob is empty, rooted, or malformed.</exception>
    private void CompileProfiles(string subject)
    {
        foreach (var profile in Profiles)
        {
            try
            {
                profile.Compile();
            }
            catch (LintConfigurationException ex)
            {
                throw new LintConfigurationException($"Invalid profile in {subject}: {ex.Message}", SourcePath, null, null, ex);
            }
        }
    }

    /// <summary>
    ///     Creates a deep, independent copy of this configuration with every profile glob compiled,
    ///     so the copy can be shared by concurrent readers without any lazy writes.
    /// </summary>
    /// <returns>The copy.</returns>
    /// <exception cref="LintConfigurationException">A profile glob is empty, rooted, or malformed.</exception>
    internal LintConfig Snapshot()
    {
        var copy = new LintConfig
        {
            DefaultMode = DefaultMode,
            SourcePath = SourcePath,
            Include = [.. Include ?? []],
            Exclude = [.. Exclude ?? []]
        };

        copy.Rules.CopyFrom(Rules ?? new RulesConfig());
        copy.Dictionary.CopyFrom(Dictionary ?? new DictionaryConfig());

        var subject = SourcePath is null ? "the lint configuration" : $"lint configuration file '{SourcePath}'";
        foreach (var profile in Profiles ?? [])
        {
            try
            {
                copy.Profiles.Add(profile.Snapshot());
            }
            catch (LintConfigurationException ex)
            {
                throw new LintConfigurationException($"Invalid profile in {subject}: {ex.Message}", SourcePath, null, null, ex);
            }
        }

        return copy;
    }

    /// <summary>
    ///     Resolves the <see cref="LintMode"/> that applies to a specific file: the first
    ///     <see cref="Profiles"/> entry (in declaration order) that both matches the file's glob
    ///     and specifies a mode wins; profiles that only carry rule or dictionary deltas are skipped.
    /// </summary>
    /// <param name="relativeFilePath">File path relative to the base directory the profile globs are written against, with forward slashes.</param>
    /// <returns>The mode of the first matching profile that has one, or <see cref="DefaultMode"/>.</returns>
    internal LintMode ResolveMode(string relativeFilePath)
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
    ///     matching profile's <see cref="Profile.Rules"/> delta, in declaration order, on top of
    ///     the global <see cref="Rules"/>; later matching profiles win for a knob both set.
    /// </summary>
    /// <param name="relativeFilePath">File path relative to the base directory the profile globs are written against.</param>
    /// <returns>The effective rules for this file.</returns>
    internal RulesConfig ResolveRules(string relativeFilePath)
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
    ///     Resolves the dictionary allow and ignore terms that apply to a specific file by unioning
    ///     every matching profile's delta with the global lists.
    /// </summary>
    /// <param name="relativeFilePath">File path relative to the base directory the profile globs are written against.</param>
    /// <returns>Every term to treat as allowed for this file, case-insensitively de-duplicated.</returns>
    internal IReadOnlyCollection<string> ResolveAllowedTerms(string relativeFilePath)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddTerms(allowed, Dictionary.Allow);
        AddTerms(allowed, Dictionary.Ignore);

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
    ///     Identifies which profiles contribute phrase-scoped allowances to a file, so callers can
    ///     cache one resolved phrase set (and anything built from it) per distinct key.
    /// </summary>
    /// <param name="relativeFilePath">File path relative to the base directory the profile globs are written against.</param>
    /// <returns>
    ///     A key such as <c>"1,4"</c> (the zero-based indexes of the matching profiles that carry
    ///     allow-in-phrase entries; empty when only the global list applies).
    /// </returns>
    internal string ResolveAllowedPhraseKey(string relativeFilePath)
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
    ///     the global list with every matching profile's delta.
    /// </summary>
    /// <param name="relativeFilePath">File path relative to the base directory the profile globs are written against.</param>
    /// <returns>Every phrase within which a disallowed term match is suppressed for this file, case-insensitively de-duplicated.</returns>
    internal IReadOnlyCollection<string> ResolveAllowedPhrases(string relativeFilePath)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddTerms(allowed, Dictionary.AllowInPhrase);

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
    ///     Adds every term in <paramref name="terms"/> to <paramref name="target"/>.
    /// </summary>
    /// <param name="target">Set to add to.</param>
    /// <param name="terms">Terms to add.</param>
    private static void AddTerms(HashSet<string> target, IEnumerable<string> terms)
    {
        foreach (var term in terms)
        {
            target.Add(term);
        }
    }
}
