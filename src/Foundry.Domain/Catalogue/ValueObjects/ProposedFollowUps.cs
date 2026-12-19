namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a pass follows of the versions proposed once compared (FR-302, FR-305): their replays, and what the calendar
/// follows of them, their availability on the mock and the calls of each version by calling service.
/// </summary>
public sealed record ProposedFollowUps(VersionReplays Replays, CalendarFacts Calendar)
{
    /// <summary>No replay, no version available on the mock, no call counted.</summary>
    public static ProposedFollowUps None { get; } = new(VersionReplays.None, CalendarFacts.None);

    public MockAvailabilities Availabilities => Calendar.Availabilities;

    public VersionCalls Calls => Calendar.Calls;

    /// <summary>The same follow-ups, with these replays.</summary>
    public ProposedFollowUps WithReplays(VersionReplays replays) => this with { Replays = replays };

    /// <summary>The same follow-ups, with these calls counted.</summary>
    public ProposedFollowUps WithCalls(VersionCalls calls) => this with { Calendar = Calendar with { Calls = calls } };
}
