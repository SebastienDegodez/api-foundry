namespace Foundry.Domain.Catalogue;

/// <summary>
/// A pass of the projection (FR-101, FR-301, FR-302, FR-305): when it ran, and what it kept of the proposed versions, their
/// comparisons, their replays and their availability on the mock.
/// </summary>
public sealed record CataloguePass(DateTimeOffset At, ProposedVersions Proposed)
{
    /// <summary>A pass that kept these comparisons, no replay and no availability.</summary>
    public CataloguePass(DateTimeOffset at, VersionComparisons comparisons)
        : this(at, ProposedVersions.Of(comparisons))
    {
    }

    public VersionComparisons Comparisons => Proposed.Comparisons;

    public VersionReplays Replays => Proposed.Replays;

    public MockAvailabilities Availabilities => Proposed.Availabilities;
}
