using System.Globalization;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A number text read as a <see cref="decimal"/> only when the decimal holds it exactly: <c>decimal.TryParse</c> rounds
/// in silence past 28 significant digits or 28 decimals (<c>1e-50</c> reads 0, <c>0.50000000000000000000000000001</c>
/// reads 0.5), which would let a value pass a rule it breaks.
/// </summary>
public static class ExactDecimal
{
    private const int MaximumDigits = 28;

    private static readonly char[] Exponents = ['e', 'E'];

    private static readonly char[] Signs = ['+', '-'];

    public static decimal? Parse(string text, NumberStyles styles) =>
        decimal.TryParse(text, styles, CultureInfo.InvariantCulture, out var number) && Holds(text.Trim()) ? number : null;

    private static bool Holds(string text)
    {
        var parts = text.Split(Exponents);
        var exponent = 0;
        var readable = parts.Length == 1 || int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out exponent);
        var mantissa = parts[0].Split('.');
        var fraction = mantissa.Length > 1 ? mantissa[1].TrimEnd('0') : string.Empty;
        var digits = (mantissa[0] + fraction).TrimStart(Signs).TrimStart('0');
        return readable && digits.Length <= MaximumDigits && (long)fraction.Length - exponent <= MaximumDigits;
    }
}
