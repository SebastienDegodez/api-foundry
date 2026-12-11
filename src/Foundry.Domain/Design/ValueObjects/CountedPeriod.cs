namespace Foundry.Domain.Design;

/// <summary>
/// What a document of counts counted (FR-102, FR-103): since when its replica counts, from its start, and the last
/// reception it counted, after which the next pass counts.
/// </summary>
public sealed record CountedPeriod(CountingSince Since, DateTimeOffset Last)
{
    /// <summary>This period and that of the receptions counted after it.</summary>
    internal CountedPeriod Through(CountedPeriod later) => new(Since.Earliest(later.Since), Last > later.Last ? Last : later.Last);

    /// <summary>Whether its last reception is still kept when the oldest reception kept is that one.</summary>
    internal bool LastKeptSince(DateTimeOffset oldestKept) => Last >= oldestKept;

    /// <summary>The counts of the receptions after its last one; none when nothing was received since.</summary>
    internal CountedReceptions? Uncounted(IUncountedReceptions receptions) => receptions.After(Last);

    /// <summary>That sum and these hours of counts, counted since its start.</summary>
    internal TrafficSum AddTo(TrafficSum sum, HourlyCounts hours) => sum.Plus(Since, hours);
}
