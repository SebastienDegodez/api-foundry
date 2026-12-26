using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="EditPullRequestDescriptionCommand"/>: the proposal keeps the person's text, refused once approved
/// (P-I6), and is committed.
/// </summary>
public sealed class EditPullRequestDescriptionUseCase(IProposalAccess proposals, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(EditPullRequestDescriptionCommand command, CancellationToken cancellationToken)
    {
        var proposal = await proposals.ToTakeFurtherAsync(command.ProposalId, command.TeamSpaceId, cancellationToken);
        proposal.EditPullRequestDescription(new PullRequestText(command.Title, command.Body));
        await unitOfWork.CommitAsync(proposal, cancellationToken);
    }
}
