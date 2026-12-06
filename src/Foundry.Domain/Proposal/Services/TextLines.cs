namespace Foundry.Domain.Proposal;

/// <summary>The lines of a text, cut at <c>\n</c>, <c>\r</c> or <c>\r\n</c>: a final line break leaves no empty line.</summary>
internal static class TextLines
{
    internal static IEnumerable<string> Of(string text)
    {
        string[] lines = text.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
        return lines[^1].Length == 0 ? lines[..^1] : lines;
    }
}
