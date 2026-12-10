using Foundry.Domain.SharedKernel;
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
    private const NumberStyles Plain = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
    private static readonly ConfidenceThreshold Default = new(0.80m);

    /// <summary>The value with two decimals.</summary>
    public decimal Value { get; } = Checked(Value);

    /// <summary>The threshold of a configuration that names none.</summary>
    public static ConfidenceThreshold Unset()
    {
        return Default;
    }

    /// <summary>The threshold as written or typed, blanks around it ignored (<c>0.9</c>, <c>0.90</c>, <c>.9</c>).</summary>
    public static ConfidenceThreshold Written(string text)
    {
        return ExactDecimal.Parse(text.Trim(), Plain) is { } value
            ? new ConfidenceThreshold(value)
            : throw new ConfidenceThresholdInvalidException(text);
    }

    /// <summary>With two decimals: <c>0.90</c>.</summary>
    public string Text()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }

    private static decimal Checked(decimal value)
    {
        // Stryker disable once Arithmetic : minus 0.00m gives the same value, scale and text (only a zero's sign bit differs, read nowhere)
        return value < 0 || value > 1 || decimal.Round(value, Decimals) != value
            ? throw new ConfidenceThresholdInvalidException(value.ToString(CultureInfo.InvariantCulture))
            : decimal.Round(value, Decimals) + 0.00m;
    }
}
