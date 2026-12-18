namespace Foundry.Domain.Catalogue;

/// <summary>
/// What follows the versions proposed in a pass of the projection (FR-302, FR-305): the replays prepared for them and their
/// availability on the mock.
/// </summary>
public sealed record ProposedFollowUps(VersionReplays Replays, MockAvailabilities Availabilities)
{
    /// <summary>No replay, no version available on the mock.</summary>
    public static ProposedFollowUps None { get; } = new(VersionReplays.None, MockAvailabilities.None);

    /// <summary>The same follow-ups, with these replays.</summary>
    public ProposedFollowUps WithReplays(VersionReplays replays) => this with { Replays = replays };
}
