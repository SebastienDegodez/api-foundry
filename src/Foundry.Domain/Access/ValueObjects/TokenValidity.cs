namespace Foundry.Domain.Access;

/// <summary>
/// When a personal token was created and the last day it serves (A6.1), a day of UTC, whole: it still serves at 23:59:59 on that day and no
/// longer at 00:00 on the next one. Whatever last day it was given, it never serves longer than <see cref="TokenDuration.Longest"/> after its
/// creation: one created when Foundry allowed a year ends sooner than its person was told then.
/// </summary>
public sealed record TokenValidity(DateTimeOffset CreatedAt, DateOnly LastDay)
{
    public DateOnly LastDay { get; } = Bounded(DayOf(CreatedAt), LastDay);

    /// <summary>From this instant, for this duration.</summary>
    public static TokenValidity From(DateTimeOffset now, TokenDuration duration) => new(now, DayOf(now).AddDays(duration.Days));

    /// <summary>The first instant it no longer serves.</summary>
    public DateTimeOffset End => new(LastDay.AddDays(1), TimeOnly.MinValue, TimeSpan.Zero);

    /// <summary>Whether the last day is over at this instant.</summary>
    public bool IsOverAt(DateTimeOffset now) => DayOf(now) > LastDay;

    private static DateOnly Bounded(DateOnly created, DateOnly given) =>
        created.AddDays(Math.Min(given.DayNumber - created.DayNumber, TokenDuration.Longest));

    private static DateOnly DayOf(DateTimeOffset instant) => DateOnly.FromDateTime(instant.UtcDateTime);
}
