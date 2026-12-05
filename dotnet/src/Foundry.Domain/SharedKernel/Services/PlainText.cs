using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Blank, strip and case-insensitive equality with the meaning the product had in Java (Character.isWhitespace,
/// String.strip, String.equalsIgnoreCase), so that a team's files are read the same way after the migration:
/// non-breaking spaces are text, not blank; U+001C to U+001F are blank.
/// </summary>
public static class PlainText
{
    public static bool IsBlank([NotNullWhen(false)] string? text) => text is null || text.All(IsSpace);

    /// <summary>
    /// <c>String.lines()</c>: the lines of a text, cut at <c>\n</c>, <c>\r</c> or <c>\r\n</c>, without the empty line a
    /// final terminator would leave (and none at all for an empty text).
    /// </summary>
    public static IReadOnlyList<string> Lines(string text)
    {
        var parts = text.Split(["\r\n", "\n", "\r"], StringSplitOptions.None);
        return parts[^1].Length == 0 ? parts[..^1] : parts;
    }

    public static string Strip(string text)
    {
        var start = 0;
        var end = text.Length;
        while (start < end && IsSpace(text[start]))
        {
            start++;
        }

        while (end > start && IsSpace(text[end - 1]))
        {
            end--;
        }

        return text[start..end];
    }

    /// <summary>
    /// <c>String.toLowerCase(Locale.ROOT)</c>: the invariant lower case, but U+0130 (capital I with dot above) is
    /// <c>i</c> and U+0307 (combining dot above), as Java writes it, where .NET writes a lone <c>i</c>. Java's final
    /// sigma (a word-final U+03A3 lowered to U+03C2, found with a word <c>BreakIterator</c>) is not followed: U+03C3 here.
    /// </summary>
    public static string LowerCaseRoot(string text) =>
        text.Replace("\u0130", "i\u0307", StringComparison.Ordinal).ToLowerInvariant();

    public static bool EqualsIgnoringCase(string left, string right) =>
        left.Length == right.Length && left.Zip(right).All(pair => SameLetter(pair.First, pair.Second));

    private static bool SameLetter(char left, char right) =>
        left == right
        || char.ToUpperInvariant(left) == char.ToUpperInvariant(right)
        || char.ToLowerInvariant(char.ToUpperInvariant(left)) == char.ToLowerInvariant(char.ToUpperInvariant(right));

    /// <summary>Java <c>Character.isWhitespace</c>: what <see cref="IsBlank"/> and <see cref="Strip"/> skip.</summary>
    public static bool IsSpace(char character) =>
        character is '\t' or '\n' or '\u000B' or '\f' or '\r' or (>= '\u001C' and <= '\u001F')
        || (IsSeparator(character) && character is not (' ' or ' ' or ' '));

    private static bool IsSeparator(char character) =>
        CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator
            or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
