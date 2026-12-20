using Foundry.Application.Design.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignApiDivergenceCounts"/> (FR-102, NFR-02, E2.6, EP-001-S10): for each team space,
/// sums the counts of every replica in the hours still in the window, and tells, for each API counted, its distinct
/// divergences (an operation, a place and a rule) breaking and non-breaking, how many of them a decision of a team space
/// that counted them accepted by ignoring their rule for the API, and the start of its last hour of counts. An API counted
/// by several team spaces counts each divergence once. With them, its divergences no decision accepted, each dated by the
/// first hour of the window that counted it, every replica together (EP-001-S21). No entry point: the catalogue's adapter
/// calls it through the interface.
/// </summary>
public sealed class ApiDivergenceCountsOfDesign(
    IReplicaTrafficCountsRepository counts,
    IDivergenceDecisionJournalGateway journal,
    DivergenceDecisionsBound bound) : IDesignApiDivergenceCounts
{
    public async ValueTask<IReadOnlyList<PublishedApiDivergenceCount>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        var observed = new DivergencesByApi();
        foreach (var teamSpaceId in await counts.TeamSpacesAsync(cancellationToken))
        {
            var decisions = new DivergenceDecisions(await journal.DecisionsAsync(teamSpaceId, bound.Most, cancellationToken));
            var replicas = await counts.AllInAsync(teamSpaceId, cancellationToken);
            replicas
                .Aggregate(TrafficSum.None(), (total, replica) => replica.AddTo(total, oldestKept))
                .RecordTo(observed.DecidedBy(decisions));
            foreach (var replica in replicas)
            {
                replica.RecordTo(observed.SeenSince(oldestKept));
            }
        }

        return observed.Counts();
    }
}
