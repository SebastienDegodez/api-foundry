using System.Globalization;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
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
    private readonly IMergeSources sources;
    private readonly IPullRequestMergesGateway forge;
    private readonly IDecisionJournalGateway journal;
    private readonly IDecisionClock clock;
    private readonly ProposalLocks locks;
    private readonly IAutomaticMergeLog log;

    public MergeAutomaticallyUseCase(IProposalRepository proposals, IAutomaticMerges merges, IMergeSources sources,
        IPullRequestMergesGateway forge, IDecisionJournalGateway journal, IDecisionClock clock)
        : this(proposals, merges, sources, forge, journal, clock, new ProposalLocks())
    {
    }

    /// <summary>
    /// Merges under these locks, shared with the cancellation of automatic acceptances, giving up a merge that awaited the
    /// forge longer than <see cref="DefaultMaximumAge"/>.
    /// </summary>
    public MergeAutomaticallyUseCase(IProposalRepository proposals, IAutomaticMerges merges, IMergeSources sources,
        IPullRequestMergesGateway forge, IDecisionJournalGateway journal, IDecisionClock clock, ProposalLocks locks)
        : this(proposals, merges, sources, forge, journal, clock, locks, new NoAutomaticMergeLog())
    {
    }

    /// <summary>The same use case, which tells <paramref name="log"/> what it leaves to the next retry.</summary>
    public MergeAutomaticallyUseCase(IProposalRepository proposals, IAutomaticMerges merges, IMergeSources sources,
        IPullRequestMergesGateway forge, IDecisionJournalGateway journal, IDecisionClock clock, ProposalLocks locks,
        IAutomaticMergeLog log)
    {
        this.proposals = proposals;
        this.merges = merges;
        this.sources = sources;
        this.forge = forge;
        this.journal = journal;
        this.clock = clock;
        this.locks = locks;
        this.log = log;
    }

    /// <summary>Takes the pull request when its proposal qualifies and has no merge yet, then tries it at once.</summary>
    public Task ScheduleAsync(ScheduleAutomaticMergeCommand command, CancellationToken cancellationToken)
    {
        return locks.RunAsync(command.ProposalId, command.TeamSpaceId, async () =>
        {
            if (await merges.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken) is not null)
            {
                return;
            }

            var proposal = await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken);
            if (proposal is null
                || await HoldOfAsync(proposal, command.TeamSpaceId, command.PullRequest.Branches.Base.Repository, cancellationToken) is not null)
            {
                return;
            }

            AutomaticMerge merge = AutomaticMerge.Awaiting(command.ProposalId, command.TeamSpaceId, command.PullRequest,
                clock.Now());
            cancellationToken.ThrowIfCancellationRequested();
            using (WriteBudget budget = new())
            {
                await merges.SaveAsync(merge, budget.Token);
            }

            await AttemptAsync(merge, cancellationToken);
        }, cancellationToken);
    }

    /// <summary>Tries the merge of that proposal again, while it awaits the forge.</summary>
    public Task HandleAsync(MergeAutomaticallyCommand command, CancellationToken cancellationToken)
    {
        return locks.RunAsync(command.ProposalId, command.TeamSpaceId, async () =>
        {
            if (await merges.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken) is { } merge && merge.IsAwaiting())
            {
                await AttemptAsync(merge, cancellationToken);
            }
        }, cancellationToken);
    }

    /// <summary>Tries again every merge awaiting the forge, each on its own.</summary>
    public async Task RetryAwaitingAsync(CancellationToken cancellationToken)
    {
        foreach (AutomaticMerge merge in await merges.AwaitingAsync(cancellationToken))
        {
            await HandleAsync(new MergeAutomaticallyCommand(merge.ProposalId(), merge.TeamSpaceId()), cancellationToken);
        }
    }

    private async Task AttemptAsync(AutomaticMerge merge, CancellationToken cancellationToken)
    {
        try
        {
            if (await proposals.FindAsync(merge.ProposalId(), merge.TeamSpaceId(), cancellationToken) is { } proposal)
            {
                await TryMergeAsync(merge, proposal, cancellationToken);
            }
        }
        catch (Exception refused) when (refused is ForgePermissionMissingException or ForgeRepositoryNotFoundException)
        {
            if (await proposals.FindAsync(merge.ProposalId(), merge.TeamSpaceId(), cancellationToken) is { } proposal)
            {
                await StopAsync(merge, proposal, MergeStopCause.ForgeRefused, refused.Message, cancellationToken);
            }
        }
#pragma warning disable CA1031 // Whatever else fails, the merge awaits the next retry.
        catch (Exception unexpected) when (unexpected is not OutOfMemoryException && !cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        // Stryker disable once all : operator log text, not mutated (Sebastien, 2026-12-06)
        {
            log.AwaitsNextRetry(merge.ProposalId().Value, unexpected.Message);
        }
    }

    private async Task TryMergeAsync(AutomaticMerge merge, DomainProposal proposal, CancellationToken cancellationToken)
    {
        if (merge.AwaitedLongerThan(DefaultMaximumAge, clock.Now()))
        {
            await StopAsync(merge, proposal, MergeStopCause.Expired, DurationText(DefaultMaximumAge), cancellationToken);
            return;
        }

        MergeStopCause? hold = await HoldOfAsync(merge, proposal, cancellationToken);
        if (hold is { } cause && (!merge.MergeRequested() || RepositoryHolds.Contains(cause)))
        {
            await StopAsync(merge, proposal, cause, "", cancellationToken);
            return;
        }

        PullRequestLocation pullRequest = merge.PullRequest();
        ForgePullRequestStatus status = await forge.StatusOfAsync(pullRequest, cancellationToken);
        if (!pullRequest.Pin().Pins(status.Number, status.Head))
        {
            await StopAsync(merge, proposal, MergeStopCause.HeadChanged, "#" + status.Number + " · " + status.Head, cancellationToken);
            return;
        }

        if (status.Readiness == MergeReadiness.Merged)
        {
            await MergedOnTheForgeAsync(merge, proposal, status.Words, cancellationToken);
        }

        if (ForgeStops.TryGetValue(status.Readiness, out MergeStopCause forgeStop))
        {
            await StopAsync(merge, proposal, forgeStop, status.Words, cancellationToken);
        }

        if (status.Readiness == MergeReadiness.Ready)
        {
            await MergeIfStillQualifiedAsync(merge, cancellationToken);
        }
    }

    /// <summary>
    /// Reads the proposal and the rules once more, right before the merge: a cancellation or a rule changed while the
    /// forge answered stops it.
    /// </summary>
    private async Task MergeIfStillQualifiedAsync(AutomaticMerge merge, CancellationToken cancellationToken)
    {
        if (await proposals.FindAsync(merge.ProposalId(), merge.TeamSpaceId(), cancellationToken) is not { } proposal)
        {
            return;
        }

        if (await HoldOfAsync(merge, proposal, cancellationToken) is { } cause)
        {
            await StopAsync(merge, proposal, cause, "", cancellationToken);
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        merge.RequestMerge();
        using (WriteBudget budget = new())
        {
            await merges.SaveAsync(merge, budget.Token);
        }

        await AnsweredAsync(merge, proposal, await forge.MergeAsync(merge.PullRequest(), cancellationToken), cancellationToken);
    }

    private ValueTask<MergeStopCause?> HoldOfAsync(AutomaticMerge merge, DomainProposal proposal, CancellationToken cancellationToken)
    {
        return HoldOfAsync(proposal, merge.TeamSpaceId(), merge.PullRequest().Branches.Base.Repository, cancellationToken);
    }

    /// <summary>
    /// The first thing that keeps the pull request from a merge, nothing when it qualifies: each read is awaited only when
    /// the questions before it found nothing, as <see cref="MergeEligibility"/> orders them.
    /// </summary>
    private async ValueTask<MergeStopCause?> HoldOfAsync(DomainProposal proposal, TeamSpaceId teamSpace, RepositoryName repository,
        CancellationToken cancellationToken)
    {
        if (MergeEligibility.RuleHold(await sources.AllowsMergeAsync(teamSpace, cancellationToken)) is { } rule)
        {
            return rule;
        }

        ApiOwner owner = await sources.OwnerOfAsync(repository, cancellationToken);
        bool reaches = await sources.ReachesAsync(teamSpace, repository, cancellationToken);
        if (MergeEligibility.RepositoryHold(owner, reaches, teamSpace) is { } repositoryHold)
        {
            return repositoryHold;
        }

        if (proposal.AutomaticMergeHold() is { } proposalHold)
        {
            return proposalHold;
        }

        IPullRequestWriter writer = await sources.WriterAsync(teamSpace, cancellationToken);
        CheckReport report = await sources.CheckAsync(DeliveryGate.Candidate(proposal, sources.Filter, writer), cancellationToken);
        return MergeEligibility.ChecksHold(report);
    }

    private async Task AnsweredAsync(AutomaticMerge merge, DomainProposal proposal, ForgeMergeResult result, CancellationToken cancellationToken)
    {
        if (result.Outcome == ForgeMergeOutcome.Merged)
        {
            await MergedAsync(merge, proposal, result.Words);
        }

        if (MergeStops.TryGetValue(result.Outcome, out MergeStopCause cause))
        {
            await StopAsync(merge, proposal, cause, result.Words, cancellationToken);
        }
    }

    /// <summary>
    /// The forge says the pull request merged: the rule's merge when the rule asked for it (an answer or a journal that
    /// went missing), a person's otherwise.
    /// </summary>
    private async Task MergedOnTheForgeAsync(AutomaticMerge merge, DomainProposal proposal, string commit, CancellationToken cancellationToken)
    {
        if (merge.MergeRequested())
        {
            await MergedAsync(merge, proposal, commit);
            return;
        }

        await StopAsync(merge, proposal, MergeStopCause.MergedByPerson, commit, cancellationToken);
    }

    /// <summary>
    /// The forge merged: the journal and the save finish under a budget, never cut by the stop token, since no retry
    /// worker would complete a journal left short.
    /// </summary>
    private async Task MergedAsync(AutomaticMerge merge, DomainProposal proposal, string commit)
    {
        using WriteBudget budget = new();
        MergeCommit merged = new(commit);
        await JournalOnceAsync(merge, proposal, merge.MergeVerdict(merged), budget.Token);
        merge.Merged(merged);
        await merges.SaveAsync(merge, budget.Token);
    }

    /// <summary>
    /// Stops the merge: the stop token cuts it before its first write, unless the merge was already asked, which the
    /// forge may be completing; the journal and the save then finish under a budget.
    /// </summary>
    private async Task StopAsync(AutomaticMerge merge, DomainProposal proposal, MergeStopCause cause, string words, CancellationToken cancellationToken)
    {
        if (!merge.MergeRequested())
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        using WriteBudget budget = new();
        await JournalOnceAsync(merge, proposal, merge.StopVerdict(cause, words), budget.Token);
        merge.Stopped(cause, words);
        await merges.SaveAsync(merge, budget.Token);
    }

    /// <summary>
    /// Journals each item's decision unless the journal already keeps it: a journal that failed half way is completed,
    /// never doubled.
    /// </summary>
    private async Task JournalOnceAsync(AutomaticMerge merge, DomainProposal proposal, Verdict verdict, CancellationToken cancellationToken)
    {
        IReadOnlyList<ProposalItemDecided> kept = await journal.DecisionsAsync(merge.TeamSpaceId(), cancellationToken);
        foreach (ProposalItemDecided decided in proposal.AutomaticMergeDecisions(verdict, clock.Now()))
        {
            if (!kept.Any(earlier => earlier.Item.Equals(decided.Item) && earlier.Ruling.Verdict.Equals(decided.Ruling.Verdict)))
            {
                await journal.RecordAsync(merge.TeamSpaceId(), decided, cancellationToken);
            }
        }
    }

    /// <summary>
    /// The maximum age in ISO 8601 whole hours, which the journal keeps as the reason of an expired merge: <c>PT168H</c>
    /// for the seven days of <see cref="DefaultMaximumAge"/> (the scenarios read it so). <c>XmlConvert.ToString(TimeSpan)</c>
    /// would write days (<c>P7D</c>).
    /// </summary>
    private static string DurationText(TimeSpan duration) =>
        "PT" + ((long)duration.TotalHours).ToString(CultureInfo.InvariantCulture) + "H";
}
