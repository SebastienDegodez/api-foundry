using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the catalogue it read, one document per audience (here the internal view only), and
/// where the portal reads it through <see cref="IKeptCatalogueGateway"/>; the portal never reads Microcks.
/// </summary>
public interface ICatalogueStoreGateway : IKeptCatalogueGateway
{
    /// <summary>Replaces the internal view with the one this pass read.</summary>
    Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken);
}
