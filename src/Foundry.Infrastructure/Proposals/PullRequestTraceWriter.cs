using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IPullRequestTrace"/>: holds the decision journal, the delivered examples journal, the clock, the log
/// and the status reader, and hands them to the decision of <see cref="PullRequestTraces"/>. Owns no rule: it decides nothing.
/// The overloads without a journal, a log or a status reader keep nothing of what they do not take.
/// </summary>
internal sealed class PullRequestTraceWriter : IPullRequestTrace
{
    private readonly IDecisionJournalGateway journal;
    private readonly IDeliveredExamplesJournalGateway deliveries;
    private readonly IDecisionClock clock;
    private readonly IPullRequestLog log;
    private readonly IExampleStatuses statuses;

    public PullRequestTraceWriter(IDecisionJournalGateway journal, IDecisionClock clock)
        : this(journal, clock, new SilentPullRequestLog())
    {
    }

    public PullRequestTraceWriter(IDecisionJournalGateway journal, IDecisionClock clock, IPullRequestLog log)
        : this(journal, new NowhereDeliveries(), clock, log)
    {
    }

    public PullRequestTraceWriter(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries, IDecisionClock clock,
        IPullRequestLog log)
        : this(journal, deliveries, clock, log, new NoExampleStatuses())
    {
    }

    public PullRequestTraceWriter(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries, IDecisionClock clock,
        IPullRequestLog log, IExampleStatuses statuses)
    {
        this.journal = journal;
        this.deliveries = deliveries;
        this.clock = clock;
        this.log = log;
        this.statuses = statuses;
    }

    public void Trace(DomainProposal proposal, OpenPullRequestCommand command, OpenedPullRequest opened, PullRequestBranches branches,
        ProposedFiles files) =>
        PullRequestTraces.Trace(journal, deliveries, clock, log, statuses, proposal, command, opened, branches, files);

    /// <summary>The log of an instance that keeps none.</summary>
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

        // Stryker disable once String : exception message (Sebastien, 2026-12-06)
        private static NotSupportedException NotAsked() => new("the trace never reads the delivered examples journal");
    }

    /// <summary>No status read: each example is kept without the status of its response.</summary>
    private sealed class NoExampleStatuses : IExampleStatuses
    {
        public ExampleStatuses Of(ProposedFiles files) => ExampleStatuses.None;
    }
}
