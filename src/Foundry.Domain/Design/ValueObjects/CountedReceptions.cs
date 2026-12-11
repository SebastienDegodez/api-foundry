namespace Foundry.Domain.Design;

/// <summary>
/// What a replica counted of the receptions it kept (FR-102, FR-103): since when it counts and the last reception it
/// counted, and their counts by API and hour.
/// </summary>
public sealed record CountedReceptions(CountedPeriod Period, SliceCounts Slices)
{
    /// <summary>These receptions and those counted after them.</summary>
    internal CountedReceptions Plus(CountedReceptions later) => new(Period.Through(later.Period), Slices.Plus(later.Slices));

    /// <summary>The hours still kept when the oldest reception kept is that one.</summary>
    internal CountedReceptions KeptSince(DateTimeOffset oldestKept) => this with { Slices = Slices.KeptSince(oldestKept) };

    /// <summary>
    /// Whether nothing it counted is kept any more (Q3): no hour of its counts, and not its last reception, which may
    /// have reached no API.
    /// </summary>
    internal bool ExpiredAt(DateTimeOffset oldestKept) => !Slices.KeptSince(oldestKept).Any() && !Period.LastKeptSince(oldestKept);
}
