using Foundry.Domain.SharedKernel;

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

    public VersionCalls Calls => FollowUps.Calls;

    /// <summary>The same versions but those of the APIs of these names, with their replays (A5.2).</summary>
    public ProposedVersions Except(IReadOnlySet<ApiName> names)
    {
        var kept = Comparisons.Except(names);
        return new(kept, FollowUps.WithReplays(Replays.KeptFor(kept)));
    }

    /// <summary>The same versions, with these replays.</summary>
    public ProposedVersions WithReplays(VersionReplays replays) => this with { FollowUps = FollowUps.WithReplays(replays) };

    /// <summary>The same versions, with these calls counted.</summary>
    public ProposedVersions WithCalls(VersionCalls calls) => this with { FollowUps = FollowUps.WithCalls(calls) };
}
