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
