using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the catalogue it read, one document per audience (here the internal view only), and
/// where the portal reads it; the portal never reads Microcks.
/// </summary>
public interface ICatalogueStoreGateway
{
    /// <summary>Replaces the internal view with the one this pass read.</summary>
    Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken);

    /// <summary>The internal view of the last pass; none before the first one.</summary>
    Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken);
}
