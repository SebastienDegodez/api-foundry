using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewDeliveryQuery"/>: what approving the proposal would let out (without the examples of
/// rejected items, E1.13), why, and the checks of E1.10 run now; or <see cref="ProposalNotFoundException"/>. Nothing is
/// stored, packed or raised.
/// </summary>
public sealed class PreviewDeliveryUseCase(IProposalRepository proposals, IDeliverySources deliveries)
{
    public async ValueTask<DeliveryPreviewViewModel> HandleAsync(PreviewDeliveryQuery query, CancellationToken cancellationToken)
    {
        var proposal = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        DeliveryPreviewBuilder preview = new();
        proposal.DescribeTo(preview);
        var writer = await deliveries.WriterAsync(query.TeamSpaceId, cancellationToken);
        DeliveryCandidate candidate = DeliveryGate.Candidate(proposal, deliveries.Filter, writer);
        return preview.Build(candidate.Files(), DeliveryVerdict.Of(await deliveries.CheckAsync(candidate, cancellationToken)));
    }
}
