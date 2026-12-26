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
///     Lints Markdown prose against ASD-STE100 (Issue 9) Simplified Technical English rules, in
///     process: build a configuration in code or load a <c>.ste100mark.yaml</c>, lint Markdown
///     strings or files, and format the findings as text or JSON.
/// </summary>
/// <remarks>
///     <para>
///     Start with <see cref="Linter"/>: create one instance per configuration, then call
///     <see cref="Linter.Lint"/> for a string or <see cref="Linter.LintFiles(IEnumerable{string}, string, CancellationToken)"/>
///     and <see cref="Linter.LintConfiguredFiles(string, CancellationToken)"/> for files. A
///     <see cref="Linter"/> is immutable and safe to share across threads, and the first dictionary check
///     in the process loads the part-of-speech data, so reuse the instance.
///     </para>
///     <para>
///     The configuration model is <see cref="LintConfig"/> with its section types
///     (<see cref="RulesConfig"/>, <see cref="Profile"/>, <see cref="DictionaryConfig"/>,
///     <see cref="GlossaryEntry"/>); everything the YAML file can say can also be said in code. The
///     run options (<see cref="LinterOptions"/>) hold strict mode, the empty-selection policy, and
///     detailed findings. A <see cref="LintResult"/> carries the <see cref="Diagnostic"/> list and the
///     <see cref="LintOutcome"/>, which equals the exit code of the <c>ste100mark</c> tool.
///     <see cref="DiagnosticReporter"/> writes the same text and JSON report as the tool.
///     <see cref="RuleCatalog"/> and <see cref="RuleCodes"/> describe the rules; the remarks of
///     <see cref="RuleCatalog"/> hold the table of every rule code with its default severity and the
///     setting that changes it. Every problem the
///     user can correct in a configuration, dictionary, or glossary raises a
///     <see cref="LintConfigurationException"/>.
///     </para>
///     <para>
///     Three questions that the types answer. Which mode applies to a file: the first matching profile that
///     has a mode, else the default mode (<see cref="LintConfig.DefaultMode"/>). How to combine several
///     results into one pass or fail decision and one report: <see cref="LintResult"/>. What a glossary file
///     and a deprecated-terms file look like: <see cref="DictionaryConfig"/>.
///     </para>
///     <para>
///     The type <see cref="PartOfSpeech"/> in this namespace has the same name as the
///     <c>DemaConsulting.PartOfSpeech</c> namespace of the part-of-speech package; refer to it by its
///     full name in a file that imports both.
///     </para>
/// </remarks>
/// <example>
///     <code language="csharp">
///     using DemaConsulting.Ste100Mark.Core.Linting;
///
///     // Configuration in code.
///     var config = new LintConfig { DefaultMode = LintMode.Procedure };
///     config.Include.Add("docs/**/*.md");
///     var linter = new Linter(config, new LinterOptions { Strict = true });
///
///     // Lint a string.
///     LintResult one = linter.Lint("Do not utilize the tool.", "docs/guide.md");
///
///     // Lint files, then report exactly as the command-line tool does.
///     LintResult all = linter.LintConfiguredFiles("C:/work/project");
///     Console.WriteLine(DiagnosticReporter.Format(all, new ReportOptions { Format = OutputFormat.Json }));
///     return (int)all.Outcome;
///     </code>
/// </example>
internal static class NamespaceDoc
{
}
