namespace Foundry.Domain.Design;

/// <summary>
/// One divergence as the calls of an operation show it (E2.9): what the contract declares of its field, the calls
/// concerned with their evidence traces, and the values named.
/// </summary>
public sealed class DivergenceTally
{
    private readonly DeclaredField? declared;
    private readonly DivergenceCount count = new();

    internal DivergenceTally(DeclaredField? declared)
    {
        this.declared = declared;
    }

    /// <summary>What the contract declares of its field; none for what it does not.</summary>
    public DeclaredField? Declared() => declared;

    /// <summary>The calls concerned.</summary>
    public int Calls() => count.Evidence().Calls;

    /// <summary>The trace ids of the first calls concerned that have one, in the order received.</summary>
    public IReadOnlyList<string> Evidence() => count.Evidence().Traces();

    /// <summary>The calls concerned whose trace is not listed, or that have none.</summary>
    public int UnlistedEvidence() => count.Evidence().Unlisted();

    /// <summary>The values named with their calls, in the order first seen.</summary>
    public IReadOnlyList<ValueCount> Values() => count.Values().Named();

    /// <summary>The calls of values beyond those named.</summary>
    public int OtherValues() => count.Values().Others();

    /// <summary>The calls whose value is withheld.</summary>
    public int WithheldValues() => count.Values().Withheld();

    internal void Add(FindingDetail detail, string? trace) => count.Add(detail, trace);
}
