using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>What the contract of a partner company is read from (EP-006-S10): the documents the pass kept for the company, and the journal of the decisions. It forwards, and decides nothing.</summary>
internal sealed class PartnerClientContractSources(
    IKeptPartnerCataloguesGateway views, IKeptPartnerMocksGateway mocks, IKeptPartnerDecisionsGateway journal) : IPartnerClientContractSources
{
    public Task<PartnerView?> ReadAsync(PartnerCompanyId company, CancellationToken cancellationToken) => views.ReadAsync(company, cancellationToken);

    public Task<PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken) => mocks.MocksOfAsync(company, cancellationToken);

    public Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken) => journal.ReadAsync(cancellationToken);

    public Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) => journal.ReadMasksAsync(cancellationToken);
}
