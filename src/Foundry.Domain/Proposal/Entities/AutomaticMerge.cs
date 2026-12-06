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

    public bool AwaitedLongerThan(TimeSpan age, DateTimeOffset now)
    {
        return subject.Target.Since + age < now;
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

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Merge(MergeCommit commit, Action<Verdict> journal)
    {
        RequireAwaiting();
        journal(Verdict.AutomaticallyMerged(new DecisionReason(PullRequest().Address().OriginalString + " · " + commit.Value)));
        status = MergeStatus.Merged(commit);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Stop(MergeStopCause cause, string words, Action<Verdict> journal)
    {
        RequireAwaiting();
        MergeStatus stopped = MergeStatus.Stopped(cause, words);
        journal(Verdict.AutomaticMergeStopped(new DecisionReason(Reason(cause, stopped.Outcome))));
        status = stopped;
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
