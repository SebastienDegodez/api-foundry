using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull request text of a proposal (E1.10, E1.20, E1.21): the description read by the preview and the web page, and the
/// text Foundry generates, written into the approved snapshot when nobody edited it. Pure: the team space's language is
/// read through the function given, after the proposal is described, and nothing is kept between two calls.
/// </summary>
public static class PullRequestTexts
{
    /// <summary>The description as it stands: the person's or frozen text, or Foundry's.</summary>
    public static PullRequestDescription Describe(DomainProposal proposal, Func<TeamSpaceId, Language> languageOf,
        TeamSpaceId teamSpace, IPullRequestWording wording, ReviewPage reviewPage)
    {
        PullRequestDescriptionBuilder builder = new();
        proposal.DescribeTo(builder);
        return builder.Build(languageOf(teamSpace), wording, reviewPage);
    }

    /// <summary>The text Foundry generates for a proposal of that team space, whatever a person edited.</summary>
    public static PullRequestText Generated(DomainProposal proposal, Func<TeamSpaceId, Language> languageOf,
        TeamSpaceId teamSpace, IPullRequestWording wording, ReviewPage reviewPage)
    {
        PullRequestDescriptionBuilder builder = new();
        proposal.DescribeTo(builder);
        return builder.Generated(languageOf(teamSpace), wording, reviewPage);
    }
}
