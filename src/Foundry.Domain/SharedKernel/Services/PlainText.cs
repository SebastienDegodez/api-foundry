namespace Foundry.Domain.SharedKernel;

/// <summary>The lines of a text, as a team's files are read.</summary>
public static class PlainText
{
    /// <summary>
    /// The lines of a text, cut at <c>\n</c>, <c>\r</c> or <c>\r\n</c>, without the empty line a final terminator would
    /// leave (and none at all for an empty text).
    /// </summary>
    public static IReadOnlyList<string> Lines(string text)
    {
        var parts = text.Split(["\r\n", "\n", "\r"], StringSplitOptions.None);
        return parts[^1].Length == 0 ? parts[..^1] : parts;
    }
}
