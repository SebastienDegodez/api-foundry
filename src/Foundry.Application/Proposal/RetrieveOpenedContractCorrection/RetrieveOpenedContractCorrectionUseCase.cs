using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveOpenedContractCorrectionQuery"/> (E1.9, E1.13): the contract is corrected again, as its pull
/// request did, and the opening is read back from the contract changes journal (<see cref="OpenedContractChanges"/>).
/// Nothing is written.
/// </summary>
public sealed class RetrieveOpenedContractCorrectionUseCase(IContractCorrectionAnswers correct, IOpenedContractChanges changes)
{
    public async ValueTask<OpenedPullRequest> HandleAsync(RetrieveOpenedContractCorrectionQuery query, CancellationToken cancellationToken)
    {
        var correction = await correct.CorrectAsync(query.TeamSpaceId, query.Correction.Contract, cancellationToken);
        return OpenedContractChanges.Of(correction, query.Correction.Previewed, ContractChange.Correction,
            await changes.DeliveriesAsync(query.TeamSpaceId, cancellationToken));
    }
}
