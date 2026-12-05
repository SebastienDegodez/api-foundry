using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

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
    /// <c>i</c> and U+0307 (combining dot above), as Java writes it, where .NET writes a lone <c>i</c>; and a word-final
    /// U+03A3 (a cased letter before it in its word, none after) is U+03C2 as in Java. Java finds the word with a
    /// <c>BreakIterator</c>; here a word is a run of letters, digits and marks, which agrees on ordinary text.
    /// </summary>
    public static string LowerCaseRoot(string text)
    {
        var lowered = new StringBuilder(text.Replace("\u0130", "i\u0307", StringComparison.Ordinal).ToLowerInvariant());
        foreach (var index in FinalSigmas(text))
        {
            lowered[index] = '\u03C2';
        }

        return lowered.ToString();
    }

    /// <summary>The positions, in the lowered text (U+0130 grows by one), of the capital sigmas that end their word.</summary>
    private static IEnumerable<int> FinalSigmas(string text) =>
        Enumerable.Range(0, text.Length).Where(index => text[index] == '\u03A3' && IsFinalSigma(text, index))
            .Select(index => index + text[..index].Count(character => character == '\u0130'));

    private static bool IsFinalSigma(string text, int index) =>
        text[..index].Reverse().TakeWhile(IsWordPart).Any(IsCased) && !text[(index + 1)..].TakeWhile(IsWordPart).Any(IsCased);

    private static bool IsWordPart(char character) => char.IsLetterOrDigit(character) || CharUnicodeInfo.GetUnicodeCategory(character) is
        UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    private static bool IsCased(char character) => char.IsUpper(character) || char.IsLower(character);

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
