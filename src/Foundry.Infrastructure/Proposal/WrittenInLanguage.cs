using System.Runtime.ExceptionServices;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The domain's <see cref="IPullRequestWriter"/> of a team space whose language was read already, awaited: it writes the
/// text Foundry generates in that language and reads nothing. When the read failed, the failure is kept and rethrown, with
/// its stack, only when the domain asks for the generated text: a proposal approved already, or whose text a person edited,
/// never needs the language.
/// </summary>
internal sealed class WrittenInLanguage(Func<Language> language, TeamSpaceId teamSpace, PullRequestMarkdown markdown) : IPullRequestWriter
{
    public static WrittenInLanguage Read(Language language, TeamSpaceId teamSpace, PullRequestMarkdown markdown) =>
        new(() => language, teamSpace, markdown);

    public static WrittenInLanguage Failed(ExceptionDispatchInfo failure, TeamSpaceId teamSpace, PullRequestMarkdown markdown) =>
        new(() =>
        {
            failure.Throw();
            return default;
        }, teamSpace, markdown);

    public PullRequestText Write(DomainProposal proposal) =>
        PullRequestTexts.Generated(proposal, _ => language(), teamSpace, markdown);
}
