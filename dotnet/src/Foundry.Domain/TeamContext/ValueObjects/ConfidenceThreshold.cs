using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The confidence threshold of a team (E4.3, E5.3): above it, an example may be merged automatically when the team
/// allows it. A decimal from 0 to 1 with at most two decimals, written with two (<c>0.90</c>); anything else is refused
/// with <see cref="ConfidenceThresholdInvalidException"/>. <c>0.80</c> when the configuration names none.
/// </summary>
public sealed record ConfidenceThreshold(BigDecimal Value)
{
    private const int Decimals = 2;
    private static readonly ConfidenceThreshold Default = new(new BigDecimal("0.80"));

    /// <summary>The value with two decimals, as Java's <c>setScale(2)</c> left it.</summary>
    public BigDecimal Value { get; } = Checked(Value);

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
        return Value.ToPlainString();
    }

    private static BigDecimal Checked(BigDecimal value)
    {
        return value.Signum() < 0 || value.CompareTo(BigDecimal.One) > 0 || value.StripTrailingZeros().Scale > Decimals
            ? throw new ConfidenceThresholdInvalidException(value.ToPlainString())
            : value.SetScale(Decimals);
    }

    /// <summary>
    /// Java's <c>new BigDecimal(text.strip())</c>: a sign, digits, a point and an exponent, nothing else, around which
    /// only Java's whitespace is stripped.
    /// </summary>
    private static BigDecimal Parsed(string text)
    {
        try
        {
            return new BigDecimal(PlainText.Strip(text));
        }
        catch (FormatException)
        {
            throw new ConfidenceThresholdInvalidException(text);
        }
    }
}
