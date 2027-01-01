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

using System.Collections.Concurrent;
using DemaConsulting.FileScope;

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     Lints Markdown prose against the ASD-STE100 (Issue 9) rules: create one <see cref="Linter"/>
///     for a configuration, then lint Markdown strings or files with it as often as needed.
/// </summary>
/// <remarks>
///     <para>
///     <b>Creating a linter.</b> Use the constructor with a <see cref="LintConfig"/> built in code,
///     or one of the factory methods (<see cref="FromConfigFile"/>, <see cref="FromDirectory"/>,
///     <see cref="FromYaml"/>) to load a <c>.ste100mark.yaml</c>. The constructor does all the
///     configuration work: it copies the configuration, reads the dictionary, glossary, and
///     deprecated-terms files that the configuration names, and validates them, so a bad
///     configuration fails here with a <see cref="LintConfigurationException"/> and never later.
///     </para>
///     <para>
///     <b>Linting.</b> <see cref="Lint"/> checks one Markdown string. <see cref="LintFiles(IEnumerable{string}, string?, CancellationToken)"/>
///     checks the files that glob patterns select; <see cref="LintConfiguredFiles(string?, CancellationToken)"/>
///     checks the files that the configuration's <see cref="LintConfig.Include"/> and
///     <see cref="LintConfig.Exclude"/> lists select. Each call returns a <see cref="LintResult"/>;
///     use <see cref="DiagnosticReporter"/> to format it, and <see cref="LintResult.Outcome"/> to
///     decide whether a build passes.
///     </para>
///     <para>
///     <b>Thread safety and reuse.</b> A linter is immutable after construction: later edits to the
///     <see cref="LintConfig"/> or <see cref="LinterOptions"/> that were passed in have no effect,
///     and every method can be called concurrently from many threads on the same instance. Create
///     one linter per configuration and share it. The first dictionary check in the process loads
///     the part-of-speech data, which takes a noticeable fraction of a second and a few tens of
///     megabytes; later checks, on any linter, reuse it. Creating a linter for each file therefore
///     repeats the configuration and glossary work for nothing.
///     </para>
///     <para>
///     <b>Which mode applies.</b> A document is checked in one <see cref="LintMode"/>, chosen from its
///     display path: the <see cref="Profile.Mode"/> of the first profile, in declaration order, that
///     matches the path and has a mode, or else <see cref="LintConfig.DefaultMode"/>. The display path
///     is the <c>displayPath</c> of <see cref="Lint"/>, or, for files, the path relative to the base
///     directory of the run, written with forward slashes. A result does not report the mode; the
///     message of a <c>STE100-4.1</c> finding names it (for example "for procedure mode"). See
///     <see cref="LintConfig.DefaultMode"/> for the exact rule.
///     </para>
///     <para>
///     <b>Several calls, one decision.</b> Each lint call returns its own <see cref="LintResult"/>, and
///     there is no method that merges results. <see cref="LintResult"/> states the rule that gives the
///     pass or fail decision of the command-line tool for several results, and shows how to write one
///     report for several selections.
///     </para>
///     <para>
///     <b>Side effects.</b> The factory methods and the constructor read files (configuration,
///     dictionary, glossary, deprecated terms) and expand <c>${VAR}</c> references in glossary and
///     deprecated-terms paths from the environment. The file-linting methods read the selected
///     Markdown files. Every read goes through a <see cref="Scope"/>: the one in
///     <see cref="LinterOptions.Scope"/> when it is set, which a host can contain so that no file outside
///     its roots is read, else a trusted scope that reads any path. Nothing is ever written, and no
///     state outside the instance is changed. The process working directory is read only when a base
///     directory is omitted.
///     </para>
/// </remarks>
/// <example>
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     // Lint a string with a configuration built in code.
///     var config = new LintConfig { DefaultMode = LintMode.Procedure };
///     var linter = new Linter(config, new LinterOptions { Strict = true });
///     LintResult result = linter.Lint("Utilize the tool.", "docs/guide.md");
///     Console.WriteLine(DiagnosticReporter.Format(result));
///
///     // Lint the files of a project with its configuration file; reuse the linter.
///     var projectLinter = Linter.FromDirectory("C:/work/project");
///     LintResult files = projectLinter.LintConfiguredFiles("C:/work/project");
///     return files.IsSuccess ? 0 : (int)files.Outcome;
///     </code>
/// </example>
public sealed class Linter
{
    /// <summary>
    ///     Name used for a string that is linted without a display path.
    /// </summary>
    private const string DefaultDisplayPath = "document.md";

    /// <summary>
    ///     Maximum number of distinct explicit phrase sets whose index is kept; further distinct sets
    ///     are built per file without being cached, so memory stays bounded.
    /// </summary>
    private const int MaxCachedPhraseIndexes = 64;

    /// <summary>Private copy of the configuration, with every profile glob compiled.</summary>
    private readonly LintConfig _config;

    /// <summary>The options this linter was created with.</summary>
    private readonly LinterOptions _options;

    /// <summary>The project glossary, or <see langword="null"/> when the dictionary check is disabled.</summary>
    private readonly LintGlossary? _glossary;

    /// <summary>The merged dictionary, or <see langword="null"/> when the dictionary check is disabled.</summary>
    private readonly LintDictionary? _dictionary;

    /// <summary>The part-of-speech resolver used by the dictionary check.</summary>
    private readonly IPartOfSpeechResolver _resolver = PartOfSpeechResolver.Shared;

    /// <summary>Index of the multi-word approved glossary terms, or <see langword="null"/> when there are none.</summary>
    private readonly PhraseIndex? _glossaryPhrases;

    /// <summary>Indexes of explicit allow-in-phrase sets, keyed by the contributing-profile set.</summary>
    private readonly ConcurrentDictionary<string, PhraseIndex?> _phraseIndexes = new();

    /// <summary>Serializes the admission of a new entry into <see cref="_phraseIndexes"/>, so the size bound is strict.</summary>
    private readonly object _phraseIndexAdmission = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="Linter"/> class with the default
    ///     configuration (all rule defaults, the embedded dictionary) and default options.
    /// </summary>
    /// <remarks>
    ///     Equivalent to <c>new Linter(new LintConfig())</c>. Reads the process working directory
    ///     once, as the folder for relative dictionary paths (there are none in the defaults).
    ///     Thread-safe.
    /// </remarks>
    public Linter()
        : this(new LintConfig())
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="Linter"/> class for a configuration built in
    ///     code or loaded with <see cref="LintConfig.FromFile(string)"/> or <see cref="LintConfig.FromYaml"/>.
    /// </summary>
    /// <param name="config">The configuration. Must not be null. It is copied; later changes do not affect this linter.</param>
    /// <param name="options">
    ///     The run options, or <see langword="null"/> for the defaults. It is copied; later changes
    ///     do not affect this linter.
    /// </param>
    /// <remarks>
    ///     Reads the dictionary file, glossary files, and deprecated-terms files that
    ///     <paramref name="config"/> names, resolving relative paths against
    ///     <see cref="LinterOptions.ConfigDirectory"/> (the current directory when it is
    ///     <see langword="null"/>), and expands <c>${VAR}</c> references in glossary paths; the reads go through
    ///     <see cref="LinterOptions.Scope"/> when it is set, and a contained scope refuses a path outside its roots
    ///     and a <c>${VAR}</c> reference. All
    ///     validation happens here. The first construction that enables the dictionary check does
    ///     not itself load the part-of-speech data; the first lint does. Thread-safe: instances are
    ///     independent.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="config"/> is <see langword="null"/>.</exception>
    /// <exception cref="LintConfigurationException">
    ///     The configuration, dictionary, glossary, or deprecated-terms data is missing, malformed,
    ///     or inconsistent (for example a conflicting glossary term or an invalid profile glob).
    /// </exception>
    public Linter(LintConfig config, LinterOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(config);

        _options = Copy(options ?? new LinterOptions(), options?.ConfigDirectory);
        _config = config.Snapshot();

        var configDirectory = Path.GetFullPath(_options.ConfigDirectory ?? Directory.GetCurrentDirectory());
        var dictionaryConfig = _config.Dictionary;

        // The dictionary check as a whole is opt-out (dictionary.enabled: false), for projects that
        // want only the structural/mechanical STE100 checks enforced, without vocabulary
        // restrictions. The dictionary itself is only loaded when the check is enabled, so a project
        // that disables it is not required to supply (or license) any dictionary file.
        if (!dictionaryConfig.Enabled)
        {
            return;
        }

        using var ownedScope = _options.Scope is null ? CreateScope(configDirectory) : null;
        var configScope = _options.Scope ?? ownedScope!;

        // The project glossary (approved and deprecated terms) only feeds the dictionary check, so
        // it is loaded and validated only when that check is enabled.
        _glossary = LintGlossary.Load(_config, _config.SourcePath, configScope, configDirectory);
        _dictionary = LintDictionary.Load(_config, configDirectory, _glossary.Deprecated, configScope);
        _glossary.ValidateAgainst(_dictionary);
        if (_glossary.Tagging is not null)
        {
            _resolver = new PartOfSpeechResolver(_glossary.Tagging);
        }

        // Multi-word approved glossary terms and variants are implicit allow-in-phrase entries;
        // indexed once (no per-term regex), separate from the per-file configured phrases.
        _glossaryPhrases = _glossary is { Terms.Count: > 0 }
            ? new PhraseIndex(_glossary.GetAllowedPhrases())
            : null;
    }

    /// <summary>
    ///     Gets the options this linter was created with (a private copy).
    /// </summary>
    /// <remarks>
    ///     Reflects the effective values, including the <see cref="LinterOptions.ConfigDirectory"/>
    ///     that the factory methods set. Never <see langword="null"/>; thread-safe.
    /// </remarks>
    public LinterOptions Options => _options;

    /// <summary>
    ///     Creates a linter from a configuration file.
    /// </summary>
    /// <param name="path">
    ///     Path of the <c>.ste100mark.yaml</c> file, absolute or relative to the current directory.
    ///     Must not be null or empty.
    /// </param>
    /// <param name="options">
    ///     The run options, or <see langword="null"/> for the defaults. Its
    ///     <see cref="LinterOptions.ConfigDirectory"/> is replaced by the folder of the file, so
    ///     relative dictionary and glossary paths resolve against it.
    /// </param>
    /// <returns>A new linter.</returns>
    /// <remarks>
    ///     Reads the configuration file and every dictionary, glossary, and deprecated-terms file it
    ///     names, through <see cref="LinterOptions.Scope"/> when it is set (a relative <paramref name="path"/>
    ///     is then relative to the scope base folder). Thread-safe.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or white space.</exception>
    /// <exception cref="LintConfigurationException">
    ///     The file does not exist or is malformed, or the data it names is missing or inconsistent.
    /// </exception>
    public static Linter FromConfigFile(string path, LinterOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var ownedScope = options?.Scope is null ? Scope.Trusted() : null;
        var scope = options?.Scope ?? ownedScope!;
        var config = LintConfig.FromFile(scope, path);
        var directory = Path.GetDirectoryName(scope.Resolve(path)) ?? scope.BaseDirectory;
        return new Linter(config, Copy(options ?? new LinterOptions(), directory));
    }

    /// <summary>
    ///     Creates a linter from the <c>.ste100mark.yaml</c> in a folder, or from the defaults when
    ///     the folder has none.
    /// </summary>
    /// <param name="directory">The folder to look in; it also becomes the <see cref="LinterOptions.ConfigDirectory"/>. Must not be null or empty.</param>
    /// <param name="options">The run options, or <see langword="null"/> for the defaults.</param>
    /// <returns>A new linter.</returns>
    /// <remarks>
    ///     This is the discovery rule of the command-line tool: only the named folder is searched,
    ///     never its parents. A missing configuration file is not an error. Reads the configuration
    ///     file when it exists and every file it names, through <see cref="LinterOptions.Scope"/> when it is set.
    ///     Thread-safe.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="directory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or white space.</exception>
    /// <exception cref="LintConfigurationException">
    ///     The file exists but is malformed, or the data it names is missing or inconsistent, or the scope refuses a path.
    /// </exception>
    public static Linter FromDirectory(string directory, LinterOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        using var ownedScope = options?.Scope is null ? Scope.Trusted() : null;
        var scope = options?.Scope ?? ownedScope!;
        string fullDirectory;
        string configPath;
        bool exists;
        try
        {
            fullDirectory = scope.Resolve(directory);
            configPath = Path.Combine(fullDirectory, LintConfig.DefaultFileName);
            exists = scope.FileExists(configPath);
        }
        catch (Exception ex) when (ex is PathException or PathAccessException)
        {
            throw new LintConfigurationException(
                $"The folder '{directory}' is refused for the lint configuration: {ex.Message}", directory, null, null, ex);
        }

        var config = exists ? LintConfig.FromFile(scope, configPath) : new LintConfig();
        return new Linter(config, Copy(options ?? new LinterOptions(), fullDirectory));
    }

    /// <summary>
    ///     Creates a linter from YAML text and the folder that anchors its relative paths.
    /// </summary>
    /// <param name="yaml">The YAML text of a <c>.ste100mark.yaml</c> file. Must not be null; an empty string gives the defaults.</param>
    /// <param name="baseDirectory">
    ///     The folder against which relative dictionary, glossary, and deprecated-terms paths in the
    ///     YAML resolve; it becomes the <see cref="LinterOptions.ConfigDirectory"/>. Must not be null or empty.
    /// </param>
    /// <param name="options">The run options, or <see langword="null"/> for the defaults.</param>
    /// <returns>A new linter.</returns>
    /// <remarks>Reads every dictionary, glossary, and deprecated-terms file the YAML names. Thread-safe.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="yaml"/> or <paramref name="baseDirectory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="baseDirectory"/> is empty or white space.</exception>
    /// <exception cref="LintConfigurationException">
    ///     The YAML is malformed, or the data it names is missing or inconsistent.
    /// </exception>
    public static Linter FromYaml(string yaml, string baseDirectory, LinterOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(yaml);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);

        var config = LintConfig.FromYaml(yaml);
        return new Linter(config, Copy(options ?? new LinterOptions(), Path.GetFullPath(baseDirectory)));
    }

    /// <summary>
    ///     Lints one Markdown document held in memory.
    /// </summary>
    /// <param name="markdown">The Markdown text. Must not be null; an empty string is a valid, clean document.</param>
    /// <param name="displayPath">
    ///     The path reported in <see cref="Diagnostic.File"/> and matched against the globs of the
    ///     configuration's profiles, written relative to the project root (backslashes are changed to
    ///     forward slashes). The first profile that matches and has a mode decides the
    ///     <see cref="LintMode"/>, and every matching profile adds its rule and dictionary changes
    ///     (see <see cref="LintConfig.DefaultMode"/>); with no matching profile, or <see langword="null"/>
    ///     (which means <c>document.md</c>), the default mode and the global rules apply. It names the
    ///     document only; no file is read.
    /// </param>
    /// <returns>
    ///     The result for the one document. <see cref="LintResult.Files"/> holds the display path,
    ///     so <see cref="LintResult.NoFilesMatched"/> is always <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     Reads no file and changes no state; thread-safe. The first call that reaches the
    ///     dictionary check loads the part-of-speech data, which is slow compared with later calls.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="markdown"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="displayPath"/> is empty or white space.</exception>
    public LintResult Lint(string markdown, string? displayPath = null)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        if (displayPath is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(displayPath);
        }

        var path = (displayPath ?? DefaultDisplayPath).Replace('\\', '/');
        var diagnostics = new List<Diagnostic>();
        LintDocument(path, markdown, diagnostics);
        return new LintResult(diagnostics, [path], _options.AllowEmptySelection, _options.Strict, _options.ContextLines);
    }

    /// <summary>
    ///     Lints the files that glob patterns select, reading them from the file system.
    /// </summary>
    /// <param name="patterns">
    ///     One or more glob patterns, used as written and in order. A plain file path is a pattern
    ///     without wildcards. <c>*</c>, <c>**</c>, <c>?</c>, and <c>[...]</c> are wildcards; names are
    ///     compared ignoring case; a leading <c>!</c> excludes files and the last matching pattern
    ///     wins. These patterns replace the configuration's include and exclude lists. Must not be
    ///     null or empty.
    /// </param>
    /// <param name="baseDirectory">
    ///     The folder that anchors relative patterns, and the root against which display paths and
    ///     profile globs are written; <see langword="null"/> means the current directory.
    /// </param>
    /// <param name="cancellationToken">Cancels the run between files.</param>
    /// <returns>
    ///     The result for all selected files, in a deterministic order. A selection that matches no
    ///     file gives <see cref="LintResult.NoFilesMatched"/> unless
    ///     <see cref="LinterOptions.AllowEmptySelection"/> is set.
    /// </returns>
    /// <remarks>
    ///     Reads the selected files as text through <see cref="LinterOptions.Scope"/> when it is set, else through a
    ///     trusted scope for <paramref name="baseDirectory"/>, and reads the
    ///     process working directory when <paramref name="baseDirectory"/> is <see langword="null"/> and the options
    ///     have no scope. With a scope in the options, <paramref name="baseDirectory"/> must be <see langword="null"/>
    ///     or name the base folder of that scope. Links inside the tree are not entered unless a pattern names them. To use another
    ///     scope for one call, use <see cref="LintFiles(Scope, IEnumerable{string}, CancellationToken)"/>.
    ///     Thread-safe.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="patterns"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="patterns"/> is empty or has a null or empty item, or the options have a scope and
    ///     <paramref name="baseDirectory"/> names another folder than its base folder.
    /// </exception>
    /// <exception cref="LintConfigurationException">A pattern is malformed or refused by a contained scope, a file is refused, or part of the tree cannot be read.</exception>
    /// <exception cref="IOException">A selected file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">A selected file cannot be read for lack of permission.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public LintResult LintFiles(
        IEnumerable<string> patterns,
        string? baseDirectory = null,
        CancellationToken cancellationToken = default)
    {
        var list = RequirePatterns(patterns);
        var scope = SelectScope(baseDirectory, out var owned);
        using var ownedScope = owned;
        return LintSelection(scope, list, cancellationToken);
    }

    /// <summary>
    ///     Lints the files that glob patterns select, reading them through a caller-supplied
    ///     <see cref="Scope"/>.
    /// </summary>
    /// <param name="scope">
    ///     The scope that anchors relative patterns (at <see cref="Scope.BaseDirectory"/>), enumerates
    ///     the files, and reads them. A contained scope sandboxes the run: a pattern or file outside
    ///     the scope raises a <see cref="LintConfigurationException"/>. Must not be null. The linter
    ///     does not dispose it.
    /// </param>
    /// <param name="patterns">The glob patterns; see <see cref="LintFiles(IEnumerable{string}, string?, CancellationToken)"/>. Must not be null or empty.</param>
    /// <param name="cancellationToken">Cancels the run between files.</param>
    /// <returns>The result for all selected files.</returns>
    /// <remarks>
    ///     Display paths and profile globs are written relative to <see cref="Scope.BaseDirectory"/>.
    ///     This scope is used for this call instead of <see cref="LinterOptions.Scope"/>, so a host can read the
    ///     documents from the command line through a trusted scope while the files that the configuration names stay
    ///     confined. Thread-safe as far as the supplied scope is.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="scope"/> or <paramref name="patterns"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="patterns"/> is empty or has a null or empty item.</exception>
    /// <exception cref="LintConfigurationException">A pattern is malformed or refused by the scope, or part of the tree cannot be read.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public LintResult LintFiles(Scope scope, IEnumerable<string> patterns, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        var list = RequirePatterns(patterns);
        return LintSelection(scope, list, cancellationToken);
    }

    /// <summary>
    ///     Lints the files that the configuration's include and exclude lists select.
    /// </summary>
    /// <param name="baseDirectory">
    ///     The folder that anchors relative patterns, and the root against which display paths and
    ///     profile globs are written; <see langword="null"/> means the current directory.
    /// </param>
    /// <param name="cancellationToken">Cancels the run between files.</param>
    /// <returns>The result for all selected files; see <see cref="LintFiles(IEnumerable{string}, string?, CancellationToken)"/> for the empty-selection rule.</returns>
    /// <remarks>
    ///     The include patterns are used in order (<c>**/*.md</c> when the list is empty), followed
    ///     by every exclude pattern prefixed with <c>!</c>, so an excluded file stays excluded
    ///     whatever the includes are. Reads the selected files through <see cref="LinterOptions.Scope"/> when it is
    ///     set (then <paramref name="baseDirectory"/> must be <see langword="null"/> or name its base folder), else through a
    ///     trusted scope; thread-safe. With a scope in the options and no <paramref name="baseDirectory"/>, the patterns
    ///     are relative to the
    ///     <see cref="LinterOptions.ConfigDirectory"/> when it is set and is not the base folder of the scope, so the
    ///     files of a configuration in another folder are selected from that folder; the scope still decides whether
    ///     a path is allowed. When a <paramref name="baseDirectory"/> is given, it anchors the patterns whatever the
    ///     scope is, and so does the current directory without a scope in the options and without a base directory.
    /// </remarks>
    /// <exception cref="ArgumentException">The options have a scope and <paramref name="baseDirectory"/> names another folder than its base folder.</exception>
    /// <exception cref="LintConfigurationException">
    ///     An exclude pattern starts with <c>!</c>, a pattern is malformed or refused by a contained scope, a file is
    ///     refused, or part of the tree cannot be read.
    /// </exception>
    /// <exception cref="IOException">A selected file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">A selected file cannot be read for lack of permission.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public LintResult LintConfiguredFiles(string? baseDirectory = null, CancellationToken cancellationToken = default)
    {
        var scope = SelectScope(baseDirectory, out var owned);
        using var ownedScope = owned;

        // A base directory that the caller gave anchors the patterns (it is the base folder of the scope here); only
        // without one do the patterns of a configuration in another folder anchor at that folder.
        var patterns = BuildConfiguredPatterns(scope, baseDirectory is null && owned is null);
        return LintSelection(scope, patterns, cancellationToken);
    }

    /// <summary>
    ///     Lints the files that the configuration's include and exclude lists select, through a
    ///     caller-supplied <see cref="Scope"/>.
    /// </summary>
    /// <param name="scope">The scope that anchors the patterns, enumerates, and reads the files; see <see cref="LintFiles(Scope, IEnumerable{string}, CancellationToken)"/>. Must not be null.</param>
    /// <param name="cancellationToken">Cancels the run between files.</param>
    /// <returns>The result for all selected files.</returns>
    /// <remarks>Relative patterns are anchored at <see cref="LinterOptions.ConfigDirectory"/> when it is set and is not the base folder of the scope, as described for <see cref="LintConfiguredFiles(string?, CancellationToken)"/>. Thread-safe as far as the supplied scope is.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="scope"/> is <see langword="null"/>.</exception>
    /// <exception cref="LintConfigurationException">An exclude pattern starts with <c>!</c>, a pattern is malformed or refused by the scope, or part of the tree cannot be read.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public LintResult LintConfiguredFiles(Scope scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return LintSelection(scope, BuildConfiguredPatterns(scope, true), cancellationToken);
    }

    /// <summary>
    ///     Resolves an ordered list of glob patterns (including plain literal file paths, which are
    ///     simply patterns with no wildcard characters) to the matched absolute file paths.
    /// </summary>
    /// <remarks>
    ///     The list is handed to <see cref="PatternList"/> unchanged: a leading <c>!</c> marks an
    ///     exclusion, the last matching entry wins, and a path that no include pattern matches is
    ///     not selected. A missing folder or file is not an error and simply contributes no
    ///     matches. A folder or file that exists but cannot be read, and any path the scope
    ///     refuses, is an error, so that a run never silently checks fewer files than selected.
    ///     Diagnostics that only describe a normal outcome (no match, a link that was not
    ///     entered, a folder skipped as already visited) are ignored.
    /// </remarks>
    /// <param name="patterns">Ordered glob patterns (or plain literal file paths) to resolve.</param>
    /// <param name="scope">The scope that anchors relative patterns and enumerates files.</param>
    /// <returns>Matched absolute file paths, de-duplicated and in a deterministic order.</returns>
    /// <exception cref="LintConfigurationException">
    ///     A pattern is malformed or unusable, or part of the tree cannot be read.
    /// </exception>
    internal static List<string> ResolvePatterns(IReadOnlyList<string> patterns, Scope scope)
    {
        GlobResult result;
        try
        {
            result = scope.Glob(PatternList.Of(patterns));
        }
        catch (PathException ex)
        {
            throw new LintConfigurationException($"Invalid file pattern: {ex.Message}", ex);
        }

        var failure = result.Diagnostics.FirstOrDefault(d =>
            d.Kind is PathDiagnosticKind.Unreadable or PathDiagnosticKind.Refused);
        if (failure is not null)
        {
            throw new LintConfigurationException($"Cannot select files: {failure.Message}");
        }

        return result.Matches.Select(m => m.FullPath).ToList();
    }

    /// <summary>
    ///     Copies run options, replacing the configuration directory.
    /// </summary>
    /// <param name="source">The options to copy.</param>
    /// <param name="configDirectory">The configuration directory of the copy.</param>
    /// <returns>The copy.</returns>
    private static LinterOptions Copy(LinterOptions source, string? configDirectory) =>
        new()
        {
            ConfigDirectory = configDirectory,
            Scope = source.Scope,
            Strict = source.Strict,
            AllowEmptySelection = source.AllowEmptySelection,
            DetailedFindings = source.DetailedFindings,
            ContextLines = source.ContextLines
        };

    /// <summary>
    ///     Chooses the scope of a file method that takes no scope: the scope of the options when there is one, else a
    ///     trusted scope for the base directory.
    /// </summary>
    /// <param name="baseDirectory">The base directory argument of the caller, or <see langword="null"/> for the current directory.</param>
    /// <param name="owned">The scope that this method created and the caller must dispose, or <see langword="null"/> when the scope is the one of the options.</param>
    /// <returns>The scope to use.</returns>
    /// <exception cref="ArgumentException">
    ///     The options have a scope and <paramref name="baseDirectory"/> names another folder than its
    ///     <see cref="Scope.BaseDirectory"/>.
    /// </exception>
    /// <exception cref="LintConfigurationException">The base directory is not valid for a scope.</exception>
    private Scope SelectScope(string? baseDirectory, out Scope? owned)
    {
        owned = null;
        if (_options.Scope is { } optionsScope)
        {
            if (baseDirectory is not null && !IsSameFolder(baseDirectory, optionsScope.BaseDirectory))
            {
                throw new ArgumentException(
                    $"The base directory '{baseDirectory}' is not the base directory '{optionsScope.BaseDirectory}' of the scope in the options; pass null, or use the overload that takes a scope.",
                    nameof(baseDirectory));
            }

            return optionsScope;
        }

        owned = CreateScope(baseDirectory ?? Directory.GetCurrentDirectory());
        return owned;
    }

    /// <summary>
    ///     Decides whether two folder paths name the same folder, comparing the text with the case rule of the platform.
    /// </summary>
    /// <param name="first">The first folder.</param>
    /// <param name="second">The second folder.</param>
    /// <returns><see langword="true"/> when both name the same folder.</returns>
    internal static bool IsSameFolder(string first, string second) =>
        string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
            OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>
    ///     Creates a trusted scope rooted at a folder, reporting a folder problem as a configuration error.
    /// </summary>
    /// <param name="directory">The folder.</param>
    /// <returns>The scope; the caller disposes it.</returns>
    /// <exception cref="LintConfigurationException">The folder is not valid for a scope.</exception>
    private static Scope CreateScope(string directory)
    {
        try
        {
            return Scope.Trusted(Path.GetFullPath(directory));
        }
        catch (PathException ex)
        {
            throw new LintConfigurationException($"The base directory '{directory}' is not valid: {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Validates a pattern argument and copies it to a list.
    /// </summary>
    /// <param name="patterns">The patterns.</param>
    /// <returns>The patterns as a list.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="patterns"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">No pattern is given, or one is null or empty.</exception>
    private static List<string> RequirePatterns(IEnumerable<string> patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        var list = patterns.ToList();
        if (list.Count == 0 || list.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("At least one pattern is required and no pattern may be empty.", nameof(patterns));
        }

        return list;
    }

    /// <summary>
    ///     Builds the ordered pattern list from the configuration: the include patterns in order
    ///     (<c>**/*.md</c> when empty), followed by every exclude pattern prefixed with <c>!</c>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Because the exclusions come last and the last matching entry wins, an exclude pattern
    ///         always removes the files it matches. An exclude pattern that itself starts with <c>!</c> is
    ///         rejected, because it would otherwise silently become the exclusion of a literal name.
    ///     </para>
    ///     <para>
    ///         The patterns of a configuration are relative to the configuration folder when the patterns are selected
    ///         through a scope of the caller (the scope in the options, or a scope passed to the call) and the caller
    ///         gave no base directory: when the
    ///         <see cref="LinterOptions.ConfigDirectory"/> is set and is not the base folder of that scope, the entries
    ///         are anchored at it in the text with <see cref="FsPath.Resolve(string, string)"/>, before the scope judges
    ///         them; the decision to allow or refuse a path stays with the scope. A base directory that the caller gave
    ///         anchors the patterns instead, and so does the base directory of a scope that the linter created.
    ///     </para>
    /// </remarks>
    /// <param name="scope">The scope that selects the files.</param>
    /// <param name="anchorAtConfigDirectory">
    ///     <see langword="false"/> when the caller gave a base directory, or the scope was created for the base
    ///     directory of the call, which then anchors the patterns.
    /// </param>
    /// <returns>The ordered patterns.</returns>
    /// <exception cref="LintConfigurationException">An exclude pattern starts with <c>!</c>, or an entry is not valid.</exception>
    private List<string> BuildConfiguredPatterns(Scope scope, bool anchorAtConfigDirectory)
    {
        var anchor = anchorAtConfigDirectory
            && _options.ConfigDirectory is { } configured
            && !IsSameFolder(configured, scope.BaseDirectory)
                ? Path.GetFullPath(configured)
                : null;

        var patterns = _config.Include.Count > 0
            ? _config.Include.Select(include => AnchorPattern(include, anchor)).ToList()
            : [AnchorPattern(LintConfig.DefaultIncludePattern, anchor)];
        foreach (var exclude in _config.Exclude)
        {
            if (exclude.StartsWith('!'))
            {
                throw new LintConfigurationException(
                    $"The exclude pattern '{exclude}' starts with '!'. List the pattern without the '!'; every exclude entry is already an exclusion.");
            }

            patterns.Add("!" + AnchorPattern(exclude, anchor));
        }

        return patterns;
    }

    /// <summary>
    ///     Anchors one configured pattern at the configuration folder, keeping a leading <c>!</c> in front.
    /// </summary>
    /// <param name="pattern">The pattern as written in the configuration.</param>
    /// <param name="configDirectory">The configuration folder, or <see langword="null"/> to leave the pattern as written.</param>
    /// <returns>The pattern, anchored when a folder is given.</returns>
    /// <exception cref="LintConfigurationException">The pattern is not valid for a path.</exception>
    private static string AnchorPattern(string pattern, string? configDirectory)
    {
        if (configDirectory is null)
        {
            return pattern;
        }

        var negated = pattern.StartsWith('!');
        try
        {
            var anchored = FsPath.Resolve(configDirectory, negated ? pattern[1..] : pattern);
            return negated ? "!" + anchored : anchored;
        }
        catch (PathException ex)
        {
            throw new LintConfigurationException($"Invalid file pattern: {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Selects files with the patterns, lints each one, and builds the result.
    /// </summary>
    /// <param name="scope">The scope that anchors relative patterns and enumerates files.</param>
    /// <param name="patterns">The ordered patterns.</param>
    /// <param name="cancellationToken">Cancels the run between files.</param>
    /// <returns>The result.</returns>
    private LintResult LintSelection(
        Scope scope,
        IReadOnlyList<string> patterns,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var files = ResolvePatterns(patterns, scope);

        var diagnostics = new List<Diagnostic>();
        var relativePaths = new List<string>(files.Count);
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relativePath = Path.GetRelativePath(scope.BaseDirectory, file).Replace('\\', '/');
            relativePaths.Add(relativePath);
            LintDocument(relativePath, ReadFile(scope, file), diagnostics);
        }

        // A file selection that matches zero files is indistinguishable from a genuine clean pass
        // to a caller that only inspects the outcome (a typo'd glob or moved directory could
        // silently "pass" a CI job that verified nothing). The result records it as a distinct
        // failure unless the caller explicitly accepts an empty selection.
        return new LintResult(diagnostics, relativePaths, _options.AllowEmptySelection, _options.Strict, _options.ContextLines);
    }

    /// <summary>
    ///     Reads the text of a selected file through the scope, so a contained scope is enforced.
    /// </summary>
    /// <param name="scope">The scope the file was selected in.</param>
    /// <param name="file">The absolute path of the file.</param>
    /// <returns>The file text.</returns>
    /// <exception cref="LintConfigurationException">The scope refuses the file.</exception>
    private static string ReadFile(Scope scope, string file)
    {
        try
        {
            return scope.ReadAllText(file);
        }
        catch (Exception ex) when (ex is PathException or PathAccessException)
        {
            throw new LintConfigurationException($"Cannot read file '{file}': {ex.Message}", file, null, null, ex);
        }
    }

    /// <summary>
    ///     Runs the structural and dictionary checks over one document and appends the findings.
    /// </summary>
    /// <param name="relativePath">Display path of the document, relative to the project root.</param>
    /// <param name="content">The Markdown text.</param>
    /// <param name="diagnostics">Receives the findings.</param>
    private void LintDocument(string relativePath, string content, List<Diagnostic> diagnostics)
    {
        var mode = _config.ResolveMode(relativePath);
        var rules = _config.ResolveRules(relativePath);
        var segments = MarkdownProseExtractor.Extract(content);
        var allowedTerms = _config.ResolveAllowedTerms(relativePath);

        diagnostics.AddRange(StructuralRules.Evaluate(relativePath, segments, mode, rules, allowedTerms));

        if (_dictionary is null)
        {
            return;
        }

        var detailed = _options.DetailedFindings;
        var allowedPhrases = ResolvePhraseIndex(relativePath);
        var dictionaryAllowed = _glossary is { Terms.Count: > 0 }
            ? allowedTerms.Concat(_glossary.GetAllowedTerms()).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : allowedTerms;
        var findings = DictionaryChecker.Evaluate(
            relativePath, segments, _dictionary, dictionaryAllowed, allowedPhrases, _resolver, detailed, _glossaryPhrases);

        if (!detailed)
        {
            diagnostics.AddRange(findings);
            return;
        }

        // Turn the raw match evidence into the public detail, then drop the evidence so a result
        // does not keep the prose segments alive.
        var sourceLines = content.ReplaceLineEndings("\n").Split('\n');
        foreach (var finding in findings)
        {
            var detail = FindingDetail.Build(finding, sourceLines, _options.ContextLines);
            diagnostics.Add(finding with { Detail = detail, Evidence = null });
        }
    }

    /// <summary>
    ///     Returns the index of the explicit allow-in-phrase entries that apply to a file, building
    ///     it once per distinct contributing-profile set (see
    ///     <see cref="LintConfig.ResolveAllowedPhraseKey"/>) and reusing it for other files.
    /// </summary>
    /// <param name="relativePath">File path relative to the project root.</param>
    /// <returns>The index, or <see langword="null"/> when no explicit phrases apply.</returns>
    private PhraseIndex? ResolvePhraseIndex(string relativePath)
    {
        var key = _config.ResolveAllowedPhraseKey(relativePath);
        if (_phraseIndexes.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var phrases = _config.ResolveAllowedPhrases(relativePath);
        var index = phrases.Count > 0 ? new PhraseIndex(phrases) : null;

        // Admission is serialized so that concurrent runs cannot each pass the size check and
        // together exceed the bound; lookups above stay lock-free.
        lock (_phraseIndexAdmission)
        {
            if (_phraseIndexes.Count < MaxCachedPhraseIndexes)
            {
                _phraseIndexes.TryAdd(key, index);
            }
        }

        return index;
    }
}
