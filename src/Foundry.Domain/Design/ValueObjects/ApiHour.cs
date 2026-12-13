using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An API and an hour of reception: what the counts of a replica are kept by (FR-102, FR-103).</summary>
public sealed record ApiHour(ApiIdentity Api, CountedHour Hour)
{
    /// <summary>Whether some of the hour is still kept when the oldest reception kept is that one.</summary>
    internal bool KeptSince(DateTimeOffset oldestKept) => Hour.KeptSince(oldestKept);

    /// <summary>That sum by API and the counts of this API in this hour.</summary>
    internal CountsByApi AddTo(CountsByApi sum, ApiTrafficCounts counts) => sum.Plus(this, counts);
}
