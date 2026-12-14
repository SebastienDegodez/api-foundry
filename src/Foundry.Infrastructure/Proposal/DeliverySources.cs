using System.Runtime.ExceptionServices;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// Proposal's <see cref="IDeliverySources"/>: wires the rejection filter and the checks it is given, and the team space's
/// language and wording, to the pure texts of <see cref="PullRequestTexts"/>. Owns no rule: it decides nothing and branches
/// on no business value.
/// </summary>
public sealed class DeliverySources(IRejectionFilter filter, IAsyncDeliveryChecks checks, IPullRequestLanguagesGateway languages,
    IPullRequestWording wording, ReviewPage reviewPage) : IDeliverySources
{
    private readonly PullRequestMarkdown markdown = new(wording, reviewPage);

    public IRejectionFilter Filter => filter;

    public IDeliveryChecks Checks => checks;

    public IPullRequestWriter Writer(TeamSpaceId teamSpace) => new GeneratedPullRequestText(languages, teamSpace, markdown);

    public PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace) =>
        PullRequestTexts.Describe(proposal, languages.Of, teamSpace, markdown);

    public ValueTask<CheckReport> CheckAsync(DeliveryCandidate candidate, CancellationToken cancellationToken) =>
        checks.CheckAsync(candidate, cancellationToken);

    public async ValueTask<IPullRequestWriter> WriterAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        try
        {
            return WrittenInLanguage.Read(await languages.OfAsync(teamSpace, cancellationToken), teamSpace, markdown);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            return WrittenInLanguage.Failed(ExceptionDispatchInfo.Capture(failure), teamSpace, markdown);
        }
    }

    public async ValueTask<PullRequestDescription> DescribeAsync(DomainProposal proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var language = await languages.OfAsync(teamSpace, cancellationToken);
        return PullRequestTexts.Describe(proposal, _ => language, teamSpace, markdown);
    }
}
