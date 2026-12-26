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

using DemaConsulting.Ste100Mark.Core.Linting;

namespace DemaConsulting.Ste100Mark.Core.Tests.Linting;

/// <summary>
///     Unit tests for the LintResult class and the LintOutcome values.
/// </summary>
public class LintResultTests
{
    /// <summary>
    ///     Creates one diagnostic with the given severity.
    /// </summary>
    /// <param name="severity">The severity.</param>
    /// <returns>The diagnostic.</returns>
    private static Diagnostic Finding(Severity severity) =>
        new("a.md", 1, null, "STE100-8.1", severity, "message", null);

    /// <summary>
    ///     Test that the counts are derived from the severities of the diagnostics.
    /// </summary>
    [Fact]
    public void LintResult_Counts_AreDerivedFromSeverities()
    {
        // Arrange / Act: two errors and one warning
        var result = new LintResult(
            [Finding(Severity.Error), Finding(Severity.Warn), Finding(Severity.Error)], ["a.md"], false, false, 2);

        // Assert
        Assert.Equal(2, result.ErrorCount);
        Assert.Equal(1, result.WarningCount);
        Assert.Equal(3, result.Diagnostics.Count);
    }

    /// <summary>
    ///     Test that the lists of a result are snapshots: changing the lists that were passed in
    ///     does not change the result, and the exposed lists cannot be changed through a cast.
    /// </summary>
    [Fact]
    public void LintResult_Lists_AreSnapshotsOfTheSuppliedLists()
    {
        // Arrange: a result built from lists the caller keeps
        var diagnostics = new List<Diagnostic> { Finding(Severity.Error) };
        var files = new List<string> { "a.md" };
        var result = new LintResult(diagnostics, files, false, false, 2);

        // Act: change the caller's lists afterwards
        diagnostics.Add(Finding(Severity.Warn));
        files.Add("b.md");

        // Assert: the result is unchanged and its lists are read-only
        Assert.Single(result.Diagnostics);
        Assert.Equal(["a.md"], result.Files);
        Assert.Equal(1, result.ErrorCount);
        Assert.Equal(0, result.WarningCount);
        Assert.Throws<NotSupportedException>(() => ((IList<Diagnostic>)result.Diagnostics).Add(Finding(Severity.Warn)));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)result.Files).Add("c.md"));
    }

    /// <summary>
    ///     Test the precedence of the outcome: an unaccepted empty selection first, then errors or
    ///     strict warnings, then success.
    /// </summary>
    [Theory]
    [InlineData(0, 0, 0, false, false, LintOutcome.NoFilesMatched)]
    [InlineData(0, 0, 0, true, false, LintOutcome.Success)]
    [InlineData(2, 1, 1, false, true, LintOutcome.Failed)]
    [InlineData(1, 1, 0, false, false, LintOutcome.Failed)]
    [InlineData(1, 0, 1, false, false, LintOutcome.Success)]
    [InlineData(1, 0, 1, false, true, LintOutcome.Failed)]
    [InlineData(1, 0, 0, false, true, LintOutcome.Success)]
    public void LintResult_Outcome_FollowsThePrecedenceRules(
        int files, int errors, int warnings, bool allowEmpty, bool strict, LintOutcome expected)
    {
        // Arrange: the diagnostics and files of the scenario
        var diagnostics = Enumerable.Repeat(Finding(Severity.Error), errors)
            .Concat(Enumerable.Repeat(Finding(Severity.Warn), warnings))
            .ToList();
        var checkedFiles = Enumerable.Range(0, files).Select(i => $"f{i}.md").ToList();

        // Act
        var result = new LintResult(diagnostics, checkedFiles, allowEmpty, strict, 2);

        // Assert
        Assert.Equal(expected, result.Outcome);
        Assert.Equal(expected == LintOutcome.Success, result.IsSuccess);
    }

    /// <summary>
    ///     Test that the outcome values equal the exit codes of the command-line tool.
    /// </summary>
    [Fact]
    public void LintOutcome_Values_EqualCommandLineExitCodes()
    {
        // Assert
        Assert.Equal(0, (int)LintOutcome.Success);
        Assert.Equal(1, (int)LintOutcome.Failed);
        Assert.Equal(2, (int)LintOutcome.NoFilesMatched);
    }
}
