using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveOpenedPullRequestQuery"/> (E1.5, E1.13): the address of the last pull request the journal
/// keeps for the proposal, and the branch its approved snapshot delivers from. A proposal the team space does not hold is
/// refused (<see cref="ProposalNotFoundException"/>); an opening the journal does not keep, with
/// <see cref="OpenedPullRequestNotFoundException"/>. Nothing is written.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveOpenedPullRequestUseCase(IProposalRepository proposals, IOpenedPullRequestSources sources, IUserAuthorization user)
{
    public async ValueTask<OpenedPullRequest> HandleAsync(RetrieveOpenedPullRequestQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var proposal = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        var opening = (await sources.DecisionsAsync(query.TeamSpaceId, cancellationToken)).LastOrDefault(decided => decided.OpensThePullRequestOf(query.ProposalId));
        if (opening is null || !proposal.IsApproved())
        {
            throw new OpenedPullRequestNotFoundException(query.ProposalId.Value);
        }

        return new OpenedPullRequest(new Uri(opening.Ruling.Verdict.Reason.Text, UriKind.RelativeOrAbsolute), proposal.ApprovedSnapshot().DeliveryBranch(query.ProposalId));
    }
}
