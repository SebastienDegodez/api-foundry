using System.Runtime.CompilerServices;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Aggregate root: the merge, by the team's explicit rule, of the pull request Foundry opened for a proposal (E4.3,
/// E1.13). It awaits the forge until it is merged or stopped, once and for good; each outcome is journaled, in the
/// name of the rule, before it changes the state (PRD §11 Audit). It is merging once the rule asked the forge to
/// merge it, and still awaits the forge then.
/// </summary>
public sealed class AutomaticMerge
{
    private readonly MergeSubject subject;
    private MergeStatus status;

    private AutomaticMerge(MergeSubject subject, MergeStatus status)
    {
        this.subject = subject;
        this.status = status;
    }

    public static AutomaticMerge Awaiting(ProposalId proposal, TeamSpaceId teamSpace, PullRequestLocation pullRequest,
        DateTimeOffset since)
    {
        return new AutomaticMerge(
            new MergeSubject(new ProposalIdentity(proposal, teamSpace), new MergeTarget(pullRequest, since)),
            MergeStatus.Awaiting);
    }

    /// <summary>The merge as it was kept, awaiting the forge since then: read back from where the instance keeps it.</summary>
    public static AutomaticMerge Kept(ProposalId proposal, TeamSpaceId teamSpace, PullRequestLocation pullRequest,
        DateTimeOffset since, MergeStatus status)
    {
        return new AutomaticMerge(
            new MergeSubject(new ProposalIdentity(proposal, teamSpace), new MergeTarget(pullRequest, since)), status);
    }

    public bool IsFor(ProposalId proposal, TeamSpaceId teamSpace)
    {
        return subject.Proposal.Equals(new ProposalIdentity(proposal, teamSpace));
    }

    public ProposalId ProposalId()
    {
        return subject.Proposal.Id;
    }

    public TeamSpaceId TeamSpaceId()
    {
        return subject.Proposal.TeamSpaceId;
    }

    public PullRequestLocation PullRequest()
    {
        return subject.Target.PullRequest;
    }

    /// <summary>The time it awaits the forge since.</summary>
    public DateTimeOffset Since()
    {
        return subject.Target.Since;
    }

    public bool AwaitedLongerThan(TimeSpan age, DateTimeOffset now)
    {
        return now - subject.Target.Since > age;
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public MergeStatus Status()
    {
        return status;
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public bool IsAwaiting()
    {
        return status.State == MergeState.Awaiting || MergeRequested();
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public bool MergeRequested()
    {
        return status.State == MergeState.Merging;
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void RequestMerge()
    {
        RequireAwaiting();
        status = MergeStatus.Merging;
    }

    /// <summary>The verdict to journal before the merge changes: it merged that commit. Nothing changes; <see cref="Merged"/> keeps it.</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public Verdict MergeVerdict(MergeCommit commit)
    {
        RequireAwaiting();
        return Verdict.AutomaticallyMerged(new DecisionReason(PullRequest().Address().OriginalString + " · " + commit.Value));
    }

    /// <summary>Keeps the merge of that commit, once the caller journaled <see cref="MergeVerdict"/>.</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Merged(MergeCommit commit)
    {
        RequireAwaiting();
        status = MergeStatus.Merged(commit);
    }

    /// <summary>The verdict to journal before the merge stops: it stopped for that cause. Nothing changes; <see cref="Stopped"/> keeps it.</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public Verdict StopVerdict(MergeStopCause cause, string words)
    {
        RequireAwaiting();
        return Verdict.AutomaticMergeStopped(new DecisionReason(Reason(cause, MergeStatus.Stopped(cause, words).Outcome)));
    }

    /// <summary>Keeps the stop for that cause, once the caller journaled <see cref="StopVerdict"/>.</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Stopped(MergeStopCause cause, string words)
    {
        RequireAwaiting();
        status = MergeStatus.Stopped(cause, words);
    }

    private static string Reason(MergeStopCause cause, MergeOutcome outcome)
    {
        return string.IsNullOrWhiteSpace(outcome.Words) ? cause.Code() : cause.Code() + " · " + outcome.Words;
    }

    private void RequireAwaiting()
    {
        if (!IsAwaiting())
        {
            // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
            throw new InvalidOperationException("An automatic merge changes once, while it awaits the forge");
        }
    }
}
