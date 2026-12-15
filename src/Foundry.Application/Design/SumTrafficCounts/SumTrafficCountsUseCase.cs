using Foundry.Application.Shared;
using Foundry.Application.Shared.TeamContext;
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
    ITeamTrafficSettingsGateway settings,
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
        var retention = (await settings.SettingsOfAsync(teamSpaceId, cancellationToken)).Retention;
        var oldestKept = retention.OldestKept(now);
        var replicas = await counts.AllInAsync(teamSpaceId, cancellationToken);
        var gone = replicas.Where(replica => replica.ExpiredAt(oldestKept)).ToList();
        foreach (var expired in gone)
        {
            await counts.RemoveAsync(expired, cancellationToken);
        }

        var sum = replicas
            .Where(replica => !replica.ExpiredAt(oldestKept))
            .Aggregate(TrafficSum.None(), (total, replica) => replica.AddTo(total, oldestKept));
        var next = SummedTrafficCounts.Of(now, retention, sum);
        if (await summed.ReadAsync(teamSpaceId, cancellationToken) is { } previous && previous.Same(next))
        {
            return;
        }

        if (gone.Count == 0)
        {
            // The write of the sum is then the first write of the team space: a stop of the host is checked before it, and it ends the pass.
            cancellationToken.ThrowIfCancellationRequested();
            await summed.WriteAsync(teamSpaceId, next, cancellationToken);
            return;
        }

        // Counts were removed first: the write of the sum follows them and finishes under a budget, so that a stop cannot leave them removed and not summed.
        using var budget = new WriteBudget(WriteBudget.StoreWrite);
        await summed.WriteAsync(teamSpaceId, next, budget.Token);
    }
}
