using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="CheckDeliveryQuery"/>: the verdict of the checks of E1.10 on what the proposal would let out now,
/// its files without the examples of rejected items (E1.13) and its pull request text; or
/// <see cref="ProposalNotFoundException"/>. Nothing is stored, nothing raised.
/// </summary>
public sealed class CheckDeliveryUseCase(IProposalRepository proposals, IDeliverySources deliveries)
{
    public DeliveryVerdict Handle(CheckDeliveryQuery query)
    {
        ProposalId id = new(query.ProposalId);
        var proposal = proposals.Find(id, query.TeamSpaceId) ?? throw new ProposalNotFoundException(id);
        return DeliveryVerdict.Of(DeliveryGate.Check(proposal, deliveries.Filter, deliveries.Writer(query.TeamSpaceId), deliveries.Checks));
    }
}
