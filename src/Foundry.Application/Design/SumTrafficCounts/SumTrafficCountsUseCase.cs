using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="SumTrafficCountsCommand"/> (FR-102, FR-103): sums, for each team space, the counts of every replica
/// still within the team's retention, dated by the clock of the pass, and writes that sum. An hour of counts leaves the
/// sum once that whole hour has left the retention; the counts of a replica nothing of which is kept any more go, the
/// counts of a replica gone staying summed until then. The window is the retention, or less when the counts kept count
/// since later. A pass that changes neither the counts nor the window writes nothing.
/// </summary>
public sealed class SumTrafficCountsUseCase(
    IReplicaTrafficCountsRepository counts,
    ITrafficRetention retentions,
    ISummedTrafficCountsGateway summed,
    TimeProvider clock)
{
    public async Task HandleAsync(SumTrafficCountsCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var teamSpaceId in await counts.TeamSpacesAsync(cancellationToken))
        {
            await SumAsync(teamSpaceId, now, cancellationToken);
        }
    }

    private async Task SumAsync(TeamSpaceId teamSpaceId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var retention = await retentions.RetentionOfAsync(teamSpaceId, cancellationToken);
        var oldestKept = retention.OldestKept(now);
        var replicas = await counts.AllInAsync(teamSpaceId, cancellationToken);
        // The removal of the expired counts, or else the write of the sum, is the first write of the team space: a stop of the
        // host is checked before it; the removals and the sum then finish under a budget, so that a stop cannot leave counts
        // removed and not summed.
        using var budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        foreach (var expired in replicas.Where(replica => replica.ExpiredAt(oldestKept)))
        {
            await counts.RemoveAsync(expired, budget.Token);
        }

        var sum = replicas
            .Where(replica => !replica.ExpiredAt(oldestKept))
            .Aggregate(TrafficSum.None(), (total, replica) => replica.AddTo(total, oldestKept));
        var next = SummedTrafficCounts.Of(now, retention, sum);
        if (await summed.ReadAsync(teamSpaceId, budget.Token) is { } previous && previous.Same(next))
        {
            return;
        }

        await summed.WriteAsync(teamSpaceId, next, budget.Token);
    }
}
