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

namespace DemaConsulting.Ste100Mark.Core.Linting;

/// <summary>
///     The run options of a <see cref="Linter"/>: the settings that are not part of the
///     <c>.ste100mark.yaml</c> configuration (strict mode, the empty-selection policy, detailed
///     findings, and the folder for relative configuration paths).
/// </summary>
/// <remarks>
///     All properties are init-only, so an instance is immutable once created and safe to share
///     across threads. A <see cref="Linter"/> keeps its own copy.
/// </remarks>
/// <example>
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     var options = new LinterOptions { Strict = true, DetailedFindings = true, ContextLines = 3 };
///     var linter = Linter.FromDirectory("C:/work/project", options);
///     </code>
/// </example>
public sealed class LinterOptions
{
    /// <summary>
    ///     The default value of <see cref="ContextLines"/>.
    /// </summary>
    public const int DefaultContextLines = 2;

    /// <summary>
    ///     The largest accepted value of <see cref="ContextLines"/>.
    /// </summary>
    public const int MaxContextLines = 10;

    /// <summary>
    ///     The backing field of <see cref="ContextLines"/>.
    /// </summary>
    private readonly int _contextLines = DefaultContextLines;

    /// <summary>
    ///     Gets the folder against which relative dictionary, glossary, and deprecated-terms paths
    ///     of the configuration resolve; <see langword="null"/> (the default) means the process
    ///     working directory at the time the <see cref="Linter"/> is created.
    /// </summary>
    /// <remarks>
    ///     <see cref="Linter.FromConfigFile"/>, <see cref="Linter.FromDirectory"/>, and
    ///     <see cref="Linter.FromYaml"/> set it themselves and replace any value given here.
    /// </remarks>
    public string? ConfigDirectory { get; init; }

    /// <summary>
    ///     Gets the <see cref="DemaConsulting.FileScope.Scope"/> through which the <see cref="Linter"/> reads every
    ///     file; <see langword="null"/> (the default) means a trusted scope that the linter creates for each call,
    ///     which reads any path, as earlier versions did.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///     A contained scope (<c>Scope.Contained</c>) confines the whole run. The linter reads through it the
    ///     configuration file that <see cref="Linter.FromConfigFile"/> and <see cref="Linter.FromDirectory"/> load,
    ///     the dictionary, glossary, and deprecated-terms files that the configuration names, the files that the
    ///     include and exclude lists select, and the documents: a path outside the roots (absolute, with
    ///     <c>..</c>, or through a link), a hard-linked file, and a <c>${VAR}</c> reference in a glossary or
    ///     deprecated-terms path are refused with a <see cref="LintConfigurationException"/> that names the path.
    ///     An explicit scope that is passed to <see cref="Linter.LintFiles(DemaConsulting.FileScope.Scope, IEnumerable{string}, CancellationToken)"/>
    ///     or <see cref="Linter.LintConfiguredFiles(DemaConsulting.FileScope.Scope, CancellationToken)"/> is used
    ///     for that call instead of this one.
    ///     </para>
    ///     <para>
    ///     The caller owns the scope: the linter never disposes it, and a linter that is used after the caller
    ///     disposed the scope raises <see cref="ObjectDisposedException"/>. Relative paths of the configuration still
    ///     resolve against <see cref="ConfigDirectory"/>, and relative patterns of the file methods against
    ///     <see cref="DemaConsulting.FileScope.Scope.BaseDirectory"/>.
    ///     </para>
    /// </remarks>
    public DemaConsulting.FileScope.Scope? Scope { get; init; }

    /// <summary>
    ///     Gets a value indicating whether <see cref="Severity.Warn"/> findings fail the run.
    ///     Default <see langword="false"/>.
    /// </summary>
    /// <remarks>
    ///     Strict mode only changes <see cref="LintResult.Outcome"/> and
    ///     <see cref="LintResult.IsSuccess"/>. The severity of each <see cref="Diagnostic"/> and the
    ///     text and JSON reports are not changed.
    /// </remarks>
    public bool Strict { get; init; }

    /// <summary>
    ///     Gets a value indicating whether a file selection that matches no file is accepted.
    ///     Default <see langword="false"/>: an empty selection gives
    ///     <see cref="LintOutcome.NoFilesMatched"/>, so a mistyped glob cannot silently pass a build.
    /// </summary>
    public bool AllowEmptySelection { get; init; }

    /// <summary>
    ///     Gets a value indicating whether dictionary findings carry <see cref="Diagnostic.Detail"/>
    ///     (evidence for the <see cref="OutputFormat.JsonDetailed"/> report). Default
    ///     <see langword="false"/>.
    /// </summary>
    /// <remarks>Collecting the evidence costs extra time and memory for each dictionary finding.</remarks>
    public bool DetailedFindings { get; init; }

    /// <summary>
    ///     Gets the number of source lines reported before and after a finding in
    ///     <see cref="Diagnostic.Detail"/>, from 0 to <see cref="MaxContextLines"/>. Default
    ///     <see cref="DefaultContextLines"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 0 or above <see cref="MaxContextLines"/>.</exception>
    public int ContextLines
    {
        get => _contextLines;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxContextLines);
            _contextLines = value;
        }
    }
}
