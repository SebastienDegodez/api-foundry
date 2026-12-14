using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IContractCorrectionAnswers"/>: asks Contract governance's published
/// <see cref="IContractCorrections"/> and translates the answer. Decides nothing.
/// </summary>
internal sealed class GovernedCorrections(IContractCorrections corrections) : IContractCorrectionAnswers
{
    public async ValueTask<ContractCorrectionDraft> CorrectAsync(TeamSpaceId teamSpaceId, string contract, CancellationToken cancellationToken) =>
        GovernedViews.Draft(await corrections.CorrectAsync(new CorrectContractQuery(teamSpaceId, contract), cancellationToken));
}
