using System.Globalization;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The confidence threshold of a team (E4.3, E5.3): above it, an example may be merged automatically when the team
/// allows it. A decimal from 0 to 1 with at most two decimals, written with two (<c>0.90</c>); anything else is refused
/// with <see cref="ConfidenceThresholdInvalidException"/>. <c>0.80</c> when the configuration names none.
/// </summary>
public sealed record ConfidenceThreshold(decimal Value)
{
    private const int Decimals = 2;
    private static readonly ConfidenceThreshold Default = new(0.80m);

    /// <summary>The value with two decimals, as Java's <c>setScale(2)</c> left it.</summary>
    public decimal Value { get; } = Checked(Value);

    /// <summary>The threshold of a configuration that names none.</summary>
    public static ConfidenceThreshold Unset()
    {
        return Default;
    }

    /// <summary>The threshold as written or typed (<c>0.9</c>, <c>0.90</c>).</summary>
    public static ConfidenceThreshold Written(string text)
    {
        return new ConfidenceThreshold(Parsed(text));
    }

    /// <summary>With two decimals: <c>0.90</c>.</summary>
    public string Text()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }

    private static decimal Checked(decimal value)
    {
        return value is < 0 or > 1 || decimal.Round(value, Decimals, MidpointRounding.ToZero) != value
            ? throw new ConfidenceThresholdInvalidException(value.ToString(CultureInfo.InvariantCulture))
            : decimal.Round(value, Decimals, MidpointRounding.ToZero) + 0.00m;
    }

    /// <summary>
    /// Java's <c>new BigDecimal(text.strip())</c>: a sign, digits, a point and an exponent, nothing else. A number too
    /// small for a decimal (<c>1E-40</c>) is no zero: it has more than two decimals.
    /// </summary>
    private static decimal Parsed(string text)
    {
        const NumberStyles Style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        string stripped = text.Trim();
        bool readable = decimal.TryParse(stripped, Style, CultureInfo.InvariantCulture, out decimal parsed)
            && double.TryParse(stripped, Style, CultureInfo.InvariantCulture, out double approximate)
            && (parsed != 0 || approximate == 0);
        return readable ? parsed : throw new ConfidenceThresholdInvalidException(text);
    }
}
