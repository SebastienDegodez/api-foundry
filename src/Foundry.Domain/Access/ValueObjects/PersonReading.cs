namespace Foundry.Domain.Access;

/// <summary>
/// What the identity provider said of a person, and when. The groups are only known when the person signs in or renews their session: a
/// personal token relies on the last reading, which this date tells the age of.
/// </summary>
public sealed record PersonReading(IdentifiedPerson Person, DateTimeOffset ReadAt)
{
    /// <summary>The days a reading is relied on (A6.2): past them the groups may have changed without Foundry knowing.</summary>
    public const int DaysReliedOn = 30;

    /// <summary>Whether it is too old to rely on: read on 2027-01-01, it is still good on 2027-01-31 and no longer on 2027-02-01, days of UTC.</summary>
    public bool IsTooOldAt(DateTimeOffset now) => (now.UtcDateTime.Date - ReadAt.UtcDateTime.Date).Days > DaysReliedOn;
}
