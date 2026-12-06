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

using System.Text.RegularExpressions;
using DemaConsulting.Ste100Mark.Cli;

namespace DemaConsulting.Ste100Mark.Tests;

/// <summary>
///     Shared assertion for the root topic index printed by the <c>help</c> command.
/// </summary>
internal static class HelpIndexAssert
{
    /// <summary>
    ///     Asserts that the output holds the topic index: the <c>Help topics (&lt;tool&gt; help &lt;topic&gt;):</c>
    ///     header on its own line, then one row per root topic that starts with the topic id and has its
    ///     description after at least two spaces on the same line.
    /// </summary>
    /// <param name="output">The captured output of the help command.</param>
    internal static void ContainsTopicIndex(string output)
    {
        // The header is anchored to its own line so that the preamble cannot satisfy it
        var header = Regex.Escape($"Help topics ({HelpCommand.ToolName} help <topic>):");
        Assert.Matches($@"(?m)^{header}[ \t]*\r?$", output);

        // Horizontal whitespace only: an id and its description on different lines must not match
        foreach (var topic in HelpCommand.RootCardIds)
        {
            Assert.Matches($@"(?m)^[ \t]*{Regex.Escape(topic)}[ \t]{{2,}}\S", output);
        }
    }
}
