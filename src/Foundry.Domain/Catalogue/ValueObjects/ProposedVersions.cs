namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a pass of the projection keeps of the versions the pull requests propose (FR-301, FR-302): their comparisons with the
/// version in force, and the replays prepared for them.
/// </summary>
public sealed record ProposedVersions(VersionComparisons Comparisons, VersionReplays Replays)
{
    /// <summary>These comparisons, no replay prepared.</summary>
    public static ProposedVersions Of(VersionComparisons comparisons) => new(comparisons, VersionReplays.None);
}
