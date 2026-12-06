using System.Text.RegularExpressions;
using Foundry.Infrastructure.Shared.Yaml;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// When Jackson's YAML generator quotes a name or a text, with <c>MINIMIZE_QUOTES</c> and
/// <c>ALWAYS_QUOTE_NUMBERS_AS_STRINGS</c> on and its default <c>StringQuotingChecker</c> (jackson-dataformat-yaml 2.21): a
/// reserved word or a leading <c>~</c>, a sign, a point or a digit makes a name quoted; a reserved word, a character of
/// <c>[]{},</c>, a <c>#</c> after a blank or a <c>:</c> before one makes a text quoted, so does a text that reads as a number;
/// a text on several lines is a literal block, and an empty text is quoted.
/// </summary>
internal static partial class JacksonQuoting
{
    private static readonly HashSet<string> ReservedWords =
    [
        "false", "False", "FALSE", "n", "N", "no", "No", "NO", "null", "Null", "NULL", "on", "On", "ON", "off", "Off", "OFF",
        "true", "True", "TRUE", "y", "Y", "yes", "Yes", "YES",
    ];

    public static bool NeedsQuotesAsName(string name) =>
        Reserved(name) || StartsLikeNumber(name) || name.Any(character => character < ' ');

    /// <summary>How a text value is written: <c>writeString</c> with <c>MINIMIZE_QUOTES</c>.</summary>
    public static ScalarStyle StyleOfText(string text)
    {
        if (text.Length == 0)
        {
            return ScalarStyle.DoubleQuoted;
        }

        if (text.Contains('\n', StringComparison.Ordinal))
        {
            return ScalarStyle.Literal;
        }

        return Reserved(text) || HasQuotableCharacter(text) || LooksLikeNumber(text) ? ScalarStyle.DoubleQuoted : ScalarStyle.Plain;
    }

    private static bool Reserved(string text) =>
        text.Length == 0 || text[0] == '~' || (text[0] is 'F' or 'N' or 'O' or 'T' or 'Y' or 'f' or 'n' or 'o' or 't' or 'y' && ReservedWords.Contains(text));

    private static bool StartsLikeNumber(string text) => text.Length > 0 && text[0] is '+' or '-' or '.' or (>= '0' and <= '9');

    private static bool HasQuotableCharacter(string text)
    {
        for (var at = 0; at < text.Length; at++)
        {
            var quotable = text[at] switch
            {
                '[' or ']' or '{' or '}' or ',' => true,
                '#' => at == 0 || text[at - 1] is ' ' or '\t',
                ':' => at == text.Length - 1 || text[at + 1] is ' ' or '\t',
                _ => false,
            };
            if (quotable)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Jackson's <c>_looksLikeYAMLNumber</c>: a sign, a point or a digit first, no colon, and a number by one of three patterns.</summary>
    private static bool LooksLikeNumber(string text) =>
        StartsLikeNumber(text) && !text.Contains(':', StringComparison.Ordinal)
        && (PlainNumber().IsMatch(text) || JacksonYamlScalars.IntPattern().IsMatch(text) || JacksonYamlScalars.FloatPattern().IsMatch(text));

    [GeneratedRegex(@"\A[+-]?[0-9]*(\.[0-9]*)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex PlainNumber();
}
