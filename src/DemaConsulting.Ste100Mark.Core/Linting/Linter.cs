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
///     Orchestrates one end-to-end lint run: resolves configuration and the effective file set,
///     runs the structural and dictionary checks over each file, aggregates diagnostics, applies
///     <c>--strict</c> severity promotion for exit-code purposes, reports the results, and drives
///     the exit code of the host through <see cref="ILintRunContext"/>.
/// </summary>
/// <remarks>
///     This is the single entry point the command-line tool dispatches to; it is the
///     only unit in the <c>Linting</c> subsystem that the tool calls directly. The run inputs and
///     output channels come from the host through <see cref="ILintRunContext"/>.
/// </remarks>
internal static class Linter
{
    /// <summary>
    ///     Default include pattern used when neither positional glob arguments nor a configured
    ///     <c>include</c> list are available.
    /// </summary>
    private const string DefaultIncludePattern = "**/*.md";

    /// <summary>
    ///     Runs a full lint pass using the globs, configuration path, output format, and strict flag
    ///     carried on <paramref name="context"/>.
    /// </summary>
    /// <param name="context">Run inputs and output channels supplied by the host.</param>
    /// <remarks>
    ///     Configuration and dictionary loading failures (missing/invalid <c>--config</c> file,
    ///     missing/invalid dictionary file, malformed file pattern) are reported via
    ///     <see cref="ILintRunContext.WriteError"/> and cause a non-zero exit code; they do not throw
    ///     out of this method, so that the host's top-level exception handling is reserved for
    ///     genuinely unexpected failures. This method is the one place that captures the working
    ///     directory: it creates the trusted scope that anchors every relative pattern and passes
    ///     it down, so the rest of the run does not read the working directory.
    /// </remarks>
    public static void Run(ILintRunContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            using var workingScope = Scope.Trusted();
            RunCore(context, workingScope);
        }
        catch (InvalidOperationException ex)
        {
            // Configuration or dictionary loading failures are expected, user-correctable
            // problems; report them the same way as any other lint failure instead of letting
            // them propagate to the top-level unexpected-exception handling.
            context.WriteError(ex.Message);
        }
    }

    /// <summary>
    ///     Performs the actual lint pass; separated from <see cref="Run"/> so that configuration and
    ///     dictionary loading failures can be caught in one place.
    /// </summary>
    /// <param name="context">Run inputs and output channels supplied by the host.</param>
    /// <param name="workingScope">Scope rooted at the working directory.</param>
    private static void RunCore(ILintRunContext context, Scope workingScope)
    {
        var configPath = ResolveConfigPath(context.ConfigFile, workingScope);
        var config = LintConfig.Load(configPath);
        var configDirectory = configPath is null
            ? workingScope.BaseDirectory
            : Path.GetDirectoryName(Path.GetFullPath(configPath, workingScope.BaseDirectory)) ?? workingScope.BaseDirectory;
        using var configScope = Scope.Trusted(configDirectory);

        // The dictionary check as a whole is opt-out (dictionary.enabled: false), for projects that
        // want only the structural/mechanical STE100 checks enforced, without ASD-STE100 vocabulary
        // restrictions. The dictionary itself is only loaded when the check is enabled, so a project
        // that disables it is not required to supply (or license) any dictionary file.
        var dictionaryEnabled = config.Dictionary?.Enabled ?? true;

        // The project glossary (approved and deprecated terms) only feeds the dictionary check, so it
        // is loaded and validated only when that check is enabled.
        LintGlossary? glossary = null;
        LintDictionary? dictionary = null;
        IPartOfSpeechResolver resolver = PartOfSpeechResolver.Shared;
        if (dictionaryEnabled)
        {
            glossary = LintGlossary.Load(config, configPath, configScope);
            dictionary = LintDictionary.Load(config, configDirectory, glossary.Deprecated);
            glossary.ValidateAgainst(dictionary);
            if (glossary.Tagging is not null)
            {
                resolver = new PartOfSpeechResolver(glossary.Tagging);
            }
        }

        var files = ResolveFiles(context.Globs, config, workingScope);

        var diagnostics = new List<Diagnostic>();
        var details = new List<FindingDetail?>();
        var detailed = context.Format == OutputFormat.JsonDetailed;
        var relativePaths = new List<string>(files.Count);

        // Multi-word approved glossary terms and variants are implicit allow-in-phrase entries;
        // indexed once per run (no per-term regex), separate from the per-file configured phrases.
        var glossaryPhrases = glossary is { Terms.Count: > 0 }
            ? new PhraseIndex(glossary.GetAllowedPhrases())
            : null;

        // One index per distinct set of configured (allow-in-phrase) sources, shared by every file
        // that resolves to the same set.
        var phraseIndexes = new Dictionary<string, PhraseIndex?>();
        foreach (var file in files)
        {
            var relativePath = Path.GetRelativePath(workingScope.BaseDirectory, file).Replace('\\', '/');
            relativePaths.Add(relativePath);
            var content = File.ReadAllText(file);
            var mode = config.ResolveMode(relativePath);
            var rules = config.ResolveRules(relativePath);
            var segments = MarkdownProseExtractor.Extract(content);
            var allowedTerms = config.ResolveAllowedTerms(relativePath);

            var structural = StructuralRules.Evaluate(relativePath, segments, mode, rules, allowedTerms);
            diagnostics.AddRange(structural);
            details.AddRange(structural.Select(_ => (FindingDetail?)null));

            if (dictionary is not null)
            {
                var allowedPhrases = ResolvePhraseIndex(config, relativePath, phraseIndexes);
                var dictionaryAllowed = glossary is { Terms.Count: > 0 }
                    ? allowedTerms.Concat(glossary.GetAllowedTerms()).ToHashSet(StringComparer.OrdinalIgnoreCase)
                    : allowedTerms;
                var dictionaryFindings = DictionaryChecker.Evaluate(
                    relativePath, segments, dictionary, dictionaryAllowed, allowedPhrases, resolver, detailed, glossaryPhrases);
                diagnostics.AddRange(dictionaryFindings);
                var sourceLines = detailed
                    ? content.ReplaceLineEndings("\n").Split('\n')
                    : [];
                details.AddRange(dictionaryFindings.Select(d =>
                    detailed ? FindingDetail.Build(d, sourceLines, context.ContextLines) : null));
            }
        }

        // A file selection that matches zero files is indistinguishable from a genuine clean pass
        // to a caller that only inspects the exit code (a typo'd glob or moved directory could
        // silently "pass" a CI job that verified nothing). Treat it as a distinct failure unless
        // the caller has explicitly opted in to accepting an empty selection via --allow-empty.
        var noFilesMatched = files.Count == 0 && !context.AllowEmpty;

        DiagnosticReporter.Report(context, diagnostics, relativePaths, noFilesMatched, details);

        if (noFilesMatched)
        {
            if (context.Format.IsJson())
            {
                // Avoid emitting any additional text so the JSON document remains the only content
                // on the combined output stream (see DiagnosticReporter remarks).
                context.MarkNoFilesMatched();
            }
            else
            {
                context.WriteNoFilesMatchedError(
                    "Ste100Mark found no files to check; the file selection matched zero files.");
            }

            // Return early rather than falling through to the diagnostics-derived hasFailure logic
            // below: diagnostics is provably empty here (nothing was linted), so hasFailure would
            // always be false anyway, but an explicit early return keeps the two failure paths
            // textually separate and unambiguous for reviewers.
            return;
        }

        // Exit-code semantics: any error-severity finding always fails the build; under --strict,
        // warn-severity findings are promoted to fail the build too, but their reported severity
        // in the text/JSON output above is left untouched.
        var hasFailure = diagnostics.Any(d =>
            d.Severity == Severity.Error || (context.Strict && d.Severity == Severity.Warn));

        if (!hasFailure)
        {
            return;
        }

        if (context.Format.IsJson())
        {
            // Avoid emitting any additional text so the JSON document remains the only content on
            // the combined output stream (see DiagnosticReporter remarks).
            context.MarkFailure();
        }
        else
        {
            var errorCount = diagnostics.Count(d => d.Severity == Severity.Error);
            var warnCount = diagnostics.Count(d => d.Severity == Severity.Warn);
            var reason = context.Strict && errorCount == 0
                ? $"{warnCount} warning(s) promoted to errors by --strict"
                : $"{errorCount} error(s)";
            context.WriteError($"Ste100Mark found linting issues ({reason}).");
        }
    }

    /// <summary>
    ///     Maximum number of distinct explicit phrase sets whose index is kept for the run; further
    ///     distinct sets are built per file without being cached, so memory stays bounded.
    /// </summary>
    private const int MaxCachedPhraseIndexes = 64;

    /// <summary>
    ///     Returns the index of the explicit allow-in-phrase entries that apply to a file, building
    ///     it once per distinct contributing-source set (see
    ///     <see cref="LintConfig.ResolveAllowedPhraseKey"/>) and reusing it for other files.
    /// </summary>
    /// <param name="config">The resolved lint configuration.</param>
    /// <param name="relativePath">File path relative to the working directory.</param>
    /// <param name="cache">Per-run cache of indexes keyed by the contributing-source set.</param>
    /// <returns>The index, or <see langword="null"/> when no explicit phrases apply.</returns>
    private static PhraseIndex? ResolvePhraseIndex(
        LintConfig config,
        string relativePath,
        Dictionary<string, PhraseIndex?> cache)
    {
        var key = config.ResolveAllowedPhraseKey(relativePath);
        if (cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var phrases = config.ResolveAllowedPhrases(relativePath);
        var index = phrases.Count > 0 ? new PhraseIndex(phrases) : null;
        if (cache.Count < MaxCachedPhraseIndexes)
        {
            cache[key] = index;
        }

        return index;
    }

    /// <summary>
    ///     Resolves the configuration file path to load: an explicit <c>--config</c> value is
    ///     passed through as-is (so a missing explicit path is reported as an error by
    ///     <see cref="LintConfig.Load"/>); otherwise, <c>.ste100mark.yaml</c> in the current
    ///     directory is used only if it exists, and <see langword="null"/> is returned to mean
    ///     "use all defaults".
    /// </summary>
    /// <param name="configFileArgument">Value of <c>--config</c>, or <see langword="null"/>.</param>
    /// <param name="workingScope">Scope rooted at the working directory.</param>
    /// <returns>Resolved configuration file path, or <see langword="null"/>.</returns>
    private static string? ResolveConfigPath(string? configFileArgument, Scope workingScope)
    {
        if (configFileArgument is not null)
        {
            return configFileArgument;
        }

        var defaultPath = Path.Combine(workingScope.BaseDirectory, ".ste100mark.yaml");
        return File.Exists(defaultPath) ? defaultPath : null;
    }

    /// <summary>
    ///     Resolves the effective set of Markdown files to lint.
    /// </summary>
    /// <remarks>
    ///     When positional <paramref name="globs"/> are supplied, they entirely replace the
    ///     configuration's <c>include</c>/<c>exclude</c> patterns (mode, rules, and dictionary
    ///     configuration still apply) and are used as written, in order. Otherwise, one ordered
    ///     pattern list is built from the configuration: the <c>include</c> patterns in order
    ///     (<c>**/*.md</c> when empty), followed by every <c>exclude</c> pattern prefixed with
    ///     <c>!</c>. Because the exclusions come last and the last matching entry wins, an
    ///     <c>exclude</c> pattern always removes the files it matches, whatever the includes are.
    ///     An <c>exclude</c> pattern that itself starts with <c>!</c> is rejected, because it
    ///     would otherwise silently become the exclusion of a literal name. The list is resolved
    ///     by <see cref="ResolvePatterns"/> through the supplied <paramref name="scope"/>;
    ///     relative patterns are anchored at the scope base directory, and rooted patterns (a
    ///     drive letter, a UNC path, an extended-length path, or a POSIX absolute path) are
    ///     matched lexically, so their spelling follows the pattern rather than any symbolic link
    ///     alias of the folder. Names are compared ignoring case from the first wildcard on,
    ///     dot files and folders are matched like any other, and links inside the tree are not
    ///     entered unless a pattern names them.
    /// </remarks>
    /// <param name="globs">Positional glob arguments from the command line.</param>
    /// <param name="config">Resolved lint configuration.</param>
    /// <param name="scope">The scope that anchors relative patterns and enumerates files.</param>
    /// <returns>Matched absolute file paths, in the deterministic order of the scope.</returns>
    /// <exception cref="InvalidOperationException">
    ///     A pattern is malformed or unusable, or part of the tree cannot be read.
    /// </exception>
    private static List<string> ResolveFiles(IReadOnlyList<string> globs, LintConfig config, Scope scope)
    {
        List<string> patterns;
        if (globs.Count > 0)
        {
            patterns = [.. globs];
        }
        else
        {
            patterns = config.Include.Count > 0 ? [.. config.Include] : [DefaultIncludePattern];
            foreach (var exclude in config.Exclude)
            {
                if (exclude.StartsWith('!'))
                {
                    throw new InvalidOperationException(
                        $"The exclude pattern '{exclude}' starts with '!'. List the pattern without the '!'; every exclude entry is already an exclusion.");
                }

                patterns.Add("!" + exclude);
            }
        }

        return ResolvePatterns(patterns, scope);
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
    /// <exception cref="InvalidOperationException">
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
            throw new InvalidOperationException($"Invalid file pattern: {ex.Message}", ex);
        }

        var failure = result.Diagnostics.FirstOrDefault(d =>
            d.Kind is PathDiagnosticKind.Unreadable or PathDiagnosticKind.Refused);
        if (failure is not null)
        {
            throw new InvalidOperationException($"Cannot select files: {failure.Message}");
        }

        return result.Matches.Select(m => m.FullPath).ToList();
    }
}
