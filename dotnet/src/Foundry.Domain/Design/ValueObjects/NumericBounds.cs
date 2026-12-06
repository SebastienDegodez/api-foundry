using Foundry.Domain.SharedKernel;
namespace Foundry.Domain.Design;

/// <summary>
/// The bounds a contract declares on a number: its minimum and its maximum, each optional and optionally exclusive.
/// </summary>
public sealed record NumericBounds(NumericBound? Minimum, NumericBound? Maximum)
{
    /// <summary>
    /// Each declared bound's boundary values, the minimum's first; a valid value the other bound excludes (bounds a
    /// step or less apart) is left out, so no value is both valid and invalid.
    /// </summary>
    internal IReadOnlyList<DesignedValue> BoundaryValues() =>
    [
        .. (Minimum?.AsMinimum() ?? []).Concat(Maximum?.AsMaximum() ?? [])
            .Where(value => !value.Valid() || Admits(new BigDecimal(value.Value().Json))),
    ];

    /// <summary>Whether the number is within both bounds.</summary>
    internal bool Admits(BigDecimal number) =>
        (Minimum?.AdmitsAsMinimum(number) ?? true) && (Maximum?.AdmitsAsMaximum(number) ?? true);
}
