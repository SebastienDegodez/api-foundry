using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ApproveProposalCommand"/>: the proposal approves itself through the delivery gate, refused while an
/// item awaits a decision (P-I1) or a check of what would leave fails (P-I5), freezing exactly what the checks read, and
/// is committed.
/// </summary>
public sealed class ApproveProposalUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDeliverySources deliveries)
{
    public void Handle(ApproveProposalCommand command)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        DeliveryGate.Approve(proposal, deliveries.Filter, deliveries.Writer(command.TeamSpaceId), deliveries.Checks);
        unitOfWork.Commit(proposal);
    }
}
