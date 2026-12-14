namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectCatalogueUseCase"/> (FR-102, NFR-02, NFR-03, EP-001-S10): the contract / traffic divergences
/// Test design counted for each API in the window of traffic that ends at the pass, its duration that of the staleness
/// threshold of the instance. Owned by the catalogue, so that no use case of the catalogue calls the use case of Test
/// design, nor reaches the decisions of a team: the adapter asks Test design's published query and brings back numbers and
/// dates only, never a value of the traffic.
/// </summary>
public interface ITrafficDivergencesGateway
{
    /// <summary>The divergences counted of each API whose traffic was counted in the window that ends at <paramref name="pass"/>; an API with no call counted is not listed.</summary>
    IReadOnlyList<CountedApiDivergences> CountedUntil(DateTimeOffset pass);

    /// <summary>The async twin of <see cref="CountedUntil"/>.</summary>
    ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken);
}
