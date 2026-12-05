namespace Foundry.Domain.Proposal;

/// <summary>Lines of a text as Java's <c>String.lines()</c> reads them: split on <c>\n</c>, <c>\r</c> or <c>\r\n</c>, no trailing empty line.</summary>
internal static class TextLines
{
    internal static IEnumerable<string> Of(string text)
    {
        using StringReader reader = new(text);
        while (reader.ReadLine() is { } line)
        {
            yield return line;
        }
    }
}
