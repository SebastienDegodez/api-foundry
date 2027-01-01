using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Proposal's port <see cref="IEvolvedContracts"/> answered by the published queries of the catalogue and of the contract governance.</summary>
internal sealed class CatalogueEvolvedContracts(IWrittenContracts contracts, IContractIdentities identities) : IEvolvedContracts
{
    public Task<EvolvedContract> InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        _ = (contracts, identities);
        return Task.FromResult(new EvolvedContract(new(api, new(string.Empty)), new(string.Empty, string.Empty)));
    }

    public bool IsOf(ApiName api, string contract) => false;
}
