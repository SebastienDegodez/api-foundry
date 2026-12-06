using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The confidence threshold of a team (E4.3, E5.3): above it, an example may be merged automatically when the team
/// allows it. A decimal from 0 to 1 with at most two decimals, written with two (<c>0.90</c>); anything else is refused
/// with <see cref="ConfidenceThresholdInvalidException"/>. <c>0.80</c> when the configuration names none.
/// </summary>
public sealed record ConfidenceThreshold
{
    private const int Decimals = 2;
    private static readonly ConfidenceThreshold Default = new(0.80m);

    private ConfidenceThreshold(decimal value)
    {
        Value = value;
    }

    /// <summary>The value, with two decimals.</summary>
    public decimal Value { get; }

    /// <summary>The threshold of a configuration that names none.</summary>
    public static ConfidenceThreshold Unset()
    {
        return Default;
    }

    /// <summary>The threshold as written or typed (<c>0.9</c>, <c>0.90</c>, <c>9E-1</c>).</summary>
    public static ConfidenceThreshold Written(string text)
    {
        return new ConfidenceThreshold(Checked(Parsed(text)));
    }

    /// <summary>With two decimals: <c>0.90</c>.</summary>
    public string Text()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The value with two decimals, read exactly first: <see cref="decimal"/> would silently round a digit past its 28th
    /// (<c>0.80000000000000000000000000001</c>) or an exponent past its range (<c>1E-40</c> to 0), which must be refused.
    /// </summary>
    private static decimal Checked(BigDecimal value)
    {
        return value.Signum() < 0 || value.CompareTo(BigDecimal.One) > 0 || value.StripTrailingZeros().Scale > Decimals
            ? throw new ConfidenceThresholdInvalidException(value.ToPlainString())
            : decimal.Parse(value.SetScale(Decimals).ToPlainString(), CultureInfo.InvariantCulture);
    }

    private static BigDecimal Parsed(string text)
    {
        try
        {
            return new BigDecimal(text.Trim());
        }
        catch (FormatException)
        {
            throw new ConfidenceThresholdInvalidException(text);
        }
    }
}
