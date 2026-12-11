using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The volume the replicas share, in memory: the counts each replica keeps and their sum the projector writes. It
/// outlives every replica, as the shared volume outlives a restart; the traffic a replica keeps in memory never reaches
/// it. Each document is kept as the counts recorded it and recalled when read, as a file would; the file adapters are
/// proven by their own tests and the integration tests.
/// </summary>
internal sealed class SharedCountsVolume : IReplicaTrafficCountsRepository, ISummedTrafficCountsGateway
{
    private readonly Dictionary<TeamSpaceId, Dictionary<ReplicaId, KeptReplica>> replicas = [];
    private readonly Dictionary<TeamSpaceId, SummedTrafficCounts> sums = [];

    public ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica) =>
        replicas.GetValueOrDefault(teamSpaceId)?.GetValueOrDefault(replica)?.Recalled();

    public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId) =>
        [.. (replicas.GetValueOrDefault(teamSpaceId) ?? []).Values.Select(kept => kept.Recalled())];

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => replicas.Keys.ToHashSet();

    public void Save(TeamSpaceId teamSpaceId, ReplicaTrafficCounts counts)
    {
        var kept = KeptReplica.Of(counts);
        if (!replicas.TryGetValue(teamSpaceId, out var team))
        {
            replicas[teamSpaceId] = team = [];
        }
        team[kept.Replica] = kept;
    }

    public void Remove(TeamSpaceId teamSpaceId, ReplicaTrafficCounts counts) =>
        replicas.GetValueOrDefault(teamSpaceId)?.Remove(KeptReplica.Of(counts).Replica);

    public SummedTrafficCounts? Read(TeamSpaceId teamSpaceId) => sums.GetValueOrDefault(teamSpaceId);

    public void Write(TeamSpaceId teamSpaceId, SummedTrafficCounts counts) => sums[teamSpaceId] = counts;

    /// <summary>The counts of one replica as they recorded themselves.</summary>
    private sealed class KeptReplica : IReplicaTrafficCountsRecording
    {
        private readonly List<KeyValuePair<ApiSlice, OperationCounts>> slices = [];
        private CountedPeriod? period;

        public ReplicaId Replica { get; private set; } = new("none");

        public static KeptReplica Of(ReplicaTrafficCounts counts)
        {
            var kept = new KeptReplica();
            counts.RecordTo(kept);
            return kept;
        }

        void IReplicaTrafficCountsRecording.Replica(ReplicaId replica, CountedPeriod period)
        {
            Replica = replica;
            this.period = period;
        }

        public void Slice(ApiSlice slice, OperationCounts counts) => slices.Add(KeyValuePair.Create(slice, counts));

        public ReplicaTrafficCounts Recalled() =>
            ReplicaTrafficCounts.Recall(Replica, new CountedReceptions(period!, SliceCounts.Of(slices)));
    }
}
