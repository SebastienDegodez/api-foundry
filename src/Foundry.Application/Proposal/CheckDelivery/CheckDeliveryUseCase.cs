using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="CheckDeliveryQuery"/>: the verdict of the checks of E1.10 on what the proposal would let out now,
/// its files without the examples of rejected items (E1.13) and its pull request text; or
/// <see cref="ProposalNotFoundException"/>. Nothing is stored, nothing raised.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class CheckDeliveryUseCase(IProposalRepository proposals, IDeliverySources deliveries, IUserAuthorization user)
{
    public async ValueTask<DeliveryVerdict> HandleAsync(CheckDeliveryQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        ProposalId id = new(query.ProposalId);
        var proposal = await proposals.FindAsync(id, query.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(id);
        var writer = await deliveries.WriterAsync(query.TeamSpaceId, cancellationToken);
        return DeliveryVerdict.Of(await deliveries.CheckAsync(DeliveryGate.Candidate(proposal, deliveries.Filter, writer), cancellationToken));
    }
}
