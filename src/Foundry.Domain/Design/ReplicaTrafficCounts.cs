using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Aggregate root: the traffic counts one replica of Foundry kept for a team space since it started (FR-102, FR-103,
/// NFR-02): since when it counts, the last reception it counted and, by API and hour of reception, the calls of each
/// operation, of each declared field that appears in them and of each divergence; names and numbers only, never a value.
/// Each start of a replica counts in a document of its own, so that a restart never loses the counts written before it:
/// they stay summed until their hours leave the team's retention.
/// </summary>
public sealed class ReplicaTrafficCounts
{
    private readonly ReplicaTrafficCountsIdentity identity;
    private CountedReceptions counted;

    private ReplicaTrafficCounts(ReplicaTrafficCountsIdentity identity, CountedReceptions counted)
    {
        this.identity = identity;
        this.counted = counted;
    }

    /// <summary>The first counts of a replica for the team space: every reception it keeps; none when it received nothing.</summary>
    public static ReplicaTrafficCounts? Begin(TeamSpaceId teamSpaceId, ReplicaId replica, IUncountedReceptions receptions) =>
        receptions.Every() is { } first ? new(new ReplicaTrafficCountsIdentity(teamSpaceId, replica), first) : null;

    /// <summary>The counts of a replica as they were recorded, rebuilt by whoever kept them.</summary>
    public static ReplicaTrafficCounts Recall(TeamSpaceId teamSpaceId, ReplicaId replica, CountedReceptions counted) =>
        new(new ReplicaTrafficCountsIdentity(teamSpaceId, replica), counted);

    /// <summary>
    /// Adds the counts of the receptions received after the last one it counted; the hours that left the retention, the
    /// oldest reception kept being that one, are no longer kept. Whether something was received since: when nothing
    /// was, nothing changes.
    /// </summary>
    public bool Count(IUncountedReceptions receptions, DateTimeOffset oldestKept)
    {
        if (counted.Uncounted(receptions) is not { } later)
        {
            return false;
        }

        counted = counted.Plus(later).KeptSince(oldestKept);
        return true;
    }

    /// <summary>Whether nothing it counted is still kept, the oldest reception kept being that one: its document goes.</summary>
    public bool ExpiredAt(DateTimeOffset oldestKept) => counted.ExpiredAt(oldestKept);

    /// <summary>That sum and the hours of these counts still kept, the oldest reception kept being that one.</summary>
    public TrafficSum AddTo(TrafficSum sum, DateTimeOffset oldestKept) => counted.AddTo(sum, oldestKept);

    public void RecordTo(IReplicaTrafficCountsRecording recording)
    {
        identity.RecordTo(recording);
        counted.RecordTo(recording);
    }
}
