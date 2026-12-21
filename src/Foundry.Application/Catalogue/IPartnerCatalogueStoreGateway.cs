using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the view of the catalogue of each partner company, one document per company
/// (<c>partenaire:&lt;company&gt;</c>, FR-601), beside the internal view; the « Portail partenaires » reads it through
/// <see cref="IKeptPartnerCataloguesGateway"/>, never the internal view.
/// </summary>
public interface IPartnerCatalogueStoreGateway : IKeptPartnerCataloguesGateway
{
    /// <summary>Replaces the view of its company with the one this pass wrote.</summary>
    Task WriteAsync(PartnerCatalogue catalogue, CancellationToken cancellationToken);
}
