namespace Foundry.Domain.Design;

/// <summary>
/// What a replica counted of the receptions it kept (FR-102, FR-103): since when it counts and the last reception it
/// counted, and their counts by API and hour.
/// </summary>
public sealed record CountedReceptions(CountedPeriod Period, HourlyCounts Hours)
{
    /// <summary>These receptions and those counted after them.</summary>
    internal CountedReceptions Plus(CountedReceptions later) => new(Period.Through(later.Period), Hours.Plus(later.Hours));

    /// <summary>The hours still kept when the oldest reception kept is that one.</summary>
    internal CountedReceptions KeptSince(DateTimeOffset oldestKept) => this with { Hours = Hours.KeptSince(oldestKept) };

    /// <summary>
    /// Whether nothing it counted is kept any more: no hour of its counts, and not its last reception, which may have
    /// reached no API.
    /// </summary>
    internal bool ExpiredAt(DateTimeOffset oldestKept) => Hours.KeptSince(oldestKept).IsEmpty() && !Period.LastKeptSince(oldestKept);

    /// <summary>The counts of the receptions after its last one; none when nothing was received since.</summary>
    internal CountedReceptions? Uncounted(IUncountedReceptions receptions) => Period.Uncounted(receptions);

    /// <summary>That sum and the hours still kept, the oldest reception kept being that one.</summary>
    internal TrafficSum AddTo(TrafficSum sum, DateTimeOffset oldestKept) => Period.AddTo(sum, Hours.KeptSince(oldestKept));

    internal void RecordTo(IReplicaTrafficCountsRecording recording)
    {
        recording.Period(Period);
        Hours.RecordTo(recording);
    }
}
