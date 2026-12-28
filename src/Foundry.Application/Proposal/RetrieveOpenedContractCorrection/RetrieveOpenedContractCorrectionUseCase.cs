using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveOpenedContractCorrectionQuery"/> (E1.9, E1.13): the last opening the contract changes journal
/// keeps for that contract and previewed digest, its address and its branch, as the command journaled them
/// (<see cref="OpenedContractChanges"/>). Nothing is corrected again, nothing is written.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveOpenedContractCorrectionUseCase(IOpenedContractChanges changes, IUserAuthorization user)
{
    public async ValueTask<OpenedPullRequest> HandleAsync(RetrieveOpenedContractCorrectionQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return OpenedContractChanges.Of(await changes.DeliveriesAsync(query.TeamSpaceId, cancellationToken), ContractChange.Correction,
            query.Correction.Subject, query.Correction.Previewed, query.Correction.Contract);
    }
}
