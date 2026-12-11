namespace Foundry.Domain.Design;

/// <summary>
/// The hour a count belongs to, in UTC, by the reception of its calls (FR-102, FR-103): the calls of an hour leave the
/// counts together, once that whole hour has left the team's retention (Q2).
/// </summary>
public sealed record CountSlice
{
    private static readonly TimeSpan Length = TimeSpan.FromHours(1);

    private CountSlice(DateTimeOffset start)
    {
        Start = start;
    }

    /// <summary>When the hour starts.</summary>
    public DateTimeOffset Start { get; }

    /// <summary>The hour of a reception.</summary>
    public static CountSlice Of(DateTimeOffset receivedAt)
    {
        var utc = receivedAt.ToUniversalTime();
        return new CountSlice(new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, TimeSpan.Zero));
    }

    /// <summary>Whether some of the hour is still kept when the oldest reception kept is that one.</summary>
    internal bool KeptSince(DateTimeOffset oldestKept) => Start + Length > oldestKept;
}
