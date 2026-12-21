using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the view of the catalogue of each partner company the last pass kept (FR-601, FR-101), as the « Portail partenaires » reads it.</summary>
public interface IKeptPartnerCataloguesGateway
{
    /// <summary>The view of this company the last pass wrote; none before the first one.</summary>
    Task<PartnerCatalogue?> ReadAsync(PartnerCompanyId company, CancellationToken cancellationToken);
}
