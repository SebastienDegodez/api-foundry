using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewDeliveryQuery"/>: what approving the proposal would let out (without the examples of
/// rejected items, E1.13), why, and the checks of E1.10 run now; or <see cref="ProposalNotFoundException"/>. Nothing is
/// stored, packed or raised.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class PreviewDeliveryUseCase(IProposalRepository proposals, IDeliverySources deliveries, IUserAuthorization user)
{
    public async ValueTask<DeliveryPreviewViewModel> HandleAsync(PreviewDeliveryQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var proposal = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        DeliveryPreviewBuilder preview = new();
        proposal.DescribeTo(preview);
        var writer = await deliveries.WriterAsync(query.TeamSpaceId, cancellationToken);
        DeliveryCandidate candidate = DeliveryGate.Candidate(proposal, deliveries.Filter, writer);
        return preview.Build(candidate.Files(), DeliveryVerdict.Of(await deliveries.CheckAsync(candidate, cancellationToken)));
    }
}
