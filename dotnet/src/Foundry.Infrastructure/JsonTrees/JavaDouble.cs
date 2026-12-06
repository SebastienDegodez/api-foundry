using System.Globalization;

namespace Foundry.Infrastructure.JsonTrees;

/// <summary>Java's number text rules, which Jackson follows: <c>Double.toString</c>, <c>Double.parseDouble</c> and <c>NumberInput.parseAsLong</c>.</summary>
internal static class JavaDouble
{
    /// <summary>Java's <c>String.trim()</c>: every character up to the space.</summary>
    public static string Trimmed(string text) => text.Trim(Enumerable.Range(0, 33).Select(code => (char)code).ToArray());

    /// <summary>A real as a Java <c>(long)</c> cast: truncated, saturated, NaN being 0.</summary>
    public static long Truncated(double value) =>
        double.IsNaN(value) ? 0 : value >= long.MaxValue ? long.MaxValue : value <= long.MinValue ? long.MinValue : (long)value;

    /// <summary>Jackson's <c>NumberInput.parseAsLong</c>: an integer text, else a real text truncated, else the default.</summary>
    public static long AsLong(string text, long absent)
    {
        var trimmed = Trimmed(text);
        if (trimmed.Length == 0)
        {
            return absent;
        }
        var digits = trimmed[0] is '-' or '+' ? trimmed[1..] : trimmed;
        if (digits.Length != 0 && digits.All(char.IsAsciiDigit))
        {
            return long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : absent;
        }
        return TryParse(trimmed, out var real) ? Truncated(real) : absent;
    }

    /// <summary>
    /// <c>Double.parseDouble</c> of an already trimmed text: a sign, <c>NaN</c>, <c>Infinity</c> or decimal digits with an
    /// optional fraction, exponent and <c>f</c>/<c>d</c> suffix (hexadecimal floating point literals are not read).
    /// </summary>
    public static bool TryParse(string text, out double value)
    {
        var body = text.Length != 0 && text[0] is '-' or '+' ? text[1..] : text;
        var negative = text.StartsWith('-');
        value = 0;
        if (body is "NaN")
        {
            value = double.NaN;
            return true;
        }
        if (body is "Infinity")
        {
            value = negative ? double.NegativeInfinity : double.PositiveInfinity;
            return true;
        }
        var number = body.Length != 0 && body[^1] is 'f' or 'F' or 'd' or 'D' ? body[..^1] : body;
        if (!IsDecimal(number))
        {
            return false;
        }
        value = double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);
        value = negative ? -value : value;
        return true;
    }

    /// <summary>Java's <c>Double.toString</c> (shortest digits, at least one fraction digit, <c>E</c> notation outside 10^-3 to 10^7).</summary>
    public static string ToString(double value)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }
        if (double.IsInfinity(value))
        {
            return value > 0 ? "Infinity" : "-Infinity";
        }
        var sign = double.IsNegative(value) ? "-" : string.Empty;
        if (value == 0)
        {
            return sign + "0.0";
        }
        var (digits, point) = Digits(Math.Abs(value));
        return sign + (point is > -3 and <= 7 ? Plain(digits, point) : Scientific(digits, point));
    }

    private static bool IsDecimal(string number)
    {
        var mantissaEnd = number.IndexOfAny(['e', 'E']);
        var mantissa = mantissaEnd < 0 ? number : number[..mantissaEnd];
        var exponent = mantissaEnd < 0 ? null : number[(mantissaEnd + 1)..];
        var dot = mantissa.IndexOf('.');
        var whole = dot < 0 ? mantissa : mantissa[..dot];
        var fraction = dot < 0 ? string.Empty : mantissa[(dot + 1)..];
        var signed = exponent is { Length: > 0 } && exponent[0] is '-' or '+' ? exponent[1..] : exponent;
        return whole.All(char.IsAsciiDigit) && fraction.All(char.IsAsciiDigit) && whole.Length + fraction.Length != 0
            && (signed is null || (signed.Length != 0 && signed.All(char.IsAsciiDigit)));
    }

    /// <summary>The significant digits and the position of the decimal point before them (<c>0.DIGITS x 10^point</c>).</summary>
    private static (string Digits, int Point) Digits(double positive)
    {
        var (digits, point) = Split(positive.ToString("R", CultureInfo.InvariantCulture));
        if (digits.Length == 1)
        {
            // Java writes at least two digits and takes the closest: 4.9E-324, never 5E-324.
            var two = Split(positive.ToString("E1", CultureInfo.InvariantCulture));
            if (double.Parse(two.Digits + "E" + (two.Point - two.Digits.Length).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) == positive)
            {
                return two;
            }
        }
        return (digits, point);
    }

    private static (string Digits, int Point) Split(string written)
    {
        var exponentAt = written.IndexOf('E');
        var exponent = exponentAt < 0 ? 0 : int.Parse(written[(exponentAt + 1)..], CultureInfo.InvariantCulture);
        var mantissa = exponentAt < 0 ? written : written[..exponentAt];
        var dot = mantissa.IndexOf('.');
        var whole = dot < 0 ? mantissa : mantissa[..dot];
        var all = whole + (dot < 0 ? string.Empty : mantissa[(dot + 1)..]);
        var point = whole.Length + exponent;
        var significant = all.TrimStart('0');
        point -= all.Length - significant.Length;
        return (significant.TrimEnd('0'), point);
    }

    private static string Plain(string digits, int point) =>
        point <= 0 ? "0." + new string('0', -point) + digits
        : point >= digits.Length ? digits + new string('0', point - digits.Length) + ".0"
        : digits[..point] + "." + digits[point..];

    private static string Scientific(string digits, int point) =>
        digits[0] + "." + (digits.Length > 1 ? digits[1..] : "0") + "E" + (point - 1).ToString(CultureInfo.InvariantCulture);
}
