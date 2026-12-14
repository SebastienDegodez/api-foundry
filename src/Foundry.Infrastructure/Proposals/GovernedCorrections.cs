using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IContractCorrectionAnswers"/>: asks Contract governance's published
/// <see cref="IContractCorrections"/> and translates the answer. Decides nothing. The published query is synchronous until
/// Contract governance converts its use cases: its twin answers what the query answers, with no wait on a task.
/// </summary>
internal sealed class GovernedCorrections(IContractCorrections corrections) : IContractCorrectionAnswers
{
    public ContractCorrectionDraft Correct(TeamSpaceId teamSpaceId, string contract) =>
        GovernedViews.Draft(corrections.Correct(new CorrectContractQuery(teamSpaceId, contract)));

    public ValueTask<ContractCorrectionDraft> CorrectAsync(TeamSpaceId teamSpaceId, string contract, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Correct(teamSpaceId, contract));
    }
}
