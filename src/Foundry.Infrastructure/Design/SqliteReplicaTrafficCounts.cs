using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>The counts of each replica in the SQLite database of the instance (skeleton).</summary>
public sealed class SqliteReplicaTrafficCounts(SqliteStateDatabase database) : IReplicaTrafficCountsRepository
{
    public SqliteStateDatabase Database { get; } = database;

    public ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica) => null;

    public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId) => [];

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => new HashSet<TeamSpaceId>();

    public void Save(ReplicaTrafficCounts counts)
    {
    }

    public void Remove(ReplicaTrafficCounts counts)
    {
    }
}
