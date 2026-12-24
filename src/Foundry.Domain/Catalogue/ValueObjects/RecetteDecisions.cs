using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the recette address of an API (FR-502), first-class collection: its decisions in the order they were
/// recorded; the last one tells the address in force, none before the first or once it is withdrawn. An address is worth only
/// what the team that declared it is: it is in force while that team owns the API, so that the secrets of its callers never go
/// where a team that lost it said.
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

    /// <summary>The last address declared and not withdrawn, whoever owns the API since; none without one.</summary>
    private RecetteDecision? Declared => decisions is [.., { Change.To: not null } last] ? last : null;

    /// <summary>The address in force for an API of this owner; none when none is declared, or when a team that no longer owns it declared it.</summary>
    public RecetteAddress? InForce(ApiOwner owner) => Declared is { } last && last.IsBy(owner) ? last.Change.To : null;

    /// <summary>The team whose address is no longer in force, as it no longer owns the API; none otherwise.</summary>
    public TeamSpaceId? Lapsed(ApiOwner owner) => Declared is { } last && !last.IsBy(owner) ? last.Trace.By.Team : null;

    /// <summary>
    /// The decision that gives the API of this owner <paramref name="address"/>, or withdraws its address when it is none; none
    /// when it changes nothing of the address in force.
    /// </summary>
    public RecetteDecision? Decide(ApiOwner owner, RecetteAddress? address, RecetteTrace trace) =>
        address == InForce(owner) ? null : new RecetteDecision(new RecetteChange(InForce(owner), address), trace);

    public IEnumerator<RecetteDecision> GetEnumerator() => decisions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
