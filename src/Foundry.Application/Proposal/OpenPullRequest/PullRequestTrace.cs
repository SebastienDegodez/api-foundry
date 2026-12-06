using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>Traces in the team space's decision journal the pull request a person opened (E1.5, E1.13, PRD §11 Audit).</summary>
public sealed class PullRequestTrace
{
    private readonly IDecisionJournalGateway journal;
    private readonly IDecisionClock clock;
    private readonly IPullRequestLog log;

    public PullRequestTrace(IDecisionJournalGateway journal, IDecisionClock clock)
        : this(journal, clock, new NoPullRequestLog())
    {
    }

    /// <summary>A trace that tells <paramref name="log"/> each entry the journal could not keep.</summary>
    public PullRequestTrace(IDecisionJournalGateway journal, IDecisionClock clock, IPullRequestLog log)
    {
        this.journal = journal;
        this.clock = clock;
        this.log = log;
    }

    /// <summary>A trace that keeps nothing, for a use case whose tests are about another rule.</summary>
    internal static PullRequestTrace Untraced() => new(new NowhereJournal(), new SystemClock());

    /// <summary>
    /// Journals the opening for every item of the frozen snapshot, in the name of the person who opened it, the pull
    /// request's address as reason; an entry the journal could not keep is logged, the opening stands.
    /// </summary>
    internal void Trace(DomainProposal proposal, OpenPullRequestCommand command, OpenedPullRequest opened)
    {
        Ruling ruling = new(Verdict.PullRequestOpened(new DecisionReason(opened.Address.OriginalString)),
            new DecisionStamp(command.OpenedBy, clock.Now()));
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
    }

    private sealed class NowhereJournal : IDecisionJournalGateway
    {
        public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
        {
            // kept nowhere
        }

        public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => [];
    }

    private sealed class SystemClock : IDecisionClock
    {
        public DateTimeOffset Now() => TimeProvider.System.GetUtcNow();
    }
}
