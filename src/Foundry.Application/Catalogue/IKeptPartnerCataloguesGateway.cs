using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the document of each partner company the last pass kept (FR-601, FR-607, FR-101), as the « Portail partenaires » reads it.</summary>
public interface IKeptPartnerCataloguesGateway
{
    /// <summary>The document of this company the last pass wrote; none before the first one.</summary>
    Task<PartnerView?> ReadAsync(PartnerCompanyId company, CancellationToken cancellationToken);
}
