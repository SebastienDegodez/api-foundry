namespace Foundry.Domain.Design;

/// <summary>
/// What a contract declares about a number: its bounds, a minimum and a maximum, each optional and optionally
/// exclusive, and the step its values are a multiple of.
/// </summary>
public sealed record NumericRange(NumericBounds Bounds, decimal? MultipleOf)
{
    public NumericRange(NumericBound? minimum, NumericBound? maximum, decimal? multipleOf)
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
    internal bool IsMultiple(decimal number) => MultipleOf is not { } step || step <= 0 || number % step == 0;

    /// <summary>
    /// Whether the JSON number is a multiple of its declared <c>multipleOf</c>; a number no <see cref="decimal"/> holds
    /// is a multiple of none.
    /// </summary>
    internal bool IsMultiple(ExampleValue value) => value.Number() is { } number ? IsMultiple(number) : MultipleOf is not { } step || step <= 0;

    /// <summary>Whether the number is within its bounds.</summary>
    internal bool Admits(decimal number) => Bounds.Admits(number);

    /// <summary>Whether the JSON number is within its bounds; a number no <see cref="decimal"/> holds is within none.</summary>
    internal bool Admits(ExampleValue value) => Bounds.Admits(value);

    /// <summary>
    /// Each declared bound's boundary values, the minimum's first; a valid value the other bound excludes (bounds a
    /// step or less apart) is left out, so no value is both valid and invalid.
    /// </summary>
    internal IReadOnlyList<DesignedValue> BoundaryValues() => Bounds.BoundaryValues();

    /// <summary>Whether the number is one of the valid boundary values.</summary>
    internal bool IsOnBoundary(decimal number) => BoundaryValues().Any(value => value.Valid() && value.Value().Number() == number);
}
