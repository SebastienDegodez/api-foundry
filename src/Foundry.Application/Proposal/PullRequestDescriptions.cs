using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull request description of a proposal, in its team space's language (E1.10, E1.20, E1.21): read by the preview
/// and the web page, written into the approved snapshot when nobody edited it, and carried as it is by a pull request or
/// the CLI. One writer for every reader.
/// </summary>
public sealed class PullRequestDescriptions
{
    private readonly IPullRequestLanguagesGateway languages;
    private readonly PullRequestMarkdown markdown;

    public PullRequestDescriptions(IPullRequestLanguagesGateway languages, IPullRequestWording wording, ReviewPage reviewPage)
    {
        this.languages = languages;
        markdown = new PullRequestMarkdown(wording, reviewPage);
    }

    /// <summary>The description as it stands: the person's or frozen text, or Foundry's.</summary>
    public PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace)
    {
        PullRequestDescriptionBuilder builder = new();
        proposal.DescribeTo(builder);
        return builder.Build(languages.Of(teamSpace), markdown);
    }

    /// <summary>Writes the text Foundry generates for a proposal of that team space.</summary>
    public IPullRequestWriter Writer(TeamSpaceId teamSpace)
    {
        return new GeneratedText(languages, teamSpace, markdown);
    }

    private sealed class GeneratedText(IPullRequestLanguagesGateway languages, TeamSpaceId teamSpace, PullRequestMarkdown markdown) : IPullRequestWriter
    {
        public PullRequestText Write(DomainProposal proposal)
        {
            PullRequestDescriptionBuilder builder = new();
            proposal.DescribeTo(builder);
            return builder.Generated(languages.Of(teamSpace), markdown);
        }
    }
}
