using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The archiving of the team spaces of the instance (A2.2): the decisions of its administrators, in the order they were recorded. The last
/// one about a space tells whether it is archived; restored, it is as it was, since nothing else is written nor erased.
/// </summary>
public sealed class SpaceArchives
{
    private readonly ValueList<SpaceArchiveDecision> decisions;

    private SpaceArchives(IEnumerable<SpaceArchiveDecision> decisions)
    {
        this.decisions = new ValueList<SpaceArchiveDecision>(decisions);
    }

    /// <summary>What these decisions, in the order they were recorded, archive.</summary>
    public static SpaceArchives Of(IEnumerable<SpaceArchiveDecision> decisions) => new(decisions);

    /// <summary>The spaces archived now, and how many times each was.</summary>
    public ArchivedSpaces Now() => new(
        decisions.Where(decision => decision.Change.Step is SpaceArchiveStep.Archiving).GroupBy(decision => decision.Change.Space).ToDictionary(about => about.Key, about => about.Count()),
        InForce().Select(decision => decision.Change.Space));

    /// <summary>The decision that archived each space archived now, by identifier.</summary>
    public IReadOnlyList<SpaceArchiveDecision> InForce() =>
        [.. decisions.GroupBy(decision => decision.Change.Space).Select(about => about.Last()).Where(last => last.Change.Step is SpaceArchiveStep.Archiving)
            .OrderBy(last => last.Change.Space.Value, StringComparer.Ordinal)];

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<SpaceArchiveDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>
    /// The decision that archives this space; refused with <see cref="SpaceAlreadyArchivedException"/> when it is already, and with
    /// <see cref="SpaceOwnsApisException"/> while it owns one of these APIs.
    /// </summary>
    public SpaceArchiveDecision Archive(TeamSpaceId space, ApisToTransfer owned, RoleTrace trace)
    {
        if (Now().Contain(space))
        {
            throw new SpaceAlreadyArchivedException(space);
        }

        return owned.Count == 0 ? new SpaceArchiveDecision(new SpaceArchiveChange(SpaceArchiveStep.Archiving, space), trace) : throw new SpaceOwnsApisException(space, owned);
    }

    /// <summary>The decision that restores this space; refused with <see cref="SpaceNotArchivedException"/> when it is not archived.</summary>
    public SpaceArchiveDecision Restore(TeamSpaceId space, RoleTrace trace) =>
        Now().Contain(space) ? new SpaceArchiveDecision(new SpaceArchiveChange(SpaceArchiveStep.Restoration, space), trace) : throw new SpaceNotArchivedException(space);
}
