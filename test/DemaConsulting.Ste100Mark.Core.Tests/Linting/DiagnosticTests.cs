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
///     Unit tests for the Diagnostic record.
/// </summary>
public class DiagnosticTests
{
    /// <summary>
    ///     Test that the citation list is a snapshot: changing the list that was passed in does not
    ///     change the diagnostic, and the exposed list cannot be changed through a cast.
    /// </summary>
    [Fact]
    public void Diagnostic_Citations_AreASnapshotOfTheSuppliedList()
    {
        // Arrange: a diagnostic built from a list the caller keeps
        var supplied = new List<DictionaryCitation> { new("start", "verb") };
        var diagnostic = new Diagnostic("doc.md", 1, null, "STE100-DICT", Severity.Error, "message", "start", supplied);

        // Act: change the caller's list afterwards
        supplied.Add(new DictionaryCitation("stop", "verb"));
        supplied[0] = new DictionaryCitation("begin", "verb");

        // Assert: the diagnostic keeps the original citations
        var citation = Assert.Single(diagnostic.Citations!);
        Assert.Equal(new DictionaryCitation("start", "verb"), citation);
        Assert.False(diagnostic.Citations is List<DictionaryCitation>);
        Assert.Throws<NotSupportedException>(() => ((IList<DictionaryCitation>)diagnostic.Citations!).Add(new DictionaryCitation("x", "noun")));
    }

    /// <summary>
    ///     Test that a diagnostic without citations keeps a null citation list.
    /// </summary>
    [Fact]
    public void Diagnostic_Citations_NullStaysNull()
    {
        // Act
        var diagnostic = new Diagnostic("doc.md", 1, null, "STE100-8.1", Severity.Error, "message", null);

        // Assert
        Assert.Null(diagnostic.Citations);
    }
}
