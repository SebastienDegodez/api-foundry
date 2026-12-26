namespace Foundry.Domain.Access;

/// <summary>One minute of the clock, from its second 0 to the next one: 10:15:40 and 10:15:50 are in the same minute, 10:16:00 in the next.</summary>
public sealed record ClockMinute(long Number)
{
    public static ClockMinute At(DateTimeOffset instant) => new(instant.UtcTicks / TimeSpan.TicksPerMinute);

    /// <summary>Whether this minute begins once the other one is over.</summary>
    public bool Follows(ClockMinute other) => Number > other.Number;

    /// <summary>
    /// The minute that counts once the clock says that one. A clock that steps back by an instant leaves this minute open; one set back by
    /// more is followed, so that nobody waits until it says this minute again.
    /// </summary>
    public ClockMinute OnceTheClockSays(ClockMinute other) => Number - other.Number == 1 ? this : other;

    /// <summary>The whole seconds after which the next minute has begun, one at least.</summary>
    public int SecondsLeftAt(DateTimeOffset instant) => (int)Math.Ceiling(TimeSpan.FromTicks(((Number + 1) * TimeSpan.TicksPerMinute) - instant.UtcTicks).TotalSeconds);
}
