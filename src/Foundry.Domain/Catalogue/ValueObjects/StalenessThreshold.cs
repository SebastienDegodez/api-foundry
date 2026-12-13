namespace Foundry.Domain.Catalogue;

/// <summary>
/// The staleness threshold of the instance (NFR-03): how long after its last verification a page of the catalogue stays
/// fresh, strictly positive. A verification older than the threshold, strictly, is stale: at the threshold exactly it is
/// not yet.
/// </summary>
public sealed record StalenessThreshold
{
    public StalenessThreshold(TimeSpan duration)
    {
        // Stryker disable once String : exception message
        Duration = duration > TimeSpan.Zero ? duration : throw new ArgumentOutOfRangeException(nameof(duration), duration, "the staleness threshold is strictly positive");
    }

    public TimeSpan Duration { get; }

    /// <summary>The start of the window of this duration that ends at <paramref name="end"/>: the traffic a pass reads (EP-001-S10).</summary>
    public DateTimeOffset StartOfWindowEndingAt(DateTimeOffset end) => end - Duration;

    /// <summary>Whether a verification that old is stale.</summary>
    internal bool IsPassedBy(TimeSpan elapsed) => elapsed > Duration;
}
