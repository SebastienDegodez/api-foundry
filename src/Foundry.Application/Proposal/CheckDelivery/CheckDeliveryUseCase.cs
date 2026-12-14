using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="CheckDeliveryQuery"/>: the verdict of the checks of E1.10 on what the proposal would let out now,
/// its files without the examples of rejected items (E1.13) and its pull request text; or
/// <see cref="ProposalNotFoundException"/>. Nothing is stored, nothing raised.
/// </summary>
public sealed class CheckDeliveryUseCase(IProposalRepository proposals, IDeliverySources deliveries)
{
    public async ValueTask<DeliveryVerdict> HandleAsync(CheckDeliveryQuery query, CancellationToken cancellationToken)
    {
        ProposalId id = new(query.ProposalId);
        var proposal = await proposals.FindAsync(id, query.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(id);
        var writer = await deliveries.WriterAsync(query.TeamSpaceId, cancellationToken);
        return DeliveryVerdict.Of(await deliveries.CheckAsync(DeliveryGate.Candidate(proposal, deliveries.Filter, writer), cancellationToken));
    }
}
