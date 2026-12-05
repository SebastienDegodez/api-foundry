namespace Foundry.Domain.Design;

/// <summary>
/// The escapes of a pattern: the classes <c>\d \w \s</c> and the literal characters; any other escaped letter or digit is
/// not read.
/// </summary>
internal static class PatternEscapes
{
    internal const string Digits = "0123456789";
    internal const string Word = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_";
    internal const string Alphanumeric = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    /// <summary>The characters of an escaped class: <c>\d</c>, <c>\w</c>, <c>\s</c>; null for any other escape.</summary>
    internal static string? Predefined(char escaped) => escaped switch
    {
        'd' => Digits,
        'w' => Word,
        's' => " ",
        _ => null,
    };

    /// <summary>The character an escape stands for: <c>\t</c>, <c>\n</c> or a symbol.</summary>
    internal static char Literal(char escaped)
    {
        if (!char.IsLetterOrDigit(escaped))
        {
            return escaped;
        }

        return escaped switch
        {
            't' => '\t',
            'n' => '\n',
            _ => throw new UnsupportedPatternException(),
        };
    }
}
