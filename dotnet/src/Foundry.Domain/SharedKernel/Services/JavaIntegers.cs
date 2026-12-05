using System.Globalization;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Whole numbers read as Java's <c>Integer.parseInt(text, radix)</c> reads them, so that a text the product accepted
/// (<c>+04A</c>, Arabic-Indic digits, fullwidth letters) is read the same way after the migration.
/// </summary>
public static class JavaIntegers
{
    private const long NegativeLimit = 1L << 31;

    /// <summary>
    /// <c>Integer.parseInt(text, radix)</c>: an optional <c>+</c> or <c>-</c>, then at least one digit, a digit being what
    /// <c>Character.digit(c, radix)</c> reads (Unicode decimal digits, ASCII and fullwidth Latin letters). A text Java refuses
    /// (empty, a lone sign, a bad digit, a value outside <c>int</c>) is a <see cref="FormatException"/>, Java's
    /// <c>NumberFormatException</c>.
    /// </summary>
    public static int ParseInt(string text, int radix)
    {
        var negative = text.StartsWith('-');
        var digits = text.StartsWith('-') || text.StartsWith('+') ? text[1..] : text;
        var magnitude = digits.Length == 0 ? throw new FormatException(text) : digits.Aggregate(0L, (sum, digit) => Accumulated(sum, digit, radix, text));
        return magnitude > int.MaxValue + (negative ? 1L : 0L)
            ? throw new FormatException(text)
            : (int)(negative ? -magnitude : magnitude);
    }

    /// <summary>The value of the digit in the radix, or -1: Java's <c>Character.digit(c, radix)</c>.</summary>
    public static int DigitValue(char digit, int radix) => Value(digit) is var value && value >= 0 && value < radix ? value : -1;

    private static long Accumulated(long sum, char digit, int radix, string text)
    {
        var value = DigitValue(digit, radix);
        return value < 0 || sum > NegativeLimit ? throw new FormatException(text) : (sum * radix) + value;
    }

    private static int Value(char digit) => digit switch
    {
        >= 'a' and <= 'z' => digit - 'a' + 10,
        >= 'A' and <= 'Z' => digit - 'A' + 10,
        >= 'ａ' and <= 'ｚ' => digit - 'ａ' + 10,
        >= 'Ａ' and <= 'Ｚ' => digit - 'Ａ' + 10,
        _ => CharUnicodeInfo.GetDecimalDigitValue(digit),
    };
}
