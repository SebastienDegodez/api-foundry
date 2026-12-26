namespace Foundry.Domain.Access;

/// <summary>
/// What the identity provider said of a person, and when. The groups are only known when the person signs in or renews their session: a
/// personal token relies on the last reading, which this date tells the age of.
/// </summary>
public sealed record PersonReading(IdentifiedPerson Person, DateTimeOffset ReadAt);
