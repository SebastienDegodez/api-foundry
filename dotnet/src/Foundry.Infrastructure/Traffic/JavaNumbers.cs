using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// The numbers of an OTLP attribute written and read as the Java reception did (<c>String.valueOf(double)</c>,
/// <c>Long.parseLong</c>, <c>Double.parseDouble</c> of JDK 21), so that a span attribute holds the very text it held in
/// Java: <c>4.5</c>, <c>200.0</c>, <c>1.0E7</c>, <c>NaN</c>.
/// </summary>
internal static partial class JavaNumbers
{
    private const double PlainFrom = 1e-3;
    private const double PlainBelow = 1e7;

    /// <summary>
    /// <c>Double.toString</c>: the shortest decimal that reads back as the double (two digits when one would do, the
    /// closest), plain between 10⁻³ and 10⁷, else in computerized scientific notation (<c>1.0E-5</c>).
    /// </summary>
    public static string Text(double value)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "Infinity" : "-Infinity";
        }

        if (value == 0)
        {
            return double.IsNegative(value) ? "-0.0" : "0.0";
        }

        var (digits, exponent) = Shortest(Math.Abs(value));
        var sign = value < 0 ? "-" : string.Empty;
        var magnitude = Math.Abs(value);
        return sign + (magnitude is >= PlainFrom and < PlainBelow ? Plain(digits, exponent) : Scientific(digits, exponent));
    }

    /// <summary>
    /// <c>Long.parseLong</c>: an optional sign then decimal digits of any script (<c>Character.digit</c>), within the range
    /// of a long; none otherwise.
    /// </summary>
    public static long? ParseLong(string text)
    {
        var start = text.Length > 0 && text[0] is '+' or '-' ? 1 : 0;
        if (text.Length == start)
        {
            return null;
        }

        // Java's accumulation: negatively, so that the minimum fits, each step checked before it overflows.
        var negative = text[0] == '-';
        var limit = negative ? long.MinValue : -long.MaxValue;
        var multiplyMinimum = limit / 10;
        long value = 0;
        for (var index = start; index < text.Length; index++)
        {
            var character = text[index];
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.DecimalDigitNumber || value < multiplyMinimum)
            {
                return null;
            }

            var digit = CharUnicodeInfo.GetDecimalDigitValue(character);
            value *= 10;
            if (value < limit + digit)
            {
                return null;
            }

            value -= digit;
        }

        return negative ? value : -value;
    }

    /// <summary>
    /// <c>Double.parseDouble</c>: trimmed of control characters and spaces, <c>NaN</c>, <c>Infinity</c>, a decimal with an
    /// optional exponent or a hexadecimal with its binary exponent, each with an optional sign and an optional
    /// <c>f</c>/<c>d</c> suffix; none otherwise.
    /// </summary>
    public static double? ParseDouble(string text)
    {
        var trimmed = text.Trim(Enumerable.Range(0, ' ' + 1).Select(code => (char)code).ToArray());
        var special = SpecialPattern().Match(trimmed);
        if (special.Success)
        {
            return special.Groups["nan"].Success ? double.NaN
                : special.Groups["sign"].Value == "-" ? double.NegativeInfinity : double.PositiveInfinity;
        }

        if (DecimalPattern().Match(trimmed) is { Success: true } decimalNumber)
        {
            return double.Parse(decimalNumber.Groups["number"].Value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture);
        }

        return HexadecimalPattern().Match(trimmed) is { Success: true } hexadecimal ? Hexadecimal(hexadecimal) : null;
    }

    /// <summary>The significant digits and the decimal exponent of the first digit of a positive finite double.</summary>
    private static (string Digits, int Exponent) Shortest(double magnitude)
    {
        var (digits, exponent) = Scientific(magnitude.ToString("R", CultureInfo.InvariantCulture));
        if (digits.Length > 1)
        {
            return (digits, exponent);
        }

        // Java writes at least two digits, the closest two-digit decimal that still reads back as the double.
        var two = magnitude.ToString("E1", CultureInfo.InvariantCulture);
        return double.Parse(two, CultureInfo.InvariantCulture) == magnitude ? Scientific(two) : (digits, exponent);
    }

    /// <summary>The digits, trailing zeros removed, and the decimal exponent of the first digit of a .NET number text.</summary>
    private static (string Digits, int Exponent) Scientific(string text)
    {
        var parts = text.Split('E');
        var mantissa = parts[0];
        var exponent = parts.Length > 1 ? int.Parse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) : 0;
        var point = mantissa.IndexOf('.', StringComparison.Ordinal);
        var whole = point < 0 ? mantissa : mantissa[..point];
        var all = (whole + (point < 0 ? string.Empty : mantissa[(point + 1)..])).TrimStart('0');
        var leadingZeros = (whole + (point < 0 ? string.Empty : mantissa[(point + 1)..])).Length - all.Length;
        var digits = all.TrimEnd('0');
        return (digits.Length == 0 ? "0" : digits, exponent + whole.Length - 1 - leadingZeros);
    }

    private static string Plain(string digits, int exponent)
    {
        if (exponent < 0)
        {
            return "0." + new string('0', -exponent - 1) + digits;
        }

        var whole = digits.Length > exponent + 1 ? digits[..(exponent + 1)] : digits.PadRight(exponent + 1, '0');
        var fraction = digits.Length > exponent + 1 ? digits[(exponent + 1)..] : "0";
        return whole + "." + fraction;
    }

    private static string Scientific(string digits, int exponent) =>
        digits[..1] + "." + (digits.Length > 1 ? digits[1..] : "0") + "E" + exponent.ToString(CultureInfo.InvariantCulture);

    private static double Hexadecimal(Match match)
    {
        var whole = match.Groups["whole"].Value;
        var fraction = match.Groups["fraction"].Value;
        var mantissa = BigInteger.Parse("0" + whole + fraction, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        var exponent = Saturated(match.Groups["exponent"].Value) - (4L * fraction.Length);
        var magnitude = mantissa.IsZero ? 0d : Scaled(mantissa, exponent);
        return match.Groups["sign"].Value == "-" ? -magnitude : magnitude;
    }

    /// <summary>
    /// A decimal exponent, read in one pass and held within ±2⁵⁹: far beyond what any double or any payload's shift
    /// reaches, so a longer one rounds the same (Java's <c>parseHexString</c> also reads an overflowing exponent as huge).
    /// </summary>
    private static long Saturated(string exponent)
    {
        const long Most = 1L << 59;
        var negative = exponent.StartsWith('-');
        long value = 0;
        foreach (var digit in exponent.TrimStart('+', '-'))
        {
            value = Math.Min(Most, (value * 10) + (digit - '0'));
        }

        return negative ? -value : value;
    }

    /// <summary>mantissa × 2^exponent, rounded to the nearest double, ties to even (as Java reads a hexadecimal double).</summary>
    private static double Scaled(BigInteger mantissa, long exponent)
    {
        // Keep 64 significant bits plus a sticky bit, so that one correctly rounded conversion remains.
        var length = (long)mantissa.GetBitLength();
        var shift = Math.Max(0, length - 64);
        var sticky = shift > 0 && !(mantissa & ((BigInteger.One << (int)shift) - 1)).IsZero;
        var kept = (mantissa >> (int)shift) | (sticky ? BigInteger.One : BigInteger.Zero);
        var scale = exponent + shift;
        if (scale > 2_000)
        {
            return double.PositiveInfinity;
        }

        if (scale < -2_200)
        {
            return 0d;
        }

        return ScaleRounded((ulong)kept, (int)scale);
    }

    /// <summary>value × 2^scale for a 64-bit value, rounded once to the nearest double, ties to even.</summary>
    private static double ScaleRounded(ulong value, int scale)
    {
        var length = 64 - BitOperations.LeadingZeroCount(value);
        var topExponent = length - 1 + scale;
        // The bits a double keeps: 53, fewer for a subnormal (the smallest has exponent -1074).
        var keep = topExponent >= -1022 ? 53 : Math.Max(0, 53 - (-1022 - topExponent));
        var drop = length - keep;
        if (drop <= 0)
        {
            return Math.ScaleB(value, scale);
        }

        var rounded = drop >= 64 ? 0UL : value >> drop;
        var remainder = drop >= 64 ? value : value & ((1UL << drop) - 1);
        var half = 1UL << (drop - 1);
        var up = remainder > half || (remainder == half && (rounded & 1) == 1);
        return Math.ScaleB(rounded + (up ? 1UL : 0UL), scale + drop);
    }

    [GeneratedRegex(@"^(?<sign>[+-]?)(?:(?<nan>NaN)|Infinity)$", RegexOptions.CultureInvariant)]
    private static partial Regex SpecialPattern();

    // Unambiguous, so linear: the digits before the point are never shared with those after it.
    [GeneratedRegex(@"^(?<number>[+-]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][+-]?[0-9]+)?)[fFdD]?$", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalPattern();

    [GeneratedRegex(@"^(?<sign>[+-]?)0[xX](?:(?<whole>[0-9a-fA-F]+)\.?(?<fraction>)|(?<whole>[0-9a-fA-F]*)\.(?<fraction>[0-9a-fA-F]+))[pP](?<exponent>[+-]?[0-9]+)[fFdD]?$", RegexOptions.CultureInvariant)]
    private static partial Regex HexadecimalPattern();
}
