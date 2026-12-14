using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the catalogue the last pass of the projection kept, as the portal reads it; the portal never reads Microcks.</summary>
public interface IKeptCatalogueGateway
{
    /// <summary>The internal view of the last pass; none before the first one.</summary>
    Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken);
}
