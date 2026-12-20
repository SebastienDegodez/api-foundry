namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the calendar follows of the versions proposed (FR-305): their availability on the mock, and the calls of the old
/// and the new version by calling service, which tell the teams migrated.
/// </summary>
public sealed record CalendarFacts(MockAvailabilities Availabilities, VersionCalls Calls)
{
    /// <summary>No version available on the mock, no call counted.</summary>
    public static CalendarFacts None { get; } = new(MockAvailabilities.None, VersionCalls.None);
}
