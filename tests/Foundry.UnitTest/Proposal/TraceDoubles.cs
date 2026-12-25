using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Proposals;
using Foundry.SharedKernel.Events;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The traces of the proposal's use cases as the tests build them: the journals of a pull request, the logs they tell, and
/// the use case opening pull requests on them. A test names only the journal or the log it observes; the others keep
/// nothing, the null objects the use cases used to take as constructor overloads.
/// </summary>
internal static class TraceDoubles
{
    /// <summary>The journals of a pull request that keep nothing and read nothing: a use case whose tests are about another rule.</summary>
    internal static IPullRequestJournals Untraced() => new UntracedJournals();

    /// <summary>
    /// The journals of a pull request on a decision journal and a clock; the delivered examples are kept nowhere. Unless
    /// given, the events are published to no handler and the log is silent.
    /// </summary>
    internal static IPullRequestJournals Journals(IDecisionJournalGateway journal, IDecisionClock clock, IDomainEventPublisher? events = null,
        IPullRequestLog? log = null) =>
        new PullRequestJournals(journal, new NowhereDeliveries(), clock, new NoExampleStatuses(), events ?? new PublishedEvents(), log ?? new SilentPullRequestLog());

    /// <summary>The journals of a pull request on a decision journal, a delivered examples journal and a clock; no status is read.</summary>
    internal static IPullRequestJournals Journals(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries,
        IDecisionClock clock, IPullRequestLog? log = null) =>
        new PullRequestJournals(journal, deliveries, clock, new NoExampleStatuses(), new PublishedEvents(), log ?? new SilentPullRequestLog());

    /// <summary>A use case opening pull requests on these journals; unless given, untraced.</summary>
    internal static OpenPullRequestUseCase OpenPullRequest(IProposalRepository proposals, IUnitOfWork unitOfWork,
        IDeliverySources deliveries, IPullRequestForgeGateway forge, IProposalRepositoryReads reads,
        Foundry.Application.Proposal.IRepositoryOwners owners, IPullRequestJournals? journals = null, ITeamSpaceAssignments? assignments = null) =>
        new(proposals.ToChange(), unitOfWork, new OpenPullRequestSources(reads, owners, deliveries, assignments ?? Assigned.Nothing), forge, journals ?? Untraced());

    /// <summary>The query reading back the pull request a proposal opened, from that decision journal.</summary>
    internal static RetrieveOpenedPullRequestUseCase RetrieveOpenedPullRequest(IProposalRepository proposals, IDecisionJournalGateway journal) =>
        new(proposals, new OpenedPullRequestSources(journal));

    /// <summary>A contract changes log that keeps nothing.</summary>
    internal static IContractChangeLog SilentContractChangeLog() => new SilentContractLog();

    private sealed class UntracedJournals : IPullRequestJournals
    {
        public DateTimeOffset Now() => TimeProvider.System.GetUtcNow();

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken) => ValueTask.CompletedTask; // kept nowhere

        public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ProposalItemDecided>>([]);

        public ExampleStatuses StatusesOf(ProposedFiles files) => ExampleStatuses.None;

        public ValueTask DeliverAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) => ValueTask.CompletedTask; // kept nowhere

        public Task PublishAsync(PullRequestOpened opened, CancellationToken cancellationToken) => Task.CompletedTask; // published nowhere

        public Task PublishAsync(ProposalPullRequestOpened opened, CancellationToken cancellationToken) => Task.CompletedTask; // published nowhere

        public void JournalNotKept(string proposalId, string? failure)
        {
        }

        public void DeliveredExamplesNotKept(string proposalId, string? failure)
        {
        }

        public void DeliveredExamplesNotPinned(string proposalId)
        {
        }
    }

    /// <summary>A delivered examples journal that keeps nothing: the trace only records in it, never reads it.</summary>
    private sealed class NowhereDeliveries : IDeliveredExamplesJournalGateway
    {
        public ExampleDeliveries Journal(TeamSpaceId teamSpaceId) => throw NotAsked();

        public IReadOnlyList<TeamSpaceId> TeamSpaces() => throw NotAsked();

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask; // kept nowhere

        public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) => throw NotAsked();

        public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw NotAsked();

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => throw NotAsked();

        // Stryker disable once String : exception message (Sebastien, 2026-12-06)
        private static NotSupportedException NotAsked() => new("the trace never reads the delivered examples journal");
    }

    /// <summary>No status read: each example is kept without the status of its response.</summary>
    private sealed class NoExampleStatuses : IExampleStatuses
    {
        public ExampleStatuses Of(ProposedFiles files) => ExampleStatuses.None;
    }

    private sealed class SilentPullRequestLog : IPullRequestLog
    {
        public void JournalNotKept(string proposalId, string? failure)
        {
        }

        public void DeliveredExamplesNotKept(string proposalId, string? failure)
        {
        }

        public void DeliveredExamplesNotPinned(string proposalId)
        {
        }
    }

    private sealed class SilentContractLog : IContractChangeLog
    {
        public void JournalNotKept(string file, string? failure)
        {
        }
    }
}
