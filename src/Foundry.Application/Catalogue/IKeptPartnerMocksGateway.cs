using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the mocks the pass of the partner views last wrote for a company (FR-604), a document of its own beside the view of
/// the company, so that the pages of the « Portail partenaires » never read the texts of the contracts.
/// </summary>
public interface IKeptPartnerMocksGateway
{
    /// <summary>The mocks of this very partnership; none when no pass wrote them, or when they cannot be read, which is not the same as no mock.</summary>
    Task<PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken);
}

/// <summary>Port: where the pass of the partner views keeps the mocks of each company.</summary>
public interface IPartnerMockStoreGateway : IKeptPartnerMocksGateway
{
    /// <summary>Replaces the mocks of this company.</summary>
    Task WriteAsync(PartnerCompanyId company, PartnerMocks mocks, CancellationToken cancellationToken);
}
