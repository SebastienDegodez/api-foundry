using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="EditPullRequestDescriptionCommand"/>: the proposal keeps the person's text, refused once approved
/// (P-I6), and is committed.
/// </summary>
public sealed class EditPullRequestDescriptionUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IUserAuthorization authorization)
{
    public async Task HandleAsync(EditPullRequestDescriptionCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireChange(command.TeamSpaceId);
        var proposal = await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        proposal.EditPullRequestDescription(new PullRequestText(command.Title, command.Body));
        await unitOfWork.CommitAsync(proposal, cancellationToken);
    }
}
