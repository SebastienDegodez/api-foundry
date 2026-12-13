namespace Foundry.Domain.Design;

/// <summary>
/// The hour of reception a count belongs to, in UTC (FR-102, FR-103): the calls of an hour leave the counts together,
/// once that whole hour has left the team's retention.
/// </summary>
public sealed record CountedHour
{
    private static readonly TimeSpan Length = TimeSpan.FromHours(1);

    private CountedHour(DateTimeOffset start)
    {
        Start = start;
    }

    /// <summary>When the hour starts.</summary>
    public DateTimeOffset Start { get; }

    /// <summary>The hour of a reception.</summary>
    public static CountedHour Of(DateTimeOffset receivedAt)
    {
        var utc = receivedAt.ToUniversalTime();
        return new CountedHour(new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, TimeSpan.Zero));
    }

    /// <summary>Whether some of the hour is still kept when the oldest reception kept is that one.</summary>
    internal bool KeptSince(DateTimeOffset oldestKept) => Start + Length > oldestKept;

    /// <summary>The later of this hour and that one.</summary>
    // Stryker disable once Equality : two hours of the same start are the same hour
    internal CountedHour Latest(CountedHour other) => other.Start > Start ? other : this;
}
