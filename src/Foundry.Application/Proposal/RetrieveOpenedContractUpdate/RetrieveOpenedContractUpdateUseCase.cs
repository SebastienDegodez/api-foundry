using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveOpenedContractUpdateQuery"/> (E2.10, E1.13): the last opening the contract changes journal
/// keeps for that API and previewed digest, its address and its branch, as the command journaled them
/// (<see cref="OpenedContractChanges"/>). Nothing is updated again, nothing is written.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveOpenedContractUpdateUseCase(IOpenedContractChanges changes, IUserAuthorization user)
{
    public async ValueTask<OpenedPullRequest> HandleAsync(RetrieveOpenedContractUpdateQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return OpenedContractChanges.Of(await changes.DeliveriesAsync(query.TeamSpaceId, cancellationToken), ContractChange.Update,
            query.Update.Subject, query.Update.Previewed, query.Update.Api.DisplayName());
    }
}
