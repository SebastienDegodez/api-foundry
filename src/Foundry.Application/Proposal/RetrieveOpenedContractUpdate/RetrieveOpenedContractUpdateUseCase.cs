using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveOpenedContractUpdateQuery"/> (E2.10, E1.13): the contract is updated to its traffic again, as
/// its pull request did, and the opening is read back from the contract changes journal (<see cref="OpenedContractChanges"/>).
/// Nothing is written.
/// </summary>
public sealed class RetrieveOpenedContractUpdateUseCase(IContractTrafficUpdates update, IOpenedContractChanges changes)
{
    public async ValueTask<OpenedPullRequest> HandleAsync(RetrieveOpenedContractUpdateQuery query, CancellationToken cancellationToken)
    {
        var correction = await update.UpdateAsync(query.TeamSpaceId, query.Update.Api, cancellationToken);
        return OpenedContractChanges.Of(correction, query.Update.Previewed, ContractChange.Update,
            await changes.DeliveriesAsync(query.TeamSpaceId, cancellationToken));
    }
}
