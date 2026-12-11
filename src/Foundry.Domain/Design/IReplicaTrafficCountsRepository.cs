using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Repository of the traffic counts of each replica (FR-102, FR-103, NFR-02): one document per replica and per start, per
/// team space, on the shared volume, holding counts only, never a value. A team space reads only its own documents (§11
/// Isolation).
/// </summary>
public interface IReplicaTrafficCountsRepository
{
    /// <summary>The counts that replica kept for the team space; none before its first.</summary>
    ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica);

    /// <summary>The counts of every replica of the team space.</summary>
    IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId);

    /// <summary>The team spaces some replica kept counts for.</summary>
    IReadOnlySet<TeamSpaceId> TeamSpaces();

    void Save(TeamSpaceId teamSpaceId, ReplicaTrafficCounts counts);

    void Remove(TeamSpaceId teamSpaceId, ReplicaTrafficCounts counts);
}
