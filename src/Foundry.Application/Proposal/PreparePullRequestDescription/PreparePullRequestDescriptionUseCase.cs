using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreparePullRequestDescriptionQuery"/>: the description of the proposal's pull request in its team
/// space's language, or <see cref="ProposalNotFoundException"/>.
/// </summary>
public sealed class PreparePullRequestDescriptionUseCase(IProposalRepository proposals, IDeliverySources deliveries)
{
    public PullRequestDescription Handle(PreparePullRequestDescriptionQuery query)
    {
        return deliveries.Describe(proposals.Find(query.ProposalId, query.TeamSpaceId)
            ?? throw new ProposalNotFoundException(query.ProposalId), query.TeamSpaceId);
    }
}
