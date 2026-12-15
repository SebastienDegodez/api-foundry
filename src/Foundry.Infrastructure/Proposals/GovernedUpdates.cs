using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IContractTrafficUpdates"/>: asks Contract governance's published
/// <see cref="IContractUpdates"/> and translates the answer. The refusal of Contract governance is translated into Proposal's own exception. Decides nothing.
/// </summary>
internal sealed class GovernedUpdates(IContractUpdates updates) : IContractTrafficUpdates
{
    public async ValueTask<ContractCorrectionDraft> UpdateAsync(TeamSpaceId teamSpaceId, ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return GovernedViews.Draft(await updates.UpdateAsync(new UpdateContractToTrafficQuery(teamSpaceId, api), cancellationToken));
        }
        catch (ContractDeparturesNotFoundException notFound)
        {
            throw new ProposedDivergenceNotFoundException(notFound.Api, notFound);
        }
    }
}
