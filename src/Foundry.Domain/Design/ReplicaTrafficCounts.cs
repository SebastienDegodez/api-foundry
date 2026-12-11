namespace Foundry.Domain.Design;

/// <summary>
/// Aggregate root: the traffic counts one replica of Foundry kept for a team space since it started (FR-102, FR-103,
/// NFR-02): since when it counts, the last reception it counted and, by API and hour of reception, the calls of each operation, of
/// each declared field that appears in them and of each divergence; names and numbers only, never a value. Each start of
/// a replica counts in a document of its own, so that a restart never loses the counts written before it (Q1, Q3).
/// </summary>
public sealed class ReplicaTrafficCounts
{
    private readonly ReplicaId replica;
    private CountedReceptions counted;

    private ReplicaTrafficCounts(ReplicaId replica, CountedReceptions counted)
    {
        this.replica = replica;
        this.counted = counted;
    }

    /// <summary>The first counts of a replica.</summary>
    public static ReplicaTrafficCounts Begin(ReplicaId replica, CountedReceptions first) => new(replica, first);

    /// <summary>The counts of a replica as they were recorded, rebuilt by whoever kept them.</summary>
    public static ReplicaTrafficCounts Recall(ReplicaId replica, CountedReceptions counted) => new(replica, counted);

    /// <summary>The last reception counted: the next pass counts those received after it.</summary>
    public DateTimeOffset LastCounted() => counted.Period.Last;

    /// <summary>
    /// Adds the counts of the receptions received since the last pass; the hours that left the retention, the oldest
    /// reception kept being that one, are no longer kept (Q2).
    /// </summary>
    public void Count(CountedReceptions later, DateTimeOffset oldestKept) => counted = counted.Plus(later).KeptSince(oldestKept);

    /// <summary>Whether nothing it counted is still kept, the oldest reception kept being that one: its document goes (Q3).</summary>
    public bool ExpiredAt(DateTimeOffset oldestKept) => counted.ExpiredAt(oldestKept);

    /// <summary>That sum and the hours of these counts still kept, the oldest reception kept being that one (Q2, Q3).</summary>
    public TrafficSum AddTo(TrafficSum sum, DateTimeOffset oldestKept) =>
        sum.Plus(counted.Period.Since, counted.Slices.KeptSince(oldestKept));

    public void RecordTo(IReplicaTrafficCountsRecording recording)
    {
        recording.Replica(replica, counted.Period);
        foreach (var (slice, counts) in counted.Slices.Entries())
        {
            recording.Slice(slice, counts);
        }
    }
}
