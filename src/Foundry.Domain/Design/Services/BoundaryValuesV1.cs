using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// <c>boundary.values v1</c> (PRD §8): for each declared minimum or maximum, the bound itself and the value just
/// outside it; for each declared minLength or maxLength, a string of that length and one of a character more outside
/// it. Equal values appear once; no bound, no value; none for a length beyond what an example holds, which it says.
/// </summary>
public sealed class BoundaryValuesV1 : IDesignAlgorithm
{
    private static readonly AlgorithmReference Algorithm = new("boundary.values", 1);

    public AlgorithmReference Reference => Algorithm;

    public IReadOnlyList<DesignedValue> Values(SchemaSpecification field)
    {
        var constraints = field.Constraints;
        return [.. constraints.Range.BoundaryValues().Concat(constraints.Length.BoundaryValues()).Distinct()];
    }

    public bool LeavesOut(SchemaSpecification field) => field.Constraints.Length.IsBeyondReach();
}
