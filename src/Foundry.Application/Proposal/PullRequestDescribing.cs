using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull request description of a proposal, in its team space's language (E1.10, E1.20, E1.21): read by the preview
/// and the web page, written into the approved snapshot when nobody edited it, and carried as it is by a pull request or
/// the CLI. One writer for every reader. Pure: the ports come in as arguments, nothing is kept between two calls.
/// </summary>
public static class PullRequestDescribing
{
    /// <summary>The description as it stands: the person's or frozen text, or Foundry's.</summary>
    public static PullRequestDescription Describe(IPullRequestLanguagesGateway languages, IPullRequestWording wording,
        ReviewPage reviewPage, DomainProposal proposal, TeamSpaceId teamSpace)
    {
        PullRequestDescriptionBuilder builder = new();
        proposal.DescribeTo(builder);
        return builder.Build(languages.Of(teamSpace), new PullRequestMarkdown(wording, reviewPage));
    }

    /// <summary>The text Foundry generates for a proposal of that team space, whatever a person edited.</summary>
    public static PullRequestText Write(IPullRequestLanguagesGateway languages, IPullRequestWording wording,
        ReviewPage reviewPage, TeamSpaceId teamSpace, DomainProposal proposal)
    {
        PullRequestDescriptionBuilder builder = new();
        proposal.DescribeTo(builder);
        return builder.Generated(languages.Of(teamSpace), new PullRequestMarkdown(wording, reviewPage));
    }
}
