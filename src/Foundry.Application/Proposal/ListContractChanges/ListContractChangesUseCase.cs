using Foundry.Application.Shared;
namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListContractChangesQuery"/>: what the team space's own journal holds, most recent first, by the
/// time each was opened and not by the order the journal kept them in (§11 Isolation). It changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListContractChangesUseCase(IKeptContractChangesGateway journal, IUserAuthorization user)
{
    public async Task<ContractChangeHistoryViewModel> HandleAsync(ListContractChangesQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return new(new((await journal.DeliveriesAsync(query.TeamSpaceId, cancellationToken)).OrderByDescending(delivered => delivered.Delivered.Stamp.DecidedAt)));
    }
}
