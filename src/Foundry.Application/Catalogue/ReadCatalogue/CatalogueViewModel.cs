using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model: the APIs of the catalogue the filter keeps, one per name; when the catalogue was last verified, how long
/// ago, whether that verification is stale, what the filters count, the protocols the protocol filter offers, the « Changements récents »
/// panel and the « Fiabilité du catalogue » panel.
/// </summary>
public sealed record CatalogueViewModel
{
    public CatalogueViewModel(IEnumerable<CatalogueApiViewModel> apis)
    {
        Apis = [.. apis];
    }

    public IReadOnlyList<CatalogueApiViewModel> Apis { get; }

    /// <summary>The date of the last pass of the projection; none before the first one.</summary>
    public DateTimeOffset? VerifiedAt { get; init; }

    /// <summary>How long ago the last pass ran, to the minute; none before the first one.</summary>
    public TimeSpan? Age { get; init; }

    /// <summary>Whether the last verification is older than the staleness threshold.</summary>
    public bool Stale { get; init; }

    /// <summary>The protocols the protocol filter offers.</summary>
    public required ApiProtocols Protocols { get; init; }

    /// <summary>The APIs and teams listed, and how many APIs each scope would list under the other filters (EP-001-S19).</summary>
    public CatalogueCountsViewModel Counts { get; init; } = CatalogueCountsViewModel.None;

    /// <summary>The team spaces of the person who reads: « Mes API » are theirs, even when one owns no API (FR-501).</summary>
    public IReadOnlyList<TeamSpaceId> MyTeams { get; init; } = [];

    /// <summary>The « Fiabilité du catalogue » panel, over the whole catalogue; none before the first pass (EP-001-S20).</summary>
    public CatalogueReliabilityViewModel? Reliability { get; init; }

    /// <summary>The « Changements récents » panel: one line per comparison kept, the most recent first.</summary>
    public IReadOnlyList<RecentChangeViewModel> RecentChanges { get; init; } = [];

    /// <summary>
    /// The divergences of the panel (EP-001-S21, Q3): those no team accepted, the most recently seen first, at most
    /// <see cref="RecentDivergenceViewModel.Most"/>, whatever the filters.
    /// </summary>
    public IReadOnlyList<RecentDivergenceViewModel> RecentDivergences { get; init; } = [];
}
