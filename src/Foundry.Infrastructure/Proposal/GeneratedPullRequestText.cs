using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The domain's <see cref="IPullRequestWriter"/> of a team space: writes the text Foundry generates when the gate asks for
/// it, reading the team space's language at that moment and not before.
/// </summary>
internal sealed class GeneratedPullRequestText(IPullRequestLanguagesGateway languages, TeamSpaceId teamSpace, PullRequestMarkdown markdown)
    : IPullRequestWriter
{
    public PullRequestText Write(DomainProposal proposal) =>
        PullRequestTexts.Generated(proposal, languages.Of, teamSpace, markdown);
}
