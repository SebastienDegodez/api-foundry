using Foundry.Domain.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>
/// Describes the pull request that will carry a proposal, in its team space's language (E1.10, E1.21). The person's own
/// language is not an input.
/// </summary>
public sealed class PreparePullRequestDescriptionUseCase(IProposals proposals, IPullRequestLanguages languages)
{
    public PullRequestDescriptionViewModel Prepare(ProposalId proposalId, TeamSpaceId teamSpaceId)
    {
        var proposal = proposals.Find(proposalId, teamSpaceId) ?? throw new ProposalNotFoundException(proposalId);
        return new PullRequestDescriptionViewModel(languages.PullRequestLanguage(teamSpaceId), [.. proposal.Files.Select(file => file.Path)]);
    }
}
