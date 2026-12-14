using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IContractTrafficUpdates"/>: asks Contract governance's published
/// <see cref="IContractUpdates"/> and translates the answer. Decides nothing.
/// </summary>
internal sealed class GovernedUpdates(IContractUpdates updates) : IContractTrafficUpdates
{
    public ContractCorrectionDraft Update(TeamSpaceId teamSpaceId, ApiIdentity api) =>
        GovernedViews.Draft(updates.Update(new UpdateContractToTrafficQuery(teamSpaceId, api)));
}
