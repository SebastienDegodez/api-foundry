using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IPullRequestJournals"/>: forwards each read and write to the clock, the decision journal, the
/// delivered examples journal and the status reader. It decides nothing and catches nothing: the rule is in
/// <see cref="PullRequestTraces"/>.
/// </summary>
internal sealed class PullRequestJournals(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries,
    IDecisionClock clock, IExampleStatuses statuses) : IPullRequestJournals
{
    public DateTimeOffset Now() => clock.Now();

    public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) => journal.Record(teamSpaceId, decided);

    public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => journal.Decisions(teamSpaceId);

    public ExampleStatuses StatusesOf(ProposedFiles files) => statuses.Of(files);

    public void Deliver(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened) => deliveries.Record(teamSpaceId, opened);
}
