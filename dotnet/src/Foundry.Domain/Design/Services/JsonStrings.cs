using System.Globalization;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Writes a text as a JSON string and reads one back.</summary>
internal static class JsonStrings
{
    private const int UnicodeDigits = 4;
    private const int HexRadix = 16;

    /// <summary>The text between quotes, its quotes and backslashes escaped, its controls as <c>\u00XX</c>.</summary>
    internal static string Quoted(string text) => "\"" + string.Concat(text.Select(Escaped)) + "\"";

    /// <summary>The text a JSON string holds, its escapes read.</summary>
    internal static string Unquoted(string quoted)
    {
        var text = new StringBuilder();
        var index = 1;
        while (index < quoted.Length - 1)
        {
            index = AppendCharacter(quoted, index, text);
        }

        return text.ToString();
    }

    private static string Escaped(char character) => character switch
    {
        '"' or '\\' => "\\" + character,
        < ' ' => "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture),
        _ => character.ToString(),
    };

    /// <summary>Appends the character, or the escape, at the index; the next index.</summary>
    private static int AppendCharacter(string quoted, int index, StringBuilder text)
    {
        var character = quoted[index];
        if (character != '\\')
        {
            text.Append(character);
            return index + 1;
        }

        var escaped = quoted[index + 1];
        if (escaped == 'u')
        {
            var digits = quoted[(index + 2)..(index + 2 + UnicodeDigits)];
            text.Append(unchecked((char)JavaIntegers.ParseInt(digits, HexRadix)));
            return index + 2 + UnicodeDigits;
        }

        text.Append(Unescaped(escaped));
        return index + 2;
    }

    private static char Unescaped(char escaped) => escaped switch
    {
        'n' => '\n',
        't' => '\t',
        'r' => '\r',
        'b' => '\b',
        'f' => '\f',
        _ => escaped,
    };
}
