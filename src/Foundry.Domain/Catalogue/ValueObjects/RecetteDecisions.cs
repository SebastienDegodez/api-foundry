using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the recette address of an API (FR-502), first-class collection: its decisions in the order they were
/// recorded; the last one tells the address in force, none before the first or once it is withdrawn.
/// </summary>
public sealed class RecetteDecisions : IEnumerable<RecetteDecision>
{
    private readonly IReadOnlyList<RecetteDecision> decisions;

    private RecetteDecisions(IEnumerable<RecetteDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>These decisions, in the order they were recorded.</summary>
    public static RecetteDecisions Of(IEnumerable<RecetteDecision> decisions) => new(decisions);

    /// <summary>The address in force; none when the owner team declared none, or withdrew it.</summary>
    public RecetteAddress? Current => decisions.Count == 0 ? null : decisions[^1].Change.To;

    /// <summary>The decision that gives the API <paramref name="address"/>, or withdraws its address when it is none; none when it changes nothing.</summary>
    public RecetteDecision? Decide(RecetteAddress? address, RecetteTrace trace) =>
        address == Current ? null : new RecetteDecision(new RecetteChange(Current, address), trace);

    public IEnumerator<RecetteDecision> GetEnumerator() => decisions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
