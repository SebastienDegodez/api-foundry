using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Traces in the team space's decision journal the pull request a person opened (E1.5, E1.13, PRD §11 Audit), and keeps in
/// the delivered examples journal each example it delivers (FR-104). Its use cases call it with the journals facade and
/// their log; an entry a journal could not keep is logged, the opening stands.
/// </summary>
internal static class PullRequestTraces
{
    /// <summary>
    /// Journals the opening for every item of the frozen snapshot, in the name of the person who opened it, the pull
    /// request's address as reason, then keeps each example it delivers in the delivered examples journal, with the person
    /// who accepted it (FR-104); an entry a journal could not keep is logged, the opening stands. A pull request the forge
    /// did not pin cannot be followed: its examples are not kept, and that is logged.
    /// </summary>
    internal static void Trace(IPullRequestJournals journals, IPullRequestLog log, DomainProposal proposal,
        OpenPullRequestCommand command, OpenedPullRequest opened, PullRequestBranches branches, ProposedFiles files)
    {
        DateTimeOffset now = journals.Now();
        Ruling ruling = new(Verdict.PullRequestOpened(new DecisionReason(opened.Address.OriginalString)),
            new DecisionStamp(command.OpenedBy, now));
        try
        {
            foreach (ProposalItemDecided decided in proposal.JournalPullRequest(ruling))
            {
                journals.Record(command.TeamSpaceId, decided);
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

        KeepDeliveredExamples(journals, log, proposal, command,
            new PullRequestOpening(new PullRequestLocation(branches, opened.Address, pin), now), files);
    }

    private static void KeepDeliveredExamples(IPullRequestJournals journals, IPullRequestLog log, DomainProposal proposal,
        OpenPullRequestCommand command, PullRequestOpening opening, ProposedFiles files)
    {
        try
        {
            ItemReviewers reviewers = ItemReviewers.Of(command.ProposalId, journals.Decisions(command.TeamSpaceId));
            foreach (ExamplePullRequestOpened opened in proposal.ExamplesOpened(opening, reviewers, journals.StatusesOf(files)))
            {
                journals.Deliver(command.TeamSpaceId, opened);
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
