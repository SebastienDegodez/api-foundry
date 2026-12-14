using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Proposals;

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

    /// <summary>The journals of a pull request on a decision journal and a clock; the delivered examples are kept nowhere.</summary>
    internal static IPullRequestJournals Journals(IDecisionJournalGateway journal, IDecisionClock clock) =>
        new PullRequestJournals(journal, new NowhereDeliveries(), clock, new NoExampleStatuses());

    /// <summary>The journals of a pull request on a decision journal, a delivered examples journal and a clock; no status is read.</summary>
    internal static IPullRequestJournals Journals(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries,
        IDecisionClock clock) =>
        new PullRequestJournals(journal, deliveries, clock, new NoExampleStatuses());

    /// <summary>A use case opening pull requests on these journals; unless given, no automatic merge, untraced, and a silent log.</summary>
    internal static OpenPullRequestUseCase OpenPullRequest(IProposalRepository proposals, IUnitOfWork unitOfWork,
        IDeliverySources deliveries, IPullRequestForgeGateway forge, ITeamRepositoryReads reads,
        Foundry.Application.Proposal.IRepositoryOwners owners, Func<ScheduleAutomaticMergeCommand, CancellationToken, Task>? automaticMerge = null,
        IPullRequestJournals? journals = null, IPullRequestLog? log = null) =>
        new(proposals, unitOfWork, deliveries, forge, reads, owners, automaticMerge ?? ((_, _) => Task.CompletedTask), journals ?? Untraced(),
            log ?? new SilentPullRequestLog());

    /// <summary>A contract changes log that keeps nothing.</summary>
    internal static IContractChangeLog SilentContractChangeLog() => new SilentContractLog();

    private sealed class UntracedJournals : IPullRequestJournals
    {
        public DateTimeOffset Now() => TimeProvider.System.GetUtcNow();

        public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
        {
            // kept nowhere
        }

        public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => [];

        public ExampleStatuses StatusesOf(ProposedFiles files) => ExampleStatuses.None;

        public void Deliver(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened)
        {
            // kept nowhere
        }
    }

    /// <summary>A delivered examples journal that keeps nothing: the trace only records in it, never reads it.</summary>
    private sealed class NowhereDeliveries : IDeliveredExamplesJournalGateway
    {
        public void Record(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened)
        {
            // kept nowhere
        }

        public bool Settle(TeamSpaceId teamSpaceId, PullRequestSettled settled) => throw NotAsked();

        public ExampleDeliveries Journal(TeamSpaceId teamSpaceId) => throw NotAsked();

        public IReadOnlyList<TeamSpaceId> TeamSpaces() => throw NotAsked();

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, opened);
            return ValueTask.CompletedTask;
        }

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
        public void AutomaticMergeNotTaken(string proposalId, string? failure)
        {
        }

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
