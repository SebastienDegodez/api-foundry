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
    public ContractCorrectionDraft Correct(TeamSpaceId teamSpaceId, string contract) =>
        GovernedViews.Draft(corrections.Correct(new CorrectContractQuery(teamSpaceId, contract)));
}
