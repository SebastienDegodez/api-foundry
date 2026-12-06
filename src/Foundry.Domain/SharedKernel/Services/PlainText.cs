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
    /// <c>BreakIterator</c>; here a word is a run of letters (kana and ideographs apart), numbers, marks, dashes, connectors (<c>_</c>) and format characters, with <c>. ' "</c>
    /// inside it when a letter comes before and after, as the JDK 21 word iterator reads them (measured on every character
    /// of the BMP: <c>:</c>, <c>·</c> and <c>’</c> end a word there). Supplementary letters are not read.
    /// One pass over the text, whatever the number of sigmas.
    /// </summary>
    public static string LowerCaseRoot(string text)
    {
        var expanded = text.Replace("\u0130", "i\u0307", StringComparison.Ordinal);
        var lowered = new StringBuilder(expanded.ToLowerInvariant());
        foreach (var index in Words(expanded).SelectMany(word => FinalSigmas(expanded, word.Start, word.End)))
        {
            lowered[index] = '\u03C2';
        }

        return lowered.ToString();
    }

    /// <summary>The words of the text as ranges (<c>End</c> excluded); a character that is no part of a word is a range of its own.</summary>
    private static IEnumerable<(int Start, int End)> Words(string text)
    {
        var start = 0;
        while (start < text.Length)
        {
            var end = EndOfWord(text, start);
            yield return (start, end);
            start = end;
        }
    }

    private static int EndOfWord(string text, int start)
    {
        var end = start;
        while (end < text.Length && (IsWordPart(text[end]) || IsInsideWord(text, start, end)))
        {
            end++;
        }

        return Math.Max(end, start + 1);
    }

    /// <summary>Whether the character at <paramref name="index"/> is a full stop, apostrophe or quote between two letters (<c>ΑΣ.Β</c>), so a part of the word.</summary>
    private static bool IsInsideWord(string text, int start, int index) =>
        index > start && index + 1 < text.Length && text[index] is '.' or '\'' or '"'
        && char.IsLetter(text[index - 1]) && char.IsLetter(text[index + 1]);

    /// <summary>The capital sigma of the word that ends it: a cased letter before it, no other after (so the last cased letter of the word).</summary>
    private static IEnumerable<int> FinalSigmas(string text, int start, int end)
    {
        var cased = Enumerable.Range(start, end - start).Where(index => IsCased(text[index])).ToList();
        return cased.Count > 1 && text[cased[^1]] == '\u03A3' ? [cased[^1]] : [];
    }

    private static bool IsWordPart(char character) => !IsKanaOrIdeograph(character) && (char.IsLetterOrDigit(character) || character == '\u2027' || CharUnicodeInfo.GetUnicodeCategory(character) is
        UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark
        or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber or UnicodeCategory.DashPunctuation
        or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.Format);

    /// <summary>Kana and ideographs, each a word of its own for the JDK word iterator.</summary>
    private static bool IsKanaOrIdeograph(char character) =>
        character is '\u3005' or (>= '\u3041' and <= '\u3094') or '\u309D' or '\u309E' or (>= '\u30A1' and <= '\u30FA')
            or (>= '\u30FC' and <= '\u30FE') or (>= '\u4E00' and <= '\u9FA5') or (>= '\uF900' and <= '\uFA2D');

    private static bool IsCased(char character) =>
        char.IsUpper(character) || char.IsLower(character) || CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.TitlecaseLetter;

    /// <summary>
    /// <c>String.toUpperCase(Locale.ROOT)</c>: the invariant upper case, but a letter that Java writes as several
    /// (<c>ß</c> is <c>SS</c>, <c>ŉ</c> is <c>ʼN</c>, the ligatures and the Greek with iota subscript) is written as Java writes
    /// it (<see cref="UpperCaseExpansions"/>), and <c>ı</c> and <c>ſ</c> are <c>I</c> and <c>S</c> as in Java.
    /// </summary>
    public static string UpperCaseRoot(string text) =>
        string.Concat(text.Select(character => UpperCaseExpansions.Of.GetValueOrDefault(character) ?? character.ToString())).ToUpperInvariant();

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
