using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Aggregate = Foundry.Domain.Proposal.Proposal;
using Merging = Foundry.Domain.Proposal.AutomaticMerge;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What the team's rule checks and journals while it accepts, as a test hands it to <see cref="ProposalInOneStep.AcceptAutomatically"/>:
/// whether the checks of E1.10 found nothing, and where each acceptance is journaled before its item changes.
/// </summary>
internal sealed record AcceptanceSafeguards(Func<bool> Deliverable, Action<ProposalItemDecided> Journal);

/// <summary>
/// The steps of a proposal the use cases take apart (decide, journal awaited, keep) run in one go for the tests of the
/// aggregate: each helper only chains the public members of <see cref="Aggregate"/>, in the order the use cases do, so a test
/// states the rule it checks without awaiting a journal.
/// </summary>
internal static class ProposalInOneStep
{
    /// <summary>Approves through the candidate the proposal names, the checks read for that very instance (P-I5).</summary>
    internal static void Approve(this Aggregate proposal, IRejectionFilter filter, IPullRequestWriter writer, IDeliveryChecks checks)
    {
        DeliveryCandidate candidate = proposal.ApprovalCandidate(filter, writer);
        proposal.Approve(candidate, checks.Check(candidate));
    }

    /// <summary>The snapshot of the approval, approving first when nobody did.</summary>
    internal static ApprovedSnapshot ApprovedForDelivery(this Aggregate proposal, IRejectionFilter filter, IPullRequestWriter writer, IDeliveryChecks checks)
    {
        if (!proposal.IsApproved())
        {
            proposal.Approve(filter, writer, checks);
        }

        return proposal.ApprovedSnapshot();
    }

    /// <summary>The acceptances of the team's rule, each journaled before its item changes; one the journal refuses leaves it and the next ones pending.</summary>
    internal static IReadOnlyList<ProposalItemDecided> AcceptAutomatically(this Aggregate proposal, AcceptanceRule rule, DateTimeOffset decidedAt,
        AcceptanceSafeguards safeguards)
    {
        IReadOnlyList<ProposalItemDecided> decisions = proposal.AutomaticAcceptances(rule, decidedAt, safeguards.Deliverable());
        proposal.RequireKeepable(decisions);
        foreach (ProposalItemDecided decided in decisions)
        {
            safeguards.Journal(decided);
            proposal.KeepAutomaticAcceptance(decided);
        }

        return decisions;
    }

    /// <summary>The cancellation of an automatic acceptance, journaled before it is kept.</summary>
    internal static CancelledAcceptance CancelAutomaticAcceptance(this Aggregate proposal, ReviewItemKey key, DecisionStamp stamp,
        ProposalId withdrawalId, IRejectionFilter filter, Action<ProposalItemDecided> journal)
    {
        CancelledAcceptance cancelled = proposal.CancellationOf(key, stamp, withdrawalId, filter);
        journal(cancelled.Decided);
        proposal.CancelAutomaticAcceptance(cancelled);
        return cancelled;
    }

    /// <summary>The decisions of an automatic merge, each journaled.</summary>
    internal static IReadOnlyList<ProposalItemDecided> JournalAutomaticMerge(this Aggregate proposal, Verdict verdict, DateTimeOffset decidedAt,
        Action<ProposalItemDecided> journal)
    {
        IReadOnlyList<ProposalItemDecided> decisions = proposal.AutomaticMergeDecisions(verdict, decidedAt);
        foreach (ProposalItemDecided decided in decisions)
        {
            journal(decided);
        }

        return decisions;
    }

    /// <summary>The merge of that commit, journaled before it is kept.</summary>
    internal static void Merge(this Merging merge, MergeCommit commit, Action<Verdict> journal)
    {
        journal(merge.MergeVerdict(commit));
        merge.Merged(commit);
    }

    /// <summary>The stop of the merge, journaled before it is kept.</summary>
    internal static void Stop(this Merging merge, MergeStopCause cause, string words, Action<Verdict> journal)
    {
        journal(merge.StopVerdict(cause, words));
        merge.Stopped(cause, words);
    }
}
