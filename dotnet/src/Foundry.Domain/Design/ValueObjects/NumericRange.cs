using Foundry.Domain.SharedKernel;
namespace Foundry.Domain.Design;

/// <summary>
/// What a contract declares about a number: its bounds, a minimum and a maximum, each optional and optionally
/// exclusive, and the step its values are a multiple of.
/// </summary>
public sealed record NumericRange(NumericBounds Bounds, BigDecimal? MultipleOf)
{
    public NumericRange(NumericBound? minimum, NumericBound? maximum, BigDecimal? multipleOf)
        : this(new NumericBounds(minimum, maximum), multipleOf)
    {
    }

    /// <summary>A range without <c>multipleOf</c>.</summary>
    public NumericRange(NumericBound? minimum, NumericBound? maximum)
        : this(minimum, maximum, null)
    {
    }

    public NumericBound? Minimum => Bounds.Minimum;

    public NumericBound? Maximum => Bounds.Maximum;

    public static NumericRange None() => new((NumericBound?)null, null);

    /// <summary>Whether the number is a multiple of its declared <c>multipleOf</c>.</summary>
    internal bool IsMultiple(BigDecimal number) => MultipleOf is not { } step || step.Signum() <= 0 || number.IsMultipleOf(step);

    /// <summary>Whether the number is within its bounds.</summary>
    internal bool Admits(BigDecimal number) => Bounds.Admits(number);

    /// <summary>
    /// Each declared bound's boundary values, the minimum's first; a valid value the other bound excludes (bounds a
    /// step or less apart) is left out, so no value is both valid and invalid.
    /// </summary>
    internal IReadOnlyList<DesignedValue> BoundaryValues() => Bounds.BoundaryValues();
}
