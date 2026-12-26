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
///     The shared registry of every rule code the linter can emit, as constants a caller can compare
///     with <see cref="Diagnostic.RuleCode"/>.
/// </summary>
/// <remarks>
///     This registry only holds the code strings. <see cref="RuleCatalog"/> additionally holds each
///     code's title (its human-readable description), classification (official, mechanical, or
///     advisory), suggestion kind, and applicable modes. The default severity of each code and the
///     setting that changes it are in the table in the remarks of <see cref="RuleCatalog"/>. The
///     codes are stable identifiers: a code never changes meaning, so a
///     caller can store them in a baseline or suppression file. All members are constants and the
///     class is thread-safe.
/// </remarks>
public static class RuleCodes
{
    /// <summary>Sentence word-count limit (Rules 4.1, 8.4-8.7): <c>STE100-4.1</c>.</summary>
    public const string SentenceWordLimit = "STE100-4.1";

    /// <summary>No semicolons (Rule 8.1): <c>STE100-8.1</c>.</summary>
    public const string NoSemicolons = "STE100-8.1";

    /// <summary>No contractions (Rule 4.2): <c>STE100-4.2</c>.</summary>
    public const string NoContractions = "STE100-4.2";

    /// <summary>Dictionary and vocabulary enforcement (tool-defined mechanical check): <c>STE100-DICT</c>.</summary>
    public const string Dictionary = "STE100-DICT";

    /// <summary>Paragraph sentence-count cap (advisory heuristic): <c>STE100-ADV-PARA</c>.</summary>
    public const string AdvisoryParagraphLength = "STE100-ADV-PARA";

    /// <summary>Passive-voice detection (advisory heuristic): <c>STE100-ADV-PASSIVE</c>.</summary>
    public const string AdvisoryPassiveVoice = "STE100-ADV-PASSIVE";

    /// <summary>Perfect and modal-perfect tense detection (advisory heuristic): <c>STE100-ADV-COMPLEXVERB</c>.</summary>
    public const string AdvisoryComplexVerb = "STE100-ADV-COMPLEXVERB";

    /// <summary>The <c>-ing</c> form detection (advisory heuristic): <c>STE100-ADV-INGFORM</c>.</summary>
    public const string AdvisoryIngForm = "STE100-ADV-INGFORM";
}
