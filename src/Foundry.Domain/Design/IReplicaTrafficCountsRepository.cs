using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Repository of the traffic counts of each replica (FR-102, FR-103, NFR-02): one document per replica and per start, per
/// team space, on the shared volume, holding counts only, never a value. A team space reads only its own documents (§11
/// Isolation); the counts carry their team space.
/// </summary>
public interface IReplicaTrafficCountsRepository
{
    /// <summary>The counts of every replica of the team space.</summary>
    IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId);

    /// <summary>The team spaces some replica kept counts for.</summary>
    IReadOnlySet<TeamSpaceId> TeamSpaces();

    /// <summary>The counts that replica kept for the team space; none before its first.</summary>
    ValueTask<ReplicaTrafficCounts?> FindAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="AllIn"/>.</summary>
    ValueTask<IReadOnlyList<ReplicaTrafficCounts>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="TeamSpaces"/>.</summary>
    ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);

    /// <summary>The same counts kept, without blocking.</summary>
    ValueTask SaveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken);

    /// <summary>The same counts removed, without blocking.</summary>
    ValueTask RemoveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken);
}
