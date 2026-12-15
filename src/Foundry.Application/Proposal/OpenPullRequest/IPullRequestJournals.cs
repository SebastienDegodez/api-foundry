using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the raw reads and writes behind the trace of a pull request a person opened (E1.5, E1.13, FR-104, PRD §11 Audit):
/// the clock, the team space's decision journal and its delivered examples journal, the status reader of the APIExamples
/// files, the events of the opening and the log of what could not be kept (<see cref="IPullRequestLog"/>). It holds no rule
/// and catches nothing: <see cref="OpenPullRequestUseCase"/> logs whatever it cannot keep, and
/// <see cref="PullRequestTraces"/> decides.
/// </summary>
public interface IPullRequestJournals : IPullRequestLog
{
    DateTimeOffset Now();

    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ExampleStatuses StatusesOf(ProposedFiles files);

    ValueTask DeliverAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken);

    /// <summary>Publishes the opening, once journaled; a failing handler never fails the opening.</summary>
    Task PublishAsync(PullRequestOpened opened, CancellationToken cancellationToken);

    /// <summary>Publishes the pinned opening the team's rule of automatic merge reacts to (E4.3); a failing handler never fails the opening.</summary>
    Task PublishAsync(ProposalPullRequestOpened opened, CancellationToken cancellationToken);
}
