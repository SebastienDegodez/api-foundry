using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the raw reads and writes behind the trace of a pull request a person opened (E1.5, E1.13, FR-104, PRD §11 Audit):
/// the clock, the team space's decision journal and its delivered examples journal, and the status reader of the APIExamples
/// files. It holds no rule and catches nothing: <see cref="OpenPullRequestUseCase"/> logs whatever it cannot keep, and
/// <see cref="PullRequestTraces"/> decides.
/// </summary>
public interface IPullRequestJournals
{
    DateTimeOffset Now();

    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ExampleStatuses StatusesOf(ProposedFiles files);

    ValueTask DeliverAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken);
}
