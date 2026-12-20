using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the catalogue the last pass of the projection kept, as the portal reads it; the portal never reads Microcks.</summary>
public interface IKeptCatalogueGateway
{
    /// <summary>The internal view of the last pass; none before the first one.</summary>
    Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The APIs private to their owner team (A5.2), which a use case hides from every other person with
    /// <see cref="SeenCatalogue"/>; none where no decision is kept, as in a store of the projection alone.
    /// </summary>
    Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.None);
}
