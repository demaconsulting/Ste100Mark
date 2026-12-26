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
///     The exception thrown when a lint configuration, dictionary, glossary, deprecated-terms file,
///     profile glob, or file pattern is missing, malformed, or inconsistent.
/// </summary>
/// <remarks>
///     <para>
///     This is the one exception type a caller needs to catch for problems the user can correct:
///     a configuration file that does not exist or is not valid YAML, an unknown or ill-typed
///     key, a dictionary or glossary file that cannot be read or that conflicts with another
///     entry, an invalid profile glob, a malformed file pattern, and an undefined <c>${VAR}</c>
///     reference. The <see cref="Exception.Message"/> is a complete, human-readable sentence that a
///     host can show to the user unchanged. What it names depends on the failure:
///     </para>
///     <para>
///     A message names the file or the source of the configuration where the failure is tied to one: the path
///     of a file, or the <c>sourceName</c> given to <see cref="LintConfig.FromYaml"/>. A key is named where the
///     loader checks the key itself, for example <c>dictionary.glossary-file</c> that is neither a path nor
///     a list of paths, an unknown key of a glossary entry, a <c>pos</c> that is not a part of speech, or a
///     profile without a <c>glob</c>. A value of the wrong type in a configuration file (an unknown
///     <c>glossary-mode</c> or <c>default-mode</c> name, or text where a number is expected) is checked by the
///     YAML reader and not by the key: the message then has the cause, which names the value (for example
///     "Requested value 'strict' was not found."), the line and column, and the trimmed text of that
///     line of the YAML in quotes, which names the key (for example <c>glossary-mode: strict</c>). For a
///     value that is an item of a list, that line holds only the item. A YAML syntax error carries the
///     position in the message of the YAML reader. Only <see cref="FilePath"/>, <see cref="Line"/>, and
///     <see cref="Column"/> are structured; do not parse the message.
///     </para>
///     <para>
///     <see cref="FilePath"/>, <see cref="Line"/>, and <see cref="Column"/> are set when the
///     failing location is known. <see cref="FilePath"/> names the configuration, dictionary,
///     glossary, or deprecated-terms file that holds the problem, for a validation error as well as
///     for a parse error; <see cref="Line"/> and <see cref="Column"/> are set only when the YAML
///     reader reports a position (a parse error), not for a validation error of an entry. They are
///     <see langword="null"/> when the problem is not tied to one file position. When a lower-level
///     exception caused the failure, it is available through <see cref="Exception.InnerException"/>.
///     </para>
///     <para>
///     Failures that are not configuration problems keep their own types: an unreadable linted
///     file raises <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>, a null
///     argument raises <see cref="ArgumentNullException"/>, and a canceled run raises
///     <see cref="OperationCanceledException"/>. Instances are immutable and safe to share
///     across threads.
///     </para>
/// </remarks>
/// <example>
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     try
///     {
///         var linter = Linter.FromConfigFile("docs/.ste100mark.yaml");
///     }
///     catch (LintConfigurationException ex)
///     {
///         Console.Error.WriteLine($"{ex.FilePath}({ex.Line}): {ex.Message}");
///     }
///     </code>
/// </example>
public sealed class LintConfigurationException : Exception
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="LintConfigurationException"/> class with a
    ///     message.
    /// </summary>
    /// <param name="message">The message that describes the problem and names the offending file or key.</param>
    public LintConfigurationException(string message)
        : base(message)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="LintConfigurationException"/> class with a
    ///     message and the exception that caused it.
    /// </summary>
    /// <param name="message">The message that describes the problem and names the offending file or key.</param>
    /// <param name="innerException">The lower-level exception that caused this one, or <see langword="null"/>.</param>
    public LintConfigurationException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="LintConfigurationException"/> class with a
    ///     message and the location of the problem.
    /// </summary>
    /// <param name="message">The message that describes the problem and names the offending file or key.</param>
    /// <param name="filePath">The path of the file that holds the problem, or <see langword="null"/> when unknown.</param>
    /// <param name="line">The 1-based line of the problem, or <see langword="null"/> when unknown.</param>
    /// <param name="column">The 1-based column of the problem, or <see langword="null"/> when unknown.</param>
    /// <param name="innerException">The lower-level exception that caused this one, or <see langword="null"/>.</param>
    public LintConfigurationException(
        string message,
        string? filePath,
        int? line,
        int? column,
        Exception? innerException)
        : base(message, innerException)
    {
        FilePath = filePath;
        Line = line;
        Column = column;
    }

    /// <summary>
    ///     Gets the path of the configuration, dictionary, or glossary file that holds the problem,
    ///     or <see langword="null"/> when the problem is not tied to one file.
    /// </summary>
    public string? FilePath { get; }

    /// <summary>
    ///     Gets the 1-based line of the problem within <see cref="FilePath"/>, or
    ///     <see langword="null"/> when it is not known (only YAML parse errors carry a position).
    /// </summary>
    public int? Line { get; }

    /// <summary>
    ///     Gets the 1-based column of the problem within <see cref="FilePath"/>, or
    ///     <see langword="null"/> when it is not known.
    /// </summary>
    public int? Column { get; }
}
