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
    public async Task HandleAsync(ApproveProposalCommand command, CancellationToken cancellationToken)
    {
        var proposal = await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        var writer = await deliveries.WriterAsync(command.TeamSpaceId, cancellationToken);
        DeliveryGate.Approve(proposal, deliveries.Filter, writer, deliveries.Checks);
        await unitOfWork.CommitAsync(proposal, cancellationToken);
    }
}
