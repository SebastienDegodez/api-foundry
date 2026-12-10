using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model: the APIs of the catalogue the filter keeps, one per name; when the catalogue was last verified, how long
/// ago, whether that verification is stale, and the protocols the protocol filter offers.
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
    public IReadOnlyList<ApiProtocol> Protocols { get; init; } = [];
}
