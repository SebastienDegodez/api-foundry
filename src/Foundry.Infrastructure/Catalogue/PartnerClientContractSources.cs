using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>What the contract of a partner company is read from (EP-006-S10): the documents the pass kept for the company, the journals of the decisions and of the visibility, and the declaration of the sandbox repository.</summary>
internal sealed class PartnerClientContractSources(
    IKeptPartnerCataloguesGateway views, IKeptPartnerMocksGateway mocks, IKeptPartnerDecisionsGateway journal,
    IKeptVisibilitiesGateway visibilities, IKeptSandboxRepositoryGateway sandbox) : IPartnerClientContractSources
{
    public Task<PartnerView?> ReadAsync(PartnerCompanyId company, CancellationToken cancellationToken) => views.ReadAsync(company, cancellationToken);

    public Task<PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken) => mocks.MocksOfAsync(company, cancellationToken);

    public Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken) => journal.ReadAsync(cancellationToken);

    public Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) => journal.ReadMasksAsync(cancellationToken);

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    public async Task<bool> HasSandboxAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await sandbox.CurrentAsync(cancellationToken) is not null;
        }
        catch (InvalidDataException)
        {
            // One was declared: an administrator declares it again.
            return true;
        }
    }
}
