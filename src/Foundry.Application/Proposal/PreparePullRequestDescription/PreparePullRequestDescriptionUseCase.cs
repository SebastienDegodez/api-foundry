using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreparePullRequestDescriptionQuery"/>: the description of the proposal's pull request in its team
/// space's language, or <see cref="ProposalNotFoundException"/>.
/// </summary>
public sealed class PreparePullRequestDescriptionUseCase(IProposalRepository proposals, PullRequestDescriptions descriptions)
{
    public PullRequestDescription Handle(PreparePullRequestDescriptionQuery query)
    {
        return descriptions.Describe(proposals.Find(query.ProposalId, query.TeamSpaceId)
            ?? throw new ProposalNotFoundException(query.ProposalId), query.TeamSpaceId);
    }
}
