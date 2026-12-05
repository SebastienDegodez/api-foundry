namespace Foundry.Domain.Traffic;

/// <summary>
/// How long a team space keeps the traffic it received: 7 days unless the team sets another number of days, from 1 to
/// 30, the bound its Settings screen proposes (§11 Données, H3, PO answer of 2026-11-15).
/// </summary>
public sealed record RetentionPeriod(TimeSpan Duration)
{
    private const long DefaultDays = 7;
    private const long FewestDays = 1;
    private const long MostDays = 30;

    public static RetentionPeriod DefaultPeriod() => OfDays(DefaultDays);

    /// <summary>That many days; refused with <see cref="RetentionPeriodInvalidException"/> under one or over thirty.</summary>
    public static RetentionPeriod OfDays(long days) =>
        Allows(days) ? new RetentionPeriod(TimeSpan.FromDays(days)) : throw new RetentionPeriodInvalidException(days);

    /// <summary>Whether a team space may keep its traffic that many days: 1 to 30.</summary>
    public static bool Allows(long days) => days is >= FewestDays and <= MostDays;

    public long Days => Duration.Days;

    /// <summary>
    /// How long the traffic kept at that moment covers (E2.10, E2.18): the retention, or less when what is kept is
    /// complete only since a later moment, after a restart, a team space's first export or a reception forgotten to stay
    /// within the log's bounds; nothing when nothing is kept.
    /// </summary>
    public TimeSpan Window(DateTimeOffset now, DateTimeOffset? completeSince) =>
        completeSince is { } since && since <= now ? Covered(since, now) : TimeSpan.Zero;

    /// <summary>The oldest reception still kept at that moment.</summary>
    public DateTimeOffset OldestKept(DateTimeOffset now) => now - Duration;

    private TimeSpan Covered(DateTimeOffset since, DateTimeOffset now) => since > OldestKept(now) ? now - since : Duration;
}
