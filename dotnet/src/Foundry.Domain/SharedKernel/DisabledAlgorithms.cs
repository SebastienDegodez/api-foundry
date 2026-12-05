namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The algorithms a team switched off in its <c>.foundry/config.yaml</c>, by identifier, in the order it writes them,
/// each once (E1.12). An identifier switches off every version of the algorithm. Shared kernel: Team context reads it,
/// Test design applies it.
/// </summary>
public sealed class DisabledAlgorithms
{
    private DisabledAlgorithms(IReadOnlyList<AlgorithmName> names)
    {
        Names = names;
    }

    /// <summary>The identifiers, in the order the team wrote them.</summary>
    public IReadOnlyList<AlgorithmName> Names { get; }

    /// <summary>Nothing switched off.</summary>
    public static DisabledAlgorithms None() => new([]);

    /// <summary>The identifiers as written; a blank one is ignored, a repeated one kept once.</summary>
    public static DisabledAlgorithms Of(IEnumerable<string?> written) =>
        new([.. written.Where(text => !string.IsNullOrWhiteSpace(text)).Select(text => new AlgorithmName(text!)).Distinct()]);

    /// <summary>Whether the team switched this algorithm off.</summary>
    public bool Disables(AlgorithmReference reference) => Names.Any(name => name.Names(reference));
}
