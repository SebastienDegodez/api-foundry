using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Port: the traffic each team space received, append-only and kept apart per team space (§11 Isolation); never written
/// to a repository (§11 Données).
/// </summary>
public interface IExchangeLog
{
    void Append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic);

    /// <summary>What the team space received, in arrival order.</summary>
    TrafficHistory History(TeamSpaceId teamSpaceId);

    /// <summary>Forgets the team space's receptions older than that moment (§11 Données).</summary>
    void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept);

    /// <summary>
    /// Since when what it keeps of the team space is complete (E2.10, E2.18): its first reception since the log started,
    /// or the oldest it still keeps once it forgot one to stay within its bounds; none without any. By default, the oldest
    /// reception it keeps.
    /// </summary>
    DateTimeOffset? CompleteSince(TeamSpaceId teamSpaceId) => History(teamSpaceId).FirstReceivedAt();

    /// <summary>The team spaces it keeps traffic for.</summary>
    IReadOnlySet<TeamSpaceId> TeamSpaces();
}
