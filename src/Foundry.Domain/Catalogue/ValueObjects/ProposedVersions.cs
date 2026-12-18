namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a pass of the projection keeps of the versions the pull requests propose (FR-301, FR-302, FR-305): their comparisons
/// with the version in force, the replays prepared for them and their availability on the mock.
/// </summary>
public sealed record ProposedVersions(VersionComparisons Comparisons, ProposedFollowUps FollowUps)
{
    /// <summary>These comparisons, no replay prepared, none available on the mock.</summary>
    public static ProposedVersions Of(VersionComparisons comparisons) => new(comparisons, ProposedFollowUps.None);

    public VersionReplays Replays => FollowUps.Replays;

    public MockAvailabilities Availabilities => FollowUps.Availabilities;

    /// <summary>The same versions, with these replays.</summary>
    public ProposedVersions WithReplays(VersionReplays replays) => this with { FollowUps = FollowUps with { Replays = replays } };
}
