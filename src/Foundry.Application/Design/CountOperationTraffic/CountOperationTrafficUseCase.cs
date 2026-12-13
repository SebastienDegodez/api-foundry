using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CountOperationTrafficQuery"/> (FR-103, NFR-02, EP-001-S11): for each team space, sums the counts of
/// every replica in the hours still in the window, and tells, for each API counted, the calls of each operation and the
/// calls each field of the body of its request appears in. An API several team spaces counted keeps the counts of the one
/// that counted the most calls of it, never the sum of two team spaces that may have counted the same calls. Published to
/// the catalogue, which reads it through an adapter of its own port.
/// </summary>
public sealed class CountOperationTrafficUseCase(IReplicaTrafficCountsRepository counts)
{
    public IReadOnlyList<ApiOperationCalls> Handle(CountOperationTrafficQuery query)
    {
        var busiest = new BusiestCounts();
        foreach (var teamSpaceId in counts.TeamSpaces().OrderBy(teamSpace => teamSpace.Value, StringComparer.Ordinal))
        {
            var calls = new CallsByApi();
            counts.AllIn(teamSpaceId)
                .Aggregate(TrafficSum.None(), (total, replica) => replica.AddTo(total, query.OldestKept))
                .RecordTo(calls);
            busiest.Keep(calls.Counts());
        }

        return busiest.Counts();
    }
}
