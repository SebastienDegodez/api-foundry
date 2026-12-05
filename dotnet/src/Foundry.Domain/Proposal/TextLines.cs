using System.Text.RegularExpressions;

namespace Foundry.Domain.Proposal;

/// <summary>Lines of a text as Java's <c>String.lines()</c> reads them: split on <c>\n</c>, <c>\r</c> or <c>\r\n</c>, no trailing empty line.</summary>
internal static class TextLines
{
    internal static IEnumerable<string> Of(string text)
    {
        string[] lines = Regex.Split(text, "\r\n|\r|\n");
        return lines[^1].Length == 0 ? lines[..^1] : lines;
    }
}
