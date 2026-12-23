using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ApproveProposalCommand"/>: the proposal names the candidate it would freeze, the checks read that
/// very candidate (awaited) and the proposal approves with their report, refused while an item awaits a decision (P-I1)
/// or a check of what would leave fails (P-I5), freezing exactly what the checks read, and is committed.
/// </summary>
public sealed class ApproveProposalUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDeliverySources deliveries, IUserAuthorization authorization)
{
    public async Task HandleAsync(ApproveProposalCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireChange(command.TeamSpaceId);
        var proposal = await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        var writer = await deliveries.WriterAsync(command.TeamSpaceId, cancellationToken);
        var candidate = proposal.ApprovalCandidate(deliveries.Filter, writer);
        proposal.Approve(candidate, await deliveries.CheckAsync(candidate, cancellationToken));
        await unitOfWork.CommitAsync(proposal, cancellationToken);
    }
}
