using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>Traces in the team space's decision journal the pull request a person opened (E1.5, E1.13, PRD §11 Audit).</summary>
public sealed class PullRequestTrace
{
    private readonly IDecisionJournalGateway journal;
    private readonly IDeliveredExamplesJournalGateway deliveries;
    private readonly IDecisionClock clock;
    private readonly IPullRequestLog log;
    private readonly IExampleStatuses statuses;

    public PullRequestTrace(IDecisionJournalGateway journal, IDecisionClock clock)
        : this(journal, clock, new NoPullRequestLog())
    {
    }

    /// <summary>A trace that tells <paramref name="log"/> each entry the journal could not keep.</summary>
    public PullRequestTrace(IDecisionJournalGateway journal, IDecisionClock clock, IPullRequestLog log)
        : this(journal, new NowhereDeliveries(), clock, log)
    {
    }

    /// <summary>
    /// A trace that also keeps, in the team space's delivered examples journal, each example the pull request delivers
    /// (FR-104), and tells <paramref name="log"/> each entry a journal could not keep.
    /// </summary>
    public PullRequestTrace(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries, IDecisionClock clock,
        IPullRequestLog log)
        : this(journal, deliveries, clock, log, new NoExampleStatuses())
    {
    }

    /// <summary>
    /// The same trace, each example kept with the status of its response the APIExamples files of the delivery give, read
    /// by <paramref name="statuses"/> (FR-104).
    /// </summary>
    public PullRequestTrace(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries, IDecisionClock clock,
        IPullRequestLog log, IExampleStatuses statuses)
    {
        this.journal = journal;
        this.deliveries = deliveries;
        this.clock = clock;
        this.log = log;
        this.statuses = statuses;
    }

    /// <summary>A trace that keeps nothing, for a use case whose tests are about another rule.</summary>
    internal static PullRequestTrace Untraced() => new(new NowhereJournal(), new SystemClock());

    /// <summary>
    /// Journals the opening for every item of the frozen snapshot, in the name of the person who opened it, the pull
    /// request's address as reason, then keeps each example it delivers in the delivered examples journal, with the person
    /// who accepted it (FR-104); an entry a journal could not keep is logged, the opening stands. A pull request the forge
    /// did not pin cannot be followed: its examples are not kept, and that is logged.
    /// </summary>
    internal void Trace(DomainProposal proposal, OpenPullRequestCommand command, OpenedPullRequest opened,
        PullRequestBranches branches, ProposedFiles files)
    {
        DateTimeOffset now = clock.Now();
        Ruling ruling = new(Verdict.PullRequestOpened(new DecisionReason(opened.Address.OriginalString)),
            new DecisionStamp(command.OpenedBy, now));
        try
        {
            proposal.JournalPullRequest(ruling, decided => journal.Record(command.TeamSpaceId, decided));
        }
#pragma warning disable CA1031 // The journal, whatever the reason it fails, never fails an opened pull request.
        catch (Exception failed) when (failed is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            log.JournalNotKept(command.ProposalId.Value, failed.Message);
        }

        if (opened.Pin is not { } pin)
        {
            log.DeliveredExamplesNotPinned(command.ProposalId.Value);
            return;
        }

        KeepDeliveredExamples(proposal, command, new PullRequestOpening(new PullRequestLocation(branches, opened.Address, pin), now), files);
    }

    private void KeepDeliveredExamples(DomainProposal proposal, OpenPullRequestCommand command, PullRequestOpening opening, ProposedFiles files)
    {
        try
        {
            ItemReviewers reviewers = ItemReviewers.Of(command.ProposalId, journal.Decisions(command.TeamSpaceId));
            foreach (ExamplePullRequestOpened opened in proposal.ExamplesOpened(opening, reviewers, statuses.Of(files)))
            {
                deliveries.Record(command.TeamSpaceId, opened);
            }
        }
#pragma warning disable CA1031 // The journal, whatever the reason it fails, never fails an opened pull request.
        catch (Exception failed) when (failed is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            log.DeliveredExamplesNotKept(command.ProposalId.Value, failed.Message);
        }
    }

    /// <summary>No status read: each example is kept without the status of its response.</summary>
    private sealed class NoExampleStatuses : IExampleStatuses
    {
        public ExampleStatuses Of(ProposedFiles files) => ExampleStatuses.None;
    }

    private sealed class NowhereJournal : IDecisionJournalGateway
    {
        public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
        {
            // kept nowhere
        }

        public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => [];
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

    private sealed class SystemClock : IDecisionClock
    {
        public DateTimeOffset Now() => TimeProvider.System.GetUtcNow();
    }
}
