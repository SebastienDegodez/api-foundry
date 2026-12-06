namespace Foundry.Domain.Proposal;

/// <summary>The lines of a text as <see cref="StringReader.ReadLine"/> reads them: cut at <c>\n</c>, <c>\r</c> or <c>\r\n</c>, no trailing empty line.</summary>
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
