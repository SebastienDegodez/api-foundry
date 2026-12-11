using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The nine algorithms Foundry brings (E1.12, PRD §8, and <c>generators.required</c> of #615), in the order the Context
/// screen lists them: those the design techniques run, the generators, those that name, read and classify, and the one that
/// groups traffic. A company adds its own to the
/// catalogue (<see cref="AlgorithmCatalog"/>) without recompiling.
/// </summary>
public static class BuiltInAlgorithms
{
    public static IReadOnlyList<AlgorithmReference> References() =>
    [
        Technique.EquivalencePartitions.Algorithm()!,
        Technique.BoundaryValues.Algorithm()!,
        Technique.StateTransitions.Algorithm()!,
        FormatGenerators.Algorithm,
        RequiredValues.Algorithm,
        PathNamingV2.Reference,
        SchemaInferenceV1.Reference,
        DivergenceRule.Algorithm,
        Technique.Traffic.Algorithm()!,
    ];
}
