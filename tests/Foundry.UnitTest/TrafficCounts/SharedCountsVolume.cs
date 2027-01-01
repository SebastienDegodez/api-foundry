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

    public ValueTask<ReplicaTrafficCounts?> FindAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Find(teamSpaceId, replica));

    public ValueTask<IReadOnlyList<ReplicaTrafficCounts>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AllIn(teamSpaceId));

    public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult(TeamSpaces());

    public ValueTask SaveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        Save(counts);
        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        Remove(counts);
        return ValueTask.CompletedTask;
    }

    public ValueTask<SummedTrafficCounts?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Read(teamSpaceId));

    public ValueTask WriteAsync(TeamSpaceId teamSpaceId, SummedTrafficCounts counts, CancellationToken cancellationToken)
    {
        Write(teamSpaceId, counts);
        return ValueTask.CompletedTask;
    }
    private readonly Dictionary<TeamSpaceId, Dictionary<ReplicaId, KeptReplica>> replicas = [];
    private readonly Dictionary<TeamSpaceId, SummedTrafficCounts> sums = [];

    public ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica) =>
        replicas.GetValueOrDefault(teamSpaceId)?.GetValueOrDefault(replica)?.Recalled();

    public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId) =>
        [.. (replicas.GetValueOrDefault(teamSpaceId) ?? []).Values.Select(kept => kept.Recalled())];

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => replicas.Keys.ToHashSet();

    /// <summary>How many times a replica wrote its counts.</summary>
    public int Saves { get; private set; }

    /// <summary>Whether the next write of a replica fails, once.</summary>
    public bool FailsNext { get; set; }

    public void Save(ReplicaTrafficCounts counts)
    {
        if (FailsNext)
        {
            FailsNext = false;
            throw new IOException("the shared volume is full");
        }
        Saves++;
        var kept = KeptReplica.Of(counts);
        if (!replicas.TryGetValue(kept.TeamSpaceId, out var team))
        {
            replicas[kept.TeamSpaceId] = team = [];
        }
        team[kept.Replica] = kept;
    }

    public void Remove(ReplicaTrafficCounts counts)
    {
        var kept = KeptReplica.Of(counts);
        replicas.GetValueOrDefault(kept.TeamSpaceId)?.Remove(kept.Replica);
    }

    public SummedTrafficCounts? Read(TeamSpaceId teamSpaceId) => sums.GetValueOrDefault(teamSpaceId);

    public void Write(TeamSpaceId teamSpaceId, SummedTrafficCounts counts) => sums[teamSpaceId] = counts;

    /// <summary>The counts of one replica as they recorded themselves.</summary>
    private sealed class KeptReplica : IReplicaTrafficCountsRecording
    {
        private readonly List<KeptHour> hours = [];
        private CountedPeriod? period;

        public TeamSpaceId TeamSpaceId { get; private set; } = new("none");

        public ReplicaId Replica { get; private set; } = new("none");

        public static KeptReplica Of(ReplicaTrafficCounts counts)
        {
            var kept = new KeptReplica();
            counts.RecordTo(kept);
            return kept;
        }

        public void Identity(TeamSpaceId teamSpaceId, ReplicaId replica)
        {
            TeamSpaceId = teamSpaceId;
            Replica = replica;
        }

        public void Period(CountedPeriod period) => this.period = period;

        public ITrafficCountsRecording Hour(ApiHour hour)
        {
            var kept = new KeptHour(hour);
            hours.Add(kept);
            return kept;
        }

        public ReplicaTrafficCounts Recalled() =>
            ReplicaTrafficCounts.Recall(TeamSpaceId, Replica, new CountedReceptions(period!, HourlyCounts.Of(hours.Select(hour => hour.Entry()))));
    }

    /// <summary>The counts of one API in one hour as they recorded themselves.</summary>
    private sealed class KeptHour(ApiHour hour) : ITrafficCountsRecording
    {
        private readonly List<KeyValuePair<ICountedTraffic, CallCount>> counts = [];

        public void Operation(OperationKey operation, CallCount calls) => counts.Add(KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(operation), calls));

        public void Field(OperationKey operation, BodyFieldPlace field, CallCount calls) =>
            counts.Add(KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedField(operation, field), calls));

        public void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls) =>
            counts.Add(KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(operation, divergence), calls));

        public void Caller(OperationKey operation, CallerName caller, CallCount calls) =>
            counts.Add(KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedCaller(operation, caller), calls));

        public KeyValuePair<ApiHour, ApiTrafficCounts> Entry() => KeyValuePair.Create(hour, ApiTrafficCounts.Of(counts));
    }
}
