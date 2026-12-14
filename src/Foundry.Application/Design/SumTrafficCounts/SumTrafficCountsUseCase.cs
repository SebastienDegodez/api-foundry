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
        foreach (var teamSpaceId in counts.TeamSpaces())
        {
            await SumAsync(teamSpaceId, now, cancellationToken);
        }
    }

    private async Task SumAsync(TeamSpaceId teamSpaceId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var retention = (await settings.SettingsOfAsync(teamSpaceId, cancellationToken)).Retention;
        var oldestKept = retention.OldestKept(now);
        var replicas = counts.AllIn(teamSpaceId);
        foreach (var expired in replicas.Where(replica => replica.ExpiredAt(oldestKept)))
        {
            counts.Remove(expired);
        }

        var sum = replicas
            .Where(replica => !replica.ExpiredAt(oldestKept))
            .Aggregate(TrafficSum.None(), (total, replica) => replica.AddTo(total, oldestKept));
        var next = SummedTrafficCounts.Of(now, retention, sum);
        if (summed.Read(teamSpaceId) is { } previous && previous.Same(next))
        {
            return;
        }

        summed.Write(teamSpaceId, next);
    }
}
