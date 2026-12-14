using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The domain's <see cref="IPullRequestWriter"/> of a team space whose language was read already, awaited: it writes the
/// text Foundry generates in that language and reads nothing.
/// </summary>
internal sealed class WrittenInLanguage(Language language, TeamSpaceId teamSpace, PullRequestMarkdown markdown) : IPullRequestWriter
{
    public PullRequestText Write(DomainProposal proposal) =>
        PullRequestTexts.Generated(proposal, _ => language, teamSpace, markdown);
}
