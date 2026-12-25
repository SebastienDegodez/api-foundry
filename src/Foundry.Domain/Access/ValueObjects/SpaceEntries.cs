using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>The entries of the journal of the team spaces (A2.2): the decisions, in the order they were recorded, and those this Foundry does not apply.</summary>
public sealed record SpaceEntries(IReadOnlyList<SpaceDecision> Decisions, IReadOnlyList<UnappliedSpaceEntry> Unapplied)
{
    /// <summary>The spaces they name, one maybe more than once.</summary>
    internal IEnumerable<TeamSpaceId> Spaces =>
        Decisions.Select(decision => decision.Change.Named.Space).Concat(Unapplied.Select(entry => entry.Space).OfType<TeamSpaceId>());

    /// <summary>Whether one of them may hold an identifier nobody can tell.</summary>
    internal bool HoldsUntold => Unapplied.Any(entry => entry.Space is null);
}
