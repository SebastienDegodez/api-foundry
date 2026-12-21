namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the document of each partner company, one per company (<c>partenaire:&lt;company&gt;</c>,
/// FR-601, FR-607), beside the internal view; the « Portail partenaires » reads it through
/// <see cref="IKeptPartnerCataloguesGateway"/>, never the internal view.
/// </summary>
public interface IPartnerCatalogueStoreGateway : IKeptPartnerCataloguesGateway
{
    /// <summary>Replaces the document of its company with the one this pass wrote.</summary>
    Task WriteAsync(PartnerView view, CancellationToken cancellationToken);
}
