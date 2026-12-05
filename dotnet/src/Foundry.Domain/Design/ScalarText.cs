using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Two scalar values as an example writes them: the same text, or the same number however written (<c>42.5</c> and
/// <c>42.50</c>), each written as a JSON number is: a text no JSON number writes (<c>007</c>, <c>+7</c>, <c>7.</c>,
/// <c> 7</c>) is a text, the same only when written the same, so that a code or a postal code is never read as a number.
/// </summary>
internal static partial class ScalarText
{
    internal static bool Same(string expected, string? answered) =>
        answered is not null && (expected == answered || SameNumber(Number(expected), Number(answered)));

    private static bool SameNumber(ExactNumber? left, ExactNumber? right) =>
        left is not null && right is not null && left.CompareTo(right) == 0;

    private static ExactNumber? Number(string text)
    {
        var written = JsonNumber().Match(text);
        return written.Success ? ExactNumber.Read(written) : null;
    }

    [GeneratedRegex("^(?<sign>-?)(?<integer>(?>0|[1-9][0-9]*))(?>\\.(?<fraction>[0-9]+))?(?>[eE](?<exponent>[+-]?[0-9]+))?\\z")]
    private static partial Regex JsonNumber();

    /// <summary>An arbitrary-precision decimal, as <c>BigDecimal</c> holds it: digits and a scale.</summary>
    private sealed record ExactNumber(BigInteger Unscaled, int Scale)
    {
        /// <summary>The number a JSON number written as the match says, none when its exponent or scale overflows.</summary>
        internal static ExactNumber? Read(Match written)
        {
            var fraction = written.Groups["fraction"].Value;
            var exponent = written.Groups["exponent"].Success ? written.Groups["exponent"].Value : "0";
            var digits = BigInteger.Parse(written.Groups["integer"].Value + fraction, NumberStyles.None, CultureInfo.InvariantCulture);
            var scale = int.TryParse(exponent, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var power) ? fraction.Length - (long)power : long.MaxValue;
            return scale is >= int.MinValue and <= int.MaxValue
                ? new ExactNumber(written.Groups["sign"].Value.Length == 0 ? digits : -digits, (int)scale)
                : null;
        }

        /// <summary>Numeric order, scale ignored.</summary>
        internal int CompareTo(ExactNumber other) =>
            Unscaled.Sign != other.Unscaled.Sign ? Unscaled.Sign.CompareTo(other.Unscaled.Sign)
            : Unscaled.IsZero ? 0
            : Magnitude(other);

        private int Magnitude(ExactNumber other)
        {
            var adjusted = Adjusted().CompareTo(other.Adjusted());
            return adjusted != 0 ? adjusted * Unscaled.Sign : Aligned(other);
        }

        private int Aligned(ExactNumber other) =>
            Scale >= other.Scale
                ? Unscaled.CompareTo(other.Unscaled * BigInteger.Pow(10, Scale - other.Scale))
                : (Unscaled * BigInteger.Pow(10, other.Scale - Scale)).CompareTo(other.Unscaled);

        /// <summary>The exponent of its first digit.</summary>
        private long Adjusted() => BigInteger.Abs(Unscaled).ToString().Length - (long)Scale;
    }
}
