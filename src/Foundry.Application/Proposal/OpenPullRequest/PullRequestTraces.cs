using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Traces in the team space's decision journal the pull request a person opened (E1.5, E1.13, PRD §11 Audit), and keeps in
/// the delivered examples journal each example it delivers (FR-104). The adapter of <see cref="IPullRequestTrace"/> holds
/// the ports and calls this decision; an entry a journal could not keep is logged, the opening stands.
/// </summary>
public static class PullRequestTraces
{
    /// <summary>
    /// Journals the opening for every item of the frozen snapshot, in the name of the person who opened it, the pull
    /// request's address as reason, then keeps each example it delivers in the delivered examples journal, with the person
    /// who accepted it (FR-104); an entry a journal could not keep is logged, the opening stands. A pull request the forge
    /// did not pin cannot be followed: its examples are not kept, and that is logged.
    /// </summary>
    public static void Trace(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries, IDecisionClock clock,
        IPullRequestLog log, IExampleStatuses statuses, DomainProposal proposal, OpenPullRequestCommand command,
        OpenedPullRequest opened, PullRequestBranches branches, ProposedFiles files)
    {
        DateTimeOffset now = clock.Now();
        Ruling ruling = new(Verdict.PullRequestOpened(new DecisionReason(opened.Address.OriginalString)),
            new DecisionStamp(command.OpenedBy, now));
        try
        {
            foreach (ProposalItemDecided decided in proposal.JournalPullRequest(ruling, _ => { }))
            {
                journal.Record(command.TeamSpaceId, decided);
            }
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

        KeepDeliveredExamples(journal, deliveries, statuses, log, proposal, command,
            new PullRequestOpening(new PullRequestLocation(branches, opened.Address, pin), now), files);
    }

    private static void KeepDeliveredExamples(IDecisionJournalGateway journal, IDeliveredExamplesJournalGateway deliveries,
        IExampleStatuses statuses, IPullRequestLog log, DomainProposal proposal, OpenPullRequestCommand command,
        PullRequestOpening opening, ProposedFiles files)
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
}
