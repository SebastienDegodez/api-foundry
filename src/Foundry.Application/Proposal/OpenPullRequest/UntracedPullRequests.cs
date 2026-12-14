using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The trace of a use case built without a journal: it runs the same decision as <see cref="PullRequestTraces"/> on
/// journals that keep nothing, so the proposal is handled as before and nothing is kept.
/// </summary>
internal sealed class UntracedPullRequests : IPullRequestTrace
{
    public void Trace(DomainProposal proposal, OpenPullRequestCommand command, OpenedPullRequest opened, PullRequestBranches branches,
        ProposedFiles files) =>
        PullRequestTraces.Trace(new NowhereJournal(), new NowhereDeliveries(), new SystemClock(), new NoPullRequestLog(),
            new NoExampleStatuses(), proposal, command, opened, branches, files);

    /// <summary>A decision journal that keeps nothing.</summary>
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

    /// <summary>No status read: each example is kept without the status of its response.</summary>
    private sealed class NoExampleStatuses : IExampleStatuses
    {
        public ExampleStatuses Of(ProposedFiles files) => ExampleStatuses.None;
    }

    private sealed class SystemClock : IDecisionClock
    {
        public DateTimeOffset Now() => TimeProvider.System.GetUtcNow();
    }
}
