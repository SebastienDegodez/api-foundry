using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="EditPullRequestDescriptionCommand"/>: the proposal keeps the person's text, refused once approved
/// (P-I6), and is committed.
/// </summary>
public sealed class EditPullRequestDescriptionUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork)
{
    public void Handle(EditPullRequestDescriptionCommand command)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        proposal.EditPullRequestDescription(new PullRequestText(command.Title, command.Body));
        unitOfWork.Commit(proposal);
    }
}
