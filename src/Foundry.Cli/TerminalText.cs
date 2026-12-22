using System.Globalization;

namespace Foundry.Cli;

/// <summary>
/// A text Foundry did not write (the answer of a mock, a name of a contract), made safe to show in a terminal: what would
/// act on it (an escape sequence, a line break, a mark that turns the reading direction, half a surrogate pair) is shown
/// by its code, <c>\u001B</c>, never sent.
/// </summary>
internal static class TerminalText
{
    public static string Of(string text) => string.Concat(Written(text));

    private static IEnumerable<string> Written(string text)
    {
        for (var index = 0; index < text.Length; index += char.IsSurrogatePair(text, index) ? 2 : 1)
        {
            yield return char.IsSurrogatePair(text, index) ? Pair(text, index) : Acts(char.GetUnicodeCategory(text[index])) ? Code(text[index]) : text[index].ToString();
        }
    }

    private static string Pair(string text, int index) =>
        Acts(CharUnicodeInfo.GetUnicodeCategory(text, index)) ? Code(text[index]) + Code(text[index + 1]) : text.Substring(index, 2);

    private static bool Acts(UnicodeCategory category) => category is UnicodeCategory.Control or UnicodeCategory.Format
        or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or UnicodeCategory.Surrogate;

    private static string Code(char character) => "\\u" + ((int)character).ToString("X4", CultureInfo.InvariantCulture);
}
