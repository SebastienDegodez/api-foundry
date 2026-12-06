using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// A declared minimum or maximum, inclusive or exclusive. Its step is one unit of its last decimal: 0.01 for 999.99,
/// 1 for 10.
/// </summary>
public sealed record NumericBound(decimal Value, bool Exclusive)
{
    public static NumericBound Inclusive(decimal value) => new(value, false);

    /// <summary>
    /// As a minimum: the first valid value (the bound, or one step above an exclusive bound) and the last invalid
    /// one (one step below, or the bound).
    /// </summary>
    internal IReadOnlyList<DesignedValue> AsMinimum() =>
        Exclusive
            ? [Number(Value + Step(), true), Number(Value, false)]
            : [Number(Value, true), Number(Value - Step(), false)];

    /// <summary>
    /// As a maximum: the last valid value (the bound, or one step below an exclusive bound) and the first invalid
    /// one (one step above, or the bound).
    /// </summary>
    internal IReadOnlyList<DesignedValue> AsMaximum() =>
        Exclusive
            ? [Number(Value - Step(), true), Number(Value, false)]
            : [Number(Value, true), Number(Value + Step(), false)];

    /// <summary>Whether a number is not below this bound, as a minimum.</summary>
    internal bool AdmitsAsMinimum(decimal number) => Exclusive ? number > Value : number >= Value;

    /// <summary>Whether a number is not above this bound, as a maximum.</summary>
    internal bool AdmitsAsMaximum(decimal number) => Exclusive ? number < Value : number <= Value;

    /// <summary>One unit of the bound's last decimal, as written: <c>0.01</c> for <c>999.99</c>, <c>1</c> for <c>10</c>.</summary>
    private decimal Step() => new(1, 0, 0, false, Value.Scale);

    private static DesignedValue Number(decimal number, bool valid) =>
        DesignedValue.Of(new ExampleValue(number.ToString(CultureInfo.InvariantCulture)), valid);
}
