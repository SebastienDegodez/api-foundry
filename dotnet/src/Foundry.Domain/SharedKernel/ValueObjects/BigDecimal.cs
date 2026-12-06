using System.Globalization;
using System.Numerics;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// An immutable decimal number of any size: an unscaled integer and a scale, the value being <c>unscaled / 10^scale</c>,
/// as Java's <c>BigDecimal</c> holds it. <c>4.50</c> and <c>4.5</c> are the same value (<see cref="CompareTo"/> is 0)
/// but not equal (<see cref="Equals(BigDecimal?)"/> compares the scale too, as Java does). Shared kernel.
/// </summary>
public sealed class BigDecimal : IEquatable<BigDecimal>
{
    private const int DecimalBase = 10;
    private const int SmallestPlainAdjustedExponent = -6;

    private readonly BigInteger unscaled;
    private readonly int scale;

    public BigDecimal(BigInteger unscaled, int scale)
    {
        this.unscaled = unscaled;
        this.scale = scale;
    }

    /// <summary>
    /// The number a text writes: an optional sign, digits with an optional point, an optional exponent
    /// (<c>-12.50</c>, <c>1e1000</c>). Refused with a <see cref="FormatException"/> for any other text, or for a scale
    /// no <c>int</c> holds (<c>1e9999999999</c>).
    /// </summary>
    public BigDecimal(string text)
    {
        (unscaled, scale) = Read(text);
    }

    public static BigDecimal Zero { get; } = new(BigInteger.Zero, 0);

    public static BigDecimal One { get; } = new(BigInteger.One, 0);

    public static BigDecimal Ten { get; } = new(DecimalBase, 0);

    /// <summary>How many digits follow the decimal point; negative when the value is a multiple of a power of ten.</summary>
    public int Scale => scale;

    /// <summary>The number of this integer, scale 0.</summary>
    public static BigDecimal ValueOf(long value) => new(value, 0);

    /// <summary>-1, 0 or 1 as the number is negative, zero or positive.</summary>
    public int Signum() => unscaled.Sign;

    public BigDecimal Add(BigDecimal other)
    {
        var common = Math.Max(scale, other.scale);
        return new BigDecimal(Rescaled(common) + other.Rescaled(common), common);
    }

    public BigDecimal Subtract(BigDecimal other) => Add(other.Negate());

    public BigDecimal Multiply(BigDecimal other) => new(unscaled * other.unscaled, checked(scale + other.scale));

    public BigDecimal Negate() => new(-unscaled, scale);

    public BigDecimal Abs() => new(BigInteger.Abs(unscaled), scale);

    /// <summary>The quotient rounded to <paramref name="quotientScale"/> digits after the point.</summary>
    public BigDecimal Divide(BigDecimal divisor, int quotientScale, RoundingMode mode)
    {
        var shift = (long)quotientScale - scale + divisor.scale;
        var dividend = shift >= 0 ? unscaled * Power(shift) : unscaled;
        var by = shift >= 0 ? divisor.unscaled : divisor.unscaled * Power(-shift);
        return new BigDecimal(Quotient(dividend, by, mode), quotientScale);
    }

    /// <summary>The same value with this scale; digits that do not fit are rounded as the mode says.</summary>
    public BigDecimal SetScale(int newScale, RoundingMode mode) =>
        newScale >= scale
            ? new BigDecimal(unscaled * Power((long)newScale - scale), newScale)
            : new BigDecimal(Quotient(unscaled, Power((long)scale - newScale), mode), newScale);

    /// <summary>The same value with this scale, which must lose no digit.</summary>
    public BigDecimal SetScale(int newScale) => SetScale(newScale, RoundingMode.Unnecessary);

    /// <summary>The same value without its trailing zeros (zero is <see cref="Zero"/>).</summary>
    public BigDecimal StripTrailingZeros() => unscaled.IsZero ? Zero : Stripped(unscaled, scale);

    /// <summary>The same value with the point moved left; never a negative scale.</summary>
    public BigDecimal MovePointLeft(int places)
    {
        var moved = new BigDecimal(unscaled, checked(scale + places));
        return moved.scale < 0 ? moved.SetScale(0) : moved;
    }

    /// <summary>The integer part, the fraction dropped.</summary>
    public BigInteger ToBigInteger() => SetScale(0, RoundingMode.Down).unscaled;

    public int CompareTo(BigDecimal other)
    {
        var common = Math.Max(scale, other.scale);
        return Rescaled(common).CompareTo(other.Rescaled(common));
    }

    public bool Equals(BigDecimal? other) => other is not null && unscaled == other.unscaled && scale == other.scale;

    public override bool Equals(object? obj) => Equals(obj as BigDecimal);

    public override int GetHashCode() => HashCode.Combine(unscaled, scale);

    /// <summary>The number without exponent: <c>0.00</c>, <c>1000</c>, <c>-0.05</c>.</summary>
    public string ToPlainString()
    {
        var digits = BigInteger.Abs(unscaled).ToString(CultureInfo.InvariantCulture);
        var sign = unscaled.Sign < 0 ? "-" : "";
        return scale switch
        {
            0 => sign + digits,
            < 0 => unscaled.IsZero ? "0" : sign + digits + new string('0', -scale),
            _ => sign + Pointed(digits),
        };
    }

    /// <summary>The number as Java's <c>toString</c> writes it: plain when it reads well, else with an exponent (<c>1E+3</c>).</summary>
    public override string ToString()
    {
        var digits = BigInteger.Abs(unscaled).ToString(CultureInfo.InvariantCulture);
        var adjusted = -(long)scale + digits.Length - 1;
        if (scale >= 0 && adjusted >= SmallestPlainAdjustedExponent)
        {
            return ToPlainString();
        }

        var sign = unscaled.Sign < 0 ? "-" : "";
        return sign + Scientific(digits, adjusted);
    }

    private static string Scientific(string digits, long adjusted)
    {
        var mantissa = digits.Length > 1 ? digits[..1] + "." + digits[1..] : digits;
        var sign = adjusted > 0 ? "+" : "";
        return adjusted == 0 ? mantissa : mantissa + "E" + sign + adjusted.ToString(CultureInfo.InvariantCulture);
    }

    private string Pointed(string digits)
    {
        var insertion = digits.Length - scale;
        return insertion > 0
            ? digits[..insertion] + "." + digits[insertion..]
            : "0." + new string('0', -insertion) + digits;
    }

    private BigInteger Rescaled(int newScale) => unscaled * Power((long)newScale - scale);

    private static BigDecimal Stripped(BigInteger value, int valueScale)
    {
        var quotient = BigInteger.DivRem(value, DecimalBase, out var remainder);
        return remainder.IsZero ? Stripped(quotient, checked(valueScale - 1)) : new BigDecimal(value, valueScale);
    }

    private static BigInteger Power(long exponent) => BigInteger.Pow(DecimalBase, checked((int)exponent));

    private static BigInteger Quotient(BigInteger dividend, BigInteger divisor, RoundingMode mode)
    {
        var quotient = BigInteger.DivRem(dividend, divisor, out var remainder);
        var sign = dividend.Sign * divisor.Sign;
        var half = (BigInteger.Abs(remainder) * 2).CompareTo(BigInteger.Abs(divisor));
        return !remainder.IsZero && AwayFromZero(mode, sign, half, quotient) ? quotient + sign : quotient;
    }

    private static bool AwayFromZero(RoundingMode mode, int sign, int half, BigInteger quotient) => mode switch
    {
        RoundingMode.Up => true,
        RoundingMode.Down => false,
        RoundingMode.Ceiling => sign > 0,
        RoundingMode.Floor => sign < 0,
        RoundingMode.HalfUp => half >= 0,
        RoundingMode.HalfDown => half > 0,
        RoundingMode.HalfEven => half > 0 || (half == 0 && !quotient.IsEven),
        _ => throw new ArithmeticException("Rounding necessary"),
    };

    private static (BigInteger Unscaled, int Scale) Read(string text)
    {
        var exponentAt = text.IndexOfAny(['e', 'E']);
        var mantissa = exponentAt < 0 ? text : text[..exponentAt];
        var exponent = exponentAt < 0 ? 0 : ExponentOf(text[(exponentAt + 1)..]);
        var negative = mantissa.StartsWith('-');
        var unsigned = mantissa.TrimStart('-', '+');
        var signs = mantissa.Length - unsigned.Length;
        var point = unsigned.IndexOf('.', StringComparison.Ordinal);
        var digits = point < 0 ? unsigned : unsigned.Remove(point, 1);
        var fraction = point < 0 ? 0 : unsigned.Length - point - 1;
        var scaled = fraction - exponent;
        return signs > 1 || digits.Length == 0 || !digits.All(IsDecimalDigit) || scaled != (int)scaled
            ? throw new FormatException(text)
            : (negative ? -Unscaled(digits) : Unscaled(digits), (int)scaled);
    }

    /// <summary>A Unicode decimal digit, as Java's <c>Character.digit(c, 10)</c> reads one (Arabic-Indic, fullwidth...).</summary>
    private static bool IsDecimalDigit(char character) => CharUnicodeInfo.GetDecimalDigitValue(character) >= 0;

    private static BigInteger Unscaled(string digits) => BigInteger.Parse(Ascii(digits), CultureInfo.InvariantCulture);

    private static string Ascii(string digits) =>
        string.Concat(digits.Select(digit => (char)('0' + CharUnicodeInfo.GetDecimalDigitValue(digit))));

    /// <summary>
    /// The exponent as Java's <c>BigDecimal(String)</c> reads it: an optional sign, then at most ten digits once the leading
    /// zeros are skipped (a <c>long</c>, as the final scale is checked against <c>int</c> afterwards).
    /// </summary>
    private static long ExponentOf(string text)
    {
        var unsigned = text.TrimStart('-', '+');
        var valid = text.Length - unsigned.Length <= 1 && unsigned.Length > 0 && unsigned.All(IsDecimalDigit);
        var significant = valid ? Ascii(unsigned).TrimStart('0') : string.Empty;
        if (!valid || significant.Length > 10)
        {
            throw new FormatException(text);
        }

        var magnitude = significant.Length == 0 ? 0L : long.Parse(significant, CultureInfo.InvariantCulture);
        return text.StartsWith('-') ? -magnitude : magnitude;
    }
}
