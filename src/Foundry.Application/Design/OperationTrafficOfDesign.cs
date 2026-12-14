using Foundry.Application.Design.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignOperationTraffic"/> (FR-103, NFR-02, EP-001-S11): for each team space, sums the
/// counts of every replica in the hours still in the window, and tells, for each API counted, the calls of each operation
/// and the calls each field of the body of its request appears in. An API several team spaces counted keeps the counts of
/// the one that counted the most calls of it, never the sum of two team spaces that may have counted the same calls. No
/// entry point: the catalogue's adapter calls it through the interface.
/// </summary>
public sealed class OperationTrafficOfDesign(IReplicaTrafficCountsRepository counts) : IDesignOperationTraffic
{
    public async ValueTask<IReadOnlyList<PublishedApiOperationCalls>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        var busiest = new BusiestCounts();
        foreach (var teamSpaceId in (await counts.TeamSpacesAsync(cancellationToken)).OrderBy(teamSpace => teamSpace.Value, StringComparer.Ordinal))
        {
            var calls = new CallsByApi();
            (await counts.AllInAsync(teamSpaceId, cancellationToken))
                .Aggregate(TrafficSum.None(), (total, replica) => replica.AddTo(total, oldestKept))
                .RecordTo(calls);
            busiest.Keep(calls.Counts());
        }

        return busiest.Counts();
    }
}
