namespace Foundry.Domain.Catalogue;

/// <summary>The start of a text too long for its reader.</summary>
internal static class TextCut
{
    /// <summary>Its first <paramref name="most"/> characters, one fewer rather than half of a character written in two; the whole of a shorter text.</summary>
    internal static string CutAfter(this string text, int most)
    {
        if (text.Length <= most)
        {
            return text;
        }

        return text[..(char.IsHighSurrogate(text[most - 1]) ? most - 1 : most)];
    }
}
