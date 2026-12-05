using Foundry.Domain.SharedKernel;
namespace Foundry.Domain.Design;

/// <summary>
/// A declared minimum or maximum, inclusive or exclusive. Its step is one unit of its last decimal: 0.01 for 999.99,
/// 1 for 10.
/// </summary>
public sealed record NumericBound(BigDecimal Value, bool Exclusive)
{
    public static NumericBound Inclusive(BigDecimal value) => new(value, false);

    /// <summary>
    /// As a minimum: the first valid value (the bound, or one step above an exclusive bound) and the last invalid
    /// one (one step below, or the bound).
    /// </summary>
    internal IReadOnlyList<DesignedValue> AsMinimum() =>
        Exclusive
            ? [Number(Value.Add(Step()), true), Number(Value, false)]
            : [Number(Value, true), Number(Value.Subtract(Step()), false)];

    /// <summary>
    /// As a maximum: the last valid value (the bound, or one step below an exclusive bound) and the first invalid
    /// one (one step above, or the bound).
    /// </summary>
    internal IReadOnlyList<DesignedValue> AsMaximum() =>
        Exclusive
            ? [Number(Value.Subtract(Step()), true), Number(Value, false)]
            : [Number(Value, true), Number(Value.Add(Step()), false)];

    /// <summary>Whether a number is not below this bound, as a minimum.</summary>
    internal bool AdmitsAsMinimum(BigDecimal number)
    {
        var comparison = number.CompareTo(Value);
        return Exclusive ? comparison > 0 : comparison >= 0;
    }

    /// <summary>Whether a number is not above this bound, as a maximum.</summary>
    internal bool AdmitsAsMaximum(BigDecimal number)
    {
        var comparison = number.CompareTo(Value);
        return Exclusive ? comparison < 0 : comparison <= 0;
    }

    private BigDecimal Step() => BigDecimal.One.MovePointLeft(Math.Max(0, Value.Scale));

    private static DesignedValue Number(BigDecimal number, bool valid) =>
        DesignedValue.Of(new ExampleValue(number.ToPlainString()), valid);
}
