using System.Globalization;
using System.Text;
using Foundry.Domain.Proposal;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ScheduleAutomaticMergeCommand"/> and <see cref="MergeAutomaticallyCommand"/> (E4.3, E1.13, PRD §11
/// Audit). A pull request Foundry opened is taken only when its proposal qualifies then (<see cref="MergeEligibility"/>),
/// and only once: a merge already merged or stopped is kept as it is. Otherwise nothing is kept nor journaled, it waits
/// for a person as any other.
/// <para>
/// An awaiting merge is tried at once, then again on each retry, under the lock of its proposal, which the cancellation
/// of an automatic acceptance takes too. The merge awaited the forge too long: stopped. The rules are read again, then
/// the forge's status of the pull request of the pinned number. The pull request must still be the one Foundry opened,
/// at the commit Foundry pushed, the one the delivery checks and the secret check saw: any other head stops it for good,
/// so does a base other than the branch Foundry opened it on. Ready, the rules are read once more, the merge is kept as
/// asked, then it is merged expecting that commit, never past what the forge protects. Found merged: the rule's merge
/// when the rule had asked for it (an answer or a journal that went missing), journaled for the items the journal does
/// not keep yet; a person's otherwise, which stops it. Once asked, only the repository stops it before the forge is
/// read: a cancellation or a rule changed while the forge completes the merge waits for the forge's word. A forge not
/// ready yet, out of reach, or completing the merge later leaves it awaiting; a rule no longer met, a pull request
/// closed, in conflict, moved, or a merge the forge refuses stop it for good. Every merge and every stop is journaled for
/// every item in the name of the rule, before the merge changes. Nothing here ever fails the opening of a pull request.
/// </para>
/// </summary>
public sealed class MergeAutomaticallyUseCase
{
    /// <summary>How long a merge awaits the forge by default before it is given up.</summary>
    public static readonly TimeSpan DefaultMaximumAge = TimeSpan.FromDays(7);

    private static readonly Dictionary<MergeReadiness, MergeStopCause> ForgeStops = new()
    {
        [MergeReadiness.Closed] = MergeStopCause.PullRequestClosed,
        [MergeReadiness.Blocked] = MergeStopCause.ForgeConflict,
        [MergeReadiness.Retargeted] = MergeStopCause.BaseChanged,
    };

    /// <summary>What stops a merge at once, even one the forge may be completing.</summary>
    private static readonly HashSet<MergeStopCause> RepositoryHolds =
        [MergeStopCause.NotTeamRepository, MergeStopCause.SharedRepository];

    private static readonly Dictionary<ForgeMergeOutcome, MergeStopCause> MergeStops = new()
    {
        [ForgeMergeOutcome.Moved] = MergeStopCause.HeadChanged,
        [ForgeMergeOutcome.Refused] = MergeStopCause.ForgeRefused,
    };

    private readonly IProposalRepository proposals;
    private readonly IAutomaticMerges merges;
    private readonly MergeEligibility eligibility;
    private readonly IPullRequestMergesGateway forge;
    private readonly IDecisionJournalGateway journal;
    private readonly IDecisionClock clock;
    private readonly ProposalLocks locks;
    private readonly TimeSpan maximumAge;
    private readonly IAutomaticMergeLog log;

    public MergeAutomaticallyUseCase(IProposalRepository proposals, IAutomaticMerges merges, MergeEligibility eligibility,
        IPullRequestMergesGateway forge, IDecisionJournalGateway journal, IDecisionClock clock)
        : this(proposals, merges, eligibility, forge, journal, clock, new ProposalLocks(), DefaultMaximumAge)
    {
    }

    /// <summary>
    /// Merges under these locks, shared with the cancellation of automatic acceptances, giving up a merge that awaited the
    /// forge longer than that.
    /// </summary>
    public MergeAutomaticallyUseCase(IProposalRepository proposals, IAutomaticMerges merges, MergeEligibility eligibility,
        IPullRequestMergesGateway forge, IDecisionJournalGateway journal, IDecisionClock clock, ProposalLocks locks,
        TimeSpan maximumAge)
        : this(proposals, merges, eligibility, forge, journal, clock, locks, maximumAge, new NoAutomaticMergeLog())
    {
    }

    /// <summary>The same use case, which tells <paramref name="log"/> what it leaves to the next retry.</summary>
    public MergeAutomaticallyUseCase(IProposalRepository proposals, IAutomaticMerges merges, MergeEligibility eligibility,
        IPullRequestMergesGateway forge, IDecisionJournalGateway journal, IDecisionClock clock, ProposalLocks locks,
        TimeSpan maximumAge, IAutomaticMergeLog log)
    {
        this.proposals = proposals;
        this.merges = merges;
        this.eligibility = eligibility;
        this.forge = forge;
        this.journal = journal;
        this.clock = clock;
        this.locks = locks;
        this.maximumAge = maximumAge;
        this.log = log;
    }

    /// <summary>Takes the pull request when its proposal qualifies and has no merge yet, then tries it at once.</summary>
    public void Schedule(ScheduleAutomaticMergeCommand command)
    {
        locks.Run(command.ProposalId, command.TeamSpaceId, () =>
        {
            if (merges.Find(command.ProposalId, command.TeamSpaceId) is not null)
            {
                return;
            }

            var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId);
            if (proposal is null
                || eligibility.HoldOf(proposal, command.TeamSpaceId, command.PullRequest.Branches.Base.Repository) is not null)
            {
                return;
            }

            AutomaticMerge merge = AutomaticMerge.Awaiting(command.ProposalId, command.TeamSpaceId, command.PullRequest,
                clock.Now());
            merges.Save(merge);
            Attempt(merge);
        });
    }

    /// <summary>Tries the merge of that proposal again, while it awaits the forge.</summary>
    public void Handle(MergeAutomaticallyCommand command)
    {
        locks.Run(command.ProposalId, command.TeamSpaceId, () =>
        {
            if (merges.Find(command.ProposalId, command.TeamSpaceId) is { } merge && merge.IsAwaiting())
            {
                Attempt(merge);
            }
        });
    }

    /// <summary>Tries again every merge awaiting the forge, each on its own.</summary>
    public void RetryAwaiting()
    {
        foreach (AutomaticMerge merge in merges.Awaiting())
        {
            Handle(new MergeAutomaticallyCommand(merge.ProposalId(), merge.TeamSpaceId()));
        }
    }

    private void Attempt(AutomaticMerge merge)
    {
        try
        {
            if (proposals.Find(merge.ProposalId(), merge.TeamSpaceId()) is { } proposal)
            {
                TryMerge(merge, proposal);
            }
        }
        catch (Exception refused) when (refused is ForgePermissionMissingException or ForgeRepositoryNotFoundException)
        {
            if (proposals.Find(merge.ProposalId(), merge.TeamSpaceId()) is { } proposal)
            {
                Stop(merge, proposal, MergeStopCause.ForgeRefused, refused.Message);
            }
        }
#pragma warning disable CA1031 // Whatever else fails, the merge awaits the next retry, as the Java RuntimeException catch.
        catch (Exception unexpected) when (unexpected is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            log.AwaitsNextRetry(merge.ProposalId().Value, unexpected.Message);
        }
    }

    private void TryMerge(AutomaticMerge merge, DomainProposal proposal)
    {
        if (merge.AwaitedLongerThan(maximumAge, clock.Now()))
        {
            Stop(merge, proposal, MergeStopCause.Expired, JavaDurationText(maximumAge));
            return;
        }

        MergeStopCause? hold = HoldOf(merge, proposal);
        if (hold is { } cause && (!merge.MergeRequested() || RepositoryHolds.Contains(cause)))
        {
            Stop(merge, proposal, cause, "");
            return;
        }

        PullRequestLocation pullRequest = merge.PullRequest();
        ForgePullRequestStatus status = forge.StatusOf(pullRequest);
        if (!pullRequest.Pin().Pins(status.Number, status.Head))
        {
            Stop(merge, proposal, MergeStopCause.HeadChanged, "#" + status.Number + " · " + status.Head);
            return;
        }

        if (status.Readiness == MergeReadiness.Merged)
        {
            MergedOnTheForge(merge, proposal, status.Words);
        }

        if (ForgeStops.TryGetValue(status.Readiness, out MergeStopCause forgeStop))
        {
            Stop(merge, proposal, forgeStop, status.Words);
        }

        if (status.Readiness == MergeReadiness.Ready)
        {
            MergeIfStillQualified(merge);
        }
    }

    /// <summary>
    /// Reads the proposal and the rules once more, right before the merge: a cancellation or a rule changed while the
    /// forge answered stops it.
    /// </summary>
    private void MergeIfStillQualified(AutomaticMerge merge)
    {
        if (proposals.Find(merge.ProposalId(), merge.TeamSpaceId()) is not { } proposal)
        {
            return;
        }

        if (HoldOf(merge, proposal) is { } cause)
        {
            Stop(merge, proposal, cause, "");
            return;
        }

        merge.RequestMerge();
        merges.Save(merge);
        Answered(merge, proposal, forge.Merge(merge.PullRequest()));
    }

    private MergeStopCause? HoldOf(AutomaticMerge merge, DomainProposal proposal)
    {
        return eligibility.HoldOf(proposal, merge.TeamSpaceId(), merge.PullRequest().Branches.Base.Repository);
    }

    private void Answered(AutomaticMerge merge, DomainProposal proposal, ForgeMergeResult result)
    {
        if (result.Outcome == ForgeMergeOutcome.Merged)
        {
            Merged(merge, proposal, result.Words);
        }

        if (MergeStops.TryGetValue(result.Outcome, out MergeStopCause cause))
        {
            Stop(merge, proposal, cause, result.Words);
        }
    }

    /// <summary>
    /// The forge says the pull request merged: the rule's merge when the rule asked for it (an answer or a journal that
    /// went missing), a person's otherwise.
    /// </summary>
    private void MergedOnTheForge(AutomaticMerge merge, DomainProposal proposal, string commit)
    {
        if (merge.MergeRequested())
        {
            Merged(merge, proposal, commit);
            return;
        }

        Stop(merge, proposal, MergeStopCause.MergedByPerson, commit);
    }

    private void Merged(AutomaticMerge merge, DomainProposal proposal, string commit)
    {
        merge.Merge(new MergeCommit(commit),
            verdict => proposal.JournalAutomaticMerge(verdict, clock.Now(), JournalOnce(merge)));
        merges.Save(merge);
    }

    private void Stop(AutomaticMerge merge, DomainProposal proposal, MergeStopCause cause, string words)
    {
        merge.Stop(cause, words, verdict => proposal.JournalAutomaticMerge(verdict, clock.Now(), JournalOnce(merge)));
        merges.Save(merge);
    }

    /// <summary>
    /// Journals each item's decision unless the journal already keeps it: a journal that failed half way is completed,
    /// never doubled.
    /// </summary>
    private Action<ProposalItemDecided> JournalOnce(AutomaticMerge merge)
    {
        IReadOnlyList<ProposalItemDecided> kept = journal.Decisions(merge.TeamSpaceId());
        return decided =>
        {
            if (!kept.Any(earlier => earlier.Item.Equals(decided.Item) && earlier.Ruling.Verdict.Equals(decided.Ruling.Verdict)))
            {
                journal.Record(merge.TeamSpaceId(), decided);
            }
        };
    }

    /// <summary>
    /// A duration as Java's <c>Duration.toString</c> writes it, which the journal keeps as the reason of an expired merge:
    /// <c>PT168H</c> for seven days, <c>PT1H30M</c>, <c>PT0.5S</c>, <c>PT0S</c>. A maximum age is never negative.
    /// </summary>
    private static string JavaDurationText(TimeSpan duration)
    {
        if (duration == TimeSpan.Zero)
        {
            return "PT0S";
        }

        long seconds = duration.Ticks / TimeSpan.TicksPerSecond;
        long fraction = duration.Ticks % TimeSpan.TicksPerSecond;
        StringBuilder text = new("PT");
        AppendUnit(text, seconds / 3600, 'H');
        AppendUnit(text, seconds % 3600 / 60, 'M');
        if (seconds % 60 == 0 && fraction == 0)
        {
            return text.ToString();
        }

        text.Append((seconds % 60).ToString(CultureInfo.InvariantCulture));
        if (fraction != 0)
        {
            text.Append('.').Append(fraction.ToString("D7", CultureInfo.InvariantCulture).TrimEnd('0'));
        }

        return text.Append('S').ToString();
    }

    private static void AppendUnit(StringBuilder text, long amount, char unit)
    {
        if (amount != 0)
        {
            text.Append(amount.ToString(CultureInfo.InvariantCulture)).Append(unit);
        }
    }
}
