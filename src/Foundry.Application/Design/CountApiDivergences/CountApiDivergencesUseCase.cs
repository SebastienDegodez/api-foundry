using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CountApiDivergencesQuery"/> (FR-102, NFR-02, E2.6, EP-001-S10): for each team space, sums the counts
/// of every replica in the hours still in the window, and tells, for each API counted, its distinct divergences (an
/// operation, a place and a rule) breaking and non-breaking, how many of them a decision of a team space that counted them
/// accepted by ignoring their rule for the API, and the start of its last hour of counts. An API counted by several team
/// spaces counts each divergence once. Published to the catalogue, which reads it through an adapter of its own port.
/// </summary>
public sealed class CountApiDivergencesUseCase(
    IReplicaTrafficCountsRepository counts,
    IDivergenceDecisionJournalGateway journal,
    DivergenceDecisionsBound bound)
{
    public IReadOnlyList<ApiDivergenceCount> Handle(CountApiDivergencesQuery query)
    {
        var observed = new DivergencesByApi();
        foreach (var teamSpaceId in counts.TeamSpaces())
        {
            var decisions = new DivergenceDecisions(journal.Decisions(teamSpaceId, bound.Most));
            counts.AllIn(teamSpaceId)
                .Aggregate(TrafficSum.None(), (total, replica) => replica.AddTo(total, query.OldestKept))
                .RecordTo(observed.DecidedBy(decisions));
        }

        return observed.Counts();
    }
}
