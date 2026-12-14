using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the catalogue it read, one document per audience (here the internal view only), and
/// where the portal reads it; the portal never reads Microcks.
/// </summary>
public interface ICatalogueStoreGateway
{
    /// <summary>Replaces the internal view with the one this pass read.</summary>
    void Write(InternalCatalogue catalogue);

    /// <summary>The internal view of the last pass; none before the first one.</summary>
    InternalCatalogue? Read();

    /// <summary>The async twin of <see cref="Write"/>.</summary>
    Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Read"/>.</summary>
    Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken);
}
