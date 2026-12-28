using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Infrastructure.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
// Bindings of automatic-merge.feature: a proposal enters through SubmitProposalUseCase followed by the team's rule of
// automatic acceptance, as the composition root wires it; Karim opens its pull request through OpenPullRequestUseCase,
// which hands it to the rule of automatic merge (MergeAutomaticallyUseCase.Schedule); the retries go through
// MergeAutomaticallyUseCase.RetryAwaiting, as the instance's timer calls it. The rules are read by the
// production adapter TeamContextAcceptanceRules (over Team context's published TeamSpaceAutomaticRules) from a config.yaml held in memory, the team's repositories from its list, the
// administrator's bindings from the scenario. The forge is ScriptedForge.
using System.Collections.Concurrent;
using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.UnitTest.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Proposal;

namespace Foundry.UnitTest.AutomaticMerge;

[Binding]
public sealed class AutomaticMergeSteps
{
    private const string File = "examples/order-api-1.3.examples.yaml";
    private const string Day = "2026-12-04T";

    private static readonly OperationKey Operation = new("POST /orders");
    private static readonly ProposalId Proposal = new("7f3a9c2e-order-api");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly LineRejectionFilter filter = new();
    private readonly IDeliverySources gate;
    private readonly Dictionary<TeamSpaceId, string> configurations = [];
    private readonly List<TeamBinding> bindings = [];
    private readonly ScriptedForge forge = new();
    private readonly Merges merges = new();
    private readonly ITeamAcceptanceRules rules;
    private readonly IProposalRepositoryReads reads;
    private readonly IRepositoryOwners owners;
    private readonly Assigned assigned;
    private readonly SharedLocks locks = new();
    private readonly FlakyJournal mergeJournal;
    private readonly MergeAutomaticallyUseCase mergeAutomatically;
    private readonly CancelAutomaticAcceptanceUseCase cancel;
    private readonly RetrieveWithdrawalUseCase withdrawals;
    private readonly ConcurrentQueue<string> happenings = new();
    private readonly RetryLog retryLog = new();
    private readonly Unowned unowned = new();
    private readonly SubmitProposalUseCase submitProposal;
    private readonly Dictionary<string, List<ValueDraft>> proposed = [];

    private Task? otherDesk;
    private TeamSpaceId? team;
    private ProposalId? withdrawal;

    public AutomaticMergeSteps()
        : this(TimeSpan.FromDays(7))
    {
    }

    internal AutomaticMergeSteps(TimeSpan maximumAge)
    {
        gate = DeliveryGates.Sources(filter, checks);
        var configured = new TeamContextAcceptanceRules(new TeamSpaceAutomaticRules(new ConfigurationTexts(configurations)));
        rules = new Rules(configured.OfAsync);
        reads = new RepositoryReads(new TeamRepositoryReads(
            new TeamRepositories(teamSpace => new AllowedRepositories(Repositories(configurations.GetValueOrDefault(teamSpace, "")))),
            new TeamBindings(teamSpace => new BoundRepositories(bindings.Where(binding => binding.TeamSpace == teamSpace)
                .Select(binding => binding.Scope)))));
        assigned = new Assigned(new InstanceBindings(() => new RepositoryOwners(bindings)));
        owners = new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(assigned));
        mergeJournal = new FlakyJournal(journal);
        mergeAutomatically = new MergeAutomaticallyUseCase(proposals, new MergesOnForge(merges, forge),
            new MergeSourcesReader(rules, gate, reads, owners, unowned, maximumAge), new DecisionJournals(mergeJournal, clock, retryLog), locks);
        cancel = new CancelAutomaticAcceptanceUseCase(proposals.ToChange(), proposals,
            new DecisionJournals(journal, clock, new NoAutomaticMergeLog()), filter, locks);
        withdrawals = new RetrieveWithdrawalUseCase(proposals, Contributor.OfTheTeam);
        var acceptAutomatically = new AcceptAutomaticallyUseCase(proposals, proposals,
            new DecisionJournals(journal, clock, new NoAutomaticMergeLog()), gate, rules);
        submitProposal = new SubmitProposalUseCase(proposals, acceptAutomatically.HandleAsync, ISubmissionLog.Silent, Contributor.OfTheTeam);
    }

    [Given(@"^l'heure de la fusion est (\d{2}:\d{2})$")]
    public void TheTimeIs(string time) => clock.Set(At(time));

    [Given(@"^l'heure de la fusion est (\d{2}:\d{2}), (\d+) jours plus tard$")]
    [When(@"^l'heure de la fusion est (\d{2}:\d{2}), (\d+) jours plus tard$")]
    public void TheTimeIsDaysLater(string time, int days) => clock.Set(At(time).AddDays(days));

    [Given(@"^l'administrateur a lié « ([^»]+) » à l'équipe « ([^»]+) »$")]
    public void TheAdministratorBinds(string repository, string teamSpace) =>
        bindings.Add(new TeamBinding(new TeamSpaceId(teamSpace), new RepositoryScope(Forge.GitHub, repository)));

    [Given(@"^« ([^»]+) » écrit dans son config\.yaml :$")]
    [When(@"^« ([^»]+) » écrit dans son config\.yaml :$")]
    public void TheTeamWrites(string teamSpace, string text) => configurations[new TeamSpaceId(teamSpace)] = text + "\n";

    [Given(@"^« ([^»]+) » génère « ([^»]+) » avec (\d+) valeurs « ([^»]+) »$")]
    public void TheTeamGenerates(string teamSpace, string example, int count, string origin)
    {
        team = new TeamSpaceId(teamSpace);
        proposed[example] = Values(count, origin);
    }

    [Given(@"^la génération propose aussi « ([^»]+) » avec (\d+) valeurs « ([^»]+) »$")]
    public void ItAlsoProposes(string example, int count, string origin) => proposed[example] = Values(count, origin);

    [Given(@"^Karim accepte lui-même « ([^»]+) »$")]
    public async Task KarimAcceptsHimself(string example)
    {
        await Submit();
        await new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock)
            .HandleAsync(new AcceptItemCommand(Proposal, team!, Key(example), new Reviewer("Karim")), TestContext.Current.CancellationToken);
    }

    // Reqnroll binds only the groups that matched: each step with an optional part is bound twice, without it and with
    // it.
    [Given(@"^la forge dira la PR prête, de tête « ([^»]+) »$")]
    public void TheForgeWillSayReady(string head) => forge.Reports(MergeReadiness.Ready, head, "");

    [Given(@"^la forge dira la PR prête, de tête « ([^»]+) », puis refusera : « ([^»]+) »$")]
    public void TheForgeWillSayReady(string head, string refusal)
    {
        TheForgeWillSayReady(head);
        forge.AnswersNextMerge(ForgeMergeOutcome.Refused, refusal);
    }

    [Given(@"^la forge dira la PR (en attente|en conflit|fermée) : « ([^»]+) »$")]
    public void TheForgeWillSay(string state, string words)
    {
        Dictionary<string, MergeReadiness> readiness = new()
        {
            ["en attente"] = MergeReadiness.Waiting,
            ["en conflit"] = MergeReadiness.Blocked,
            ["fermée"] = MergeReadiness.Closed,
        };
        forge.Reports(readiness[state], "a1b2c3d", words);
    }

    [Given(@"^la forge dira la PR #(\d+) prête, de tête « ([^»]+) »$")]
    public void TheForgeWillSayAnotherPullRequestReady(string number, string head) =>
        forge.Reports(number, MergeReadiness.Ready, head, "");

    [Given(@"^la forge dira la PR déjà fusionnée dans « ([^»]+) », de tête « ([^»]+) »$")]
    [When(@"^la forge dira la PR déjà fusionnée dans « ([^»]+) », de tête « ([^»]+) »$")]
    public void TheForgeWillSayMerged(string commit, string head) => forge.Reports(MergeReadiness.Merged, head, commit);

    [Given(@"^Karim annule l'acceptation de « ([^»]+) » pendant que Foundry lit la PR$")]
    public void KarimCancelsWhileTheForgeAnswers(string example) => forge.WhileTheStatusIsRead(() => KarimCancels(example));

    /// <summary>The forge fails, once, while Foundry reads the status: for the paths no scenario reads (MergeAutomaticallyTests).</summary>
    internal void TheForgeFailsWhileTheStatusIsRead(Exception failure) => forge.WhileTheStatusIsRead(() => Task.FromException(failure));

    [Given(@"^Karim annule l'acceptation de « ([^»]+) » depuis un autre poste pendant que Foundry lit la PR$")]
    public void KarimCancelsFromAnotherDesk(string example)
    {
        forge.WhileTheStatusIsRead(async () =>
        {
            Task desk = AnotherDesk(async () =>
            {
                try
                {
                    await KarimCancels(example);
                    happenings.Enqueue("cancelled");
                }
#pragma warning disable CA1031 // A failure on the other desk must fail the scenario, not the test process.
                catch (Exception failed)
#pragma warning restore CA1031
                {
                    happenings.Enqueue("failed: " + failed.Message);
                }
            });
            otherDesk = desk;
            await Task.WhenAny(desk, Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken));
            happenings.Enqueue(desk.IsCompleted ? "cancelled meanwhile" : "cancellation waits");
        });
    }

    /// <summary>Another desk is another flow of execution: it holds none of the locks of this one.</summary>
    private static Task AnotherDesk(Func<Task> work)
    {
        using (ExecutionContext.SuppressFlow())
        {
            return Task.Run(work);
        }
    }

    [Given(@"^l'administrateur lie aussi « ([^»]+) » à l'équipe « ([^»]+) »$")]
    [When(@"^l'administrateur lie aussi « ([^»]+) » à l'équipe « ([^»]+) »$")]
    public void TheAdministratorAlsoBinds(string repository, string teamSpace) => TheAdministratorBinds(repository, teamSpace);

    [When(@"^l'administrateur affecte l'API de la proposition à l'équipe « ([^»]+) »$")]
    public async Task TheAdministratorAssignsTheApi(string teamSpace) =>
        assigned.Give((await proposals.FindAsync(Proposal, team!, TestContext.Current.CancellationToken))!.Api().Name.Value, teamSpace);

    [When(@"^l'API de la proposition n'a plus de propriétaire$")]
    public async Task TheApiLosesItsOwner() =>
        unowned.Names.Add((await proposals.FindAsync(Proposal, team!, TestContext.Current.CancellationToken))!.Api().Name);

    [When(@"^Foundry reçoit de nouveau la PR ouverte$")]
    public async Task FoundryReceivesThePullRequestAgain() =>
        await mergeAutomatically.ScheduleAsync(new ScheduleAutomaticMergeCommand(Proposal, team!,
            new PullRequestLocation(
                new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"),
                    new BranchName("foundry/order-api-1.3-7f3a9c2e")),
                ScriptedForge.Address, new PullRequestPin("42", new MergeCommit(ScriptedForge.Pushed)))), TestContext.Current.CancellationToken);

    [Then(@"^l'annulation a attendu la fin de la fusion$")]
    public async Task TheCancellationWaited()
    {
        await Task.WhenAny(otherDesk!, Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Equal(["cancellation waits", "cancelled"], happenings.ToList());
    }

    [Given(@"^la forge dira la PR reciblée sur « ([^»]+) », de tête « ([^»]+) »$")]
    public void TheForgeWillSayRetargeted(string @base, string head) => forge.Reports(MergeReadiness.Retargeted, head, @base);

    [Given(@"^la forge dira que l'achèvement de la fusion est en cours$")]
    public void TheCompletionWillBePending() => forge.AnswersNextMerge(ForgeMergeOutcome.Pending, "");

    [Given(@"^le journal de fusion manquera sa (\d+)(?:re|e) écriture$")]
    public void TheJournalWillMiss(int write) => mergeJournal.Failing = write;

    [Given(@"^la forge dira que la tête a bougé pendant la fusion$")]
    public void TheHeadWillMove() => forge.AnswersNextMerge(ForgeMergeOutcome.Moved, "Head branch was modified");

    [Given(@"^Karim ouvre la PR sur « ([^»]+) »$")]
    [When(@"^Karim ouvre la PR sur « ([^»]+) »$")]
    public async Task KarimOpensThePullRequest(string repository)
    {
        if (proposals.Find(Proposal, team!) is null)
        {
            await Submit();
        }

        await TraceDoubles.OpenPullRequest(proposals, proposals, gate, forge, reads, owners,
                TraceDoubles.Journals(journal, clock, new PublishedEvents(mergeAutomatically)))
            .HandleAsync(new OpenPullRequestCommand(Proposal, team!, RepositoryBranch.Of(Forge.GitHub, repository, "main"),
                new Reviewer("Karim")), TestContext.Current.CancellationToken);
    }

    [Then(@"^Karim ne peut pas ouvrir la PR sur « ([^»]+) », qu'aucun administrateur n'a liée à son équipe$")]
    public async Task KarimCannotOpenThePullRequest(string repository) =>
        await Assert.ThrowsAsync<ForgeRepositoryNotFoundException>(() => KarimOpensThePullRequest(repository));

    [When(@"^Foundry relance les fusions en attente$")]
    public async Task FoundryRetries() => await mergeAutomatically.HandleAsync(new RetryAutomaticMergesCommand(PassId.New()), TestContext.Current.CancellationToken);

    /// <summary>Retries while the journal is told to cancel <paramref name="stop"/> after its first entry.</summary>
    public async Task FoundryRetriesUntilTheJournalStopsIt(CancellationTokenSource stop)
    {
        mergeJournal.StopsAfterTheFirstWrite = stop;
        await mergeAutomatically.HandleAsync(new RetryAutomaticMergesCommand(PassId.New()), stop.Token);
    }

    [When(@"^un contrôle d'E1\.10 échoue désormais sur la proposition$")]
    public void ACheckNowFails() =>
        checks.Finds(DeliveryCheck.ApiExamplesValid, new CheckFinding(FindingReason.SchemaViolation, File, "unknown property comment"));

    [When(@"^Karim annule l'acceptation fusionnée de « ([^»]+) »$")]
    public async Task KarimCancels(string example)
    {
        var withdrawalId = new ProposalId("withdrawal-1");
        await cancel.HandleAsync(new CancelAutomaticAcceptanceCommand(Proposal, team!, Key(example), new Reviewer("Karim"), withdrawalId), TestContext.Current.CancellationToken);
        withdrawal = await withdrawals.HandleAsync(new RetrieveWithdrawalQuery(team!, withdrawalId), TestContext.Current.CancellationToken);
    }

    internal void TheProposalIsPastItsRetention() => proposals.Forget(Proposal, team!);

    internal bool AMergeIsKept => merges.Find(Proposal, team!) is not null;

    /// <summary>Whether the state the replicas share does not answer when a proposal is held.</summary>
    internal bool TheStateDoesNotAnswer { set => locks.Unreachable = value; }

    /// <summary>What the operator log said was left to the next retry: for the paths no scenario reads (MergeAutomaticallyTests).</summary>
    internal IReadOnlyList<string> LeftToTheNextRetry => retryLog.Proposals;

    /// <summary>The forge will say the pull request is ready with this head, then answer the merge it is asked.</summary>
    internal void TheForgeWillSayReadyThenAnswer(string head, ForgeMergeOutcome outcome)
    {
        TheForgeWillSayReady(head);
        forge.AnswersNextMerge(outcome, "");
    }

    [Then(@"^la forge a fusionné la PR en attendant la tête « ([^»]+) »$")]
    public void TheForgeMerged(string head) => Assert.Equal([head], forge.MergedHeads);

    [Then(@"^la forge n'a fusionné aucune PR$")]
    public void TheForgeMergedNothing() => Assert.Empty(forge.MergedHeads);

    [Then(@"^la forge a fusionné (\d+) PR$")]
    public void TheForgeMergedCount(int count) => Assert.Equal(count, forge.MergedHeads.Count);

    [Then(@"^la forge n'a été interrogée sur aucune PR$")]
    public void TheForgeWasNotAsked() => Assert.Equal(0, forge.StatusReads);

    [Then(@"^la forge a été interrogée (\d+) fois$")]
    public void TheForgeWasAsked(int times) => Assert.Equal(times, forge.StatusReads);

    [Then(@"^la fusion automatique est « (none|awaiting|merging|merged|stopped) »$")]
    public async Task TheMergeIs(string state)
    {
        var review = await Review();
        string read = review.Status is { } status ? status.State.ToString().ToLowerInvariant() : "none";
        Assert.Equal(state, read);
        Assert.Equal(review.Status, merges.Saved(Proposal, team!));
        if (review.PullRequest is { } pullRequest)
        {
            Assert.Equal(ScriptedForge.Address, pullRequest.Address());
        }
    }

    [Then(@"^la fusion automatique n'est pas autorisée$")]
    public async Task TheMergeIsNotAllowed() => Assert.False((await Review()).Allowed);

    [Then(@"^le journal de fusion de « ([^»]+) » garde « ([^»]+) » « ([a-z_]+) » par « ([^»]+) » à (\d{2}:\d{2}) pour « ([^»]+) »$")]
    public void TheJournalKeeps(string teamSpace, string example, string decision, string reviewer, string time, string reason) =>
        TheJournalKeeps(teamSpace, example, decision, reviewer, time, 0, reason);

    [Then(@"^le journal de fusion de « ([^»]+) » garde « ([^»]+) » « ([a-z_]+) » par « ([^»]+) » à (\d{2}:\d{2}), (\d+) jours plus tard pour « ([^»]+) »$")]
    public void TheJournalKeeps(string teamSpace, string example, string decision, string reviewer, string time, int days, string reason)
    {
        VerdictKind kind = Enum.Parse<VerdictKind>(decision.Replace("_", "", StringComparison.Ordinal), ignoreCase: true);
        List<ProposalItemDecided> kept = [.. Entries(new TeamSpaceId(teamSpace), example).Where(decided => decided.Ruling.Verdict.Decision == kind)];
        Assert.True(kept.Count == 1, string.Join(", ", kept));
        var decided = kept[0];
        Assert.Equal(new Reviewer(reviewer), decided.Ruling.Stamp.Reviewer);
        Assert.Equal(At(time).AddDays(days),
            decided.Ruling.Stamp.DecidedAt);
        Assert.Equal(reason, decided.Ruling.Verdict.Reason.Text);
    }

    [Then(@"^le journal de fusion de « ([^»]+) » ne garde aucune fusion$")]
    public void TheJournalKeepsNoMerge(string teamSpace) =>
        Assert.DoesNotContain(journal.Decisions(new TeamSpaceId(teamSpace)), decided =>
            decided.Ruling.Verdict.Decision is VerdictKind.AutomaticallyMerged or VerdictKind.AutomaticMergeStopped);

    [Then(@"^le journal de fusion de « ([^»]+) » garde l'annulation de « ([^»]+) » par « ([^»]+) »$")]
    public void TheJournalKeepsTheCancellation(string teamSpace, string example, string reviewer)
    {
        var cancelled = Entries(new TeamSpaceId(teamSpace), example)
            .First(decided => decided.Ruling.Verdict.Decision == VerdictKind.AcceptanceCancelled);
        Assert.Equal(new Reviewer(reviewer), cancelled.Ruling.Stamp.Reviewer);
        Assert.Equal(withdrawal!.Value, cancelled.Ruling.Verdict.Reason.Text);
    }

    [Then(@"^une PR de retrait de « ([^»]+) » est proposée$")]
    public async Task AWithdrawalIsProposed(string example)
    {
        Assert.Equal(new ProposalId("withdrawal-1"), withdrawal);
        Assert.True(proposals.Find(withdrawal!, team!)!.AutomaticMergeHold() is not null,
            "a withdrawal never qualifies for an automatic merge");
        Assert.Equal(MergeState.Merged, merges.Find(Proposal, team!)!.Status().State);
    }

    private async Task Submit() =>
        await submitProposal.HandleAsync(new SubmitProposalCommand(Proposal, team!, "Order API", "1.3", "order-api-1.3",
            [new SubmittedFile(File, string.Join("\n", proposed.Keys.Select(example => LineRejectionFilter.Line(Key(example)))))],
            [.. proposed.Select(example => new ReviewItemDraft(Operation, example.Key, "nominal", null, [.. example.Value], []))]), TestContext.Current.CancellationToken);

    private async Task<AutomaticMergeReviewViewModel> Review() =>
        await new RetrieveAutomaticMergeUseCase(proposals, merges, rules, Contributor.OfTheTeam).HandleAsync(new RetrieveAutomaticMergeQuery(Proposal, team!), TestContext.Current.CancellationToken);

    private List<ProposalItemDecided> Entries(TeamSpaceId teamSpace, string example) =>
        [.. journal.Decisions(teamSpace).Where(decided => decided.Item.Key == Key(example))];

    private static ReviewItemKey Key(string example) => new(Operation, new ItemName(example));

    private static DateTimeOffset At(string time) => DateTimeOffset.Parse(Day + time + ":00Z", CultureInfo.InvariantCulture);

    private static List<ValueDraft> Values(int count, string origin) =>
        [.. Enumerable.Range(0, count).Select(index => new ValueDraft("response.body.v" + index, "\"v" + index + "\"", origin))];

    /// <summary>The repositories a config.yaml lists, one « - owner/name » line each.</summary>
    private static IEnumerable<RepositoryName> Repositories(string configuration) =>
        LineRejectionFilter.Lines(configuration).Select(line => line.Trim()).Where(line => line.StartsWith("- ", StringComparison.Ordinal))
            .Select(line => new RepositoryName(Forge.GitHub, line[2..]));

    /// <summary>The operator log of the automatic merge: the proposals it left to the next retry.</summary>
    private sealed class RetryLog : IAutomaticMergeLog
    {
        private readonly ConcurrentQueue<string> proposals = new();

        public IReadOnlyList<string> Proposals => [.. proposals];

        public void AwaitsNextRetry(string proposalId, string? failure) => proposals.Enqueue(proposalId);
    }

    /// <summary>The team's rule, read again on every question.</summary>
    private sealed class Rules(Func<TeamSpaceId, CancellationToken, ValueTask<AcceptanceSetting>> of) : ITeamAcceptanceRules
    {
        public ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            of(teamSpaceId, cancellationToken);
    }

    private sealed class TeamRepositories(Func<TeamSpaceId, AllowedRepositories> of) : ITeamRepositoriesGateway
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => of(teamSpaceId);
    }

    private sealed class TeamBindings(Func<TeamSpaceId, BoundRepositories> of) : ITeamBindings
    {
        public ValueTask<BoundRepositories> RepositoriesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(of(teamSpaceId));
    }

    private sealed class InstanceBindings(Func<RepositoryOwners> owners) : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(owners());
    }

    private sealed class SharedLocks : ProposalLocks
    {
        public bool Unreachable { get; set; }

        protected override Task<IAsyncDisposable?> HoldAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
            Unreachable ? throw new IOException("the state does not answer") : Task.FromResult<IAsyncDisposable?>(new MemoryStream());
    }

    /// <summary>The journal, missing once the write of that rank, counted from 1.</summary>
    private sealed class FlakyJournal(IDecisionJournalGateway journal) : IDecisionJournalGateway
    {
        private int writes;

        public int Failing { get; set; }

        /// <summary>Cancelled right after the first entry is kept: the stop of a shutdown that comes between two writes.</summary>
        public CancellationTokenSource? StopsAfterTheFirstWrite { get; set; }

        public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            writes++;
            if (writes == Failing)
            {
                throw new InvalidOperationException("the journal could not be written");
            }

            await journal.RecordAsync(teamSpaceId, decided, cancellationToken);
            if (StopsAfterTheFirstWrite is { } stop)
            {
                StopsAfterTheFirstWrite = null;
                await stop.CancelAsync();
            }
        }

        public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            journal.DecisionsAsync(teamSpaceId, cancellationToken);
    }

    /// <summary>
    /// The automatic merges, in memory: it keeps the merge objects, and the status each had when it was last saved, so
    /// that a scenario reads only a status that was saved.
    /// </summary>
    private sealed class Merges : IAutomaticMergeRepository
    {
        private readonly List<Foundry.Domain.Proposal.AutomaticMerge> kept = [];
        private readonly Dictionary<(ProposalId, TeamSpaceId), MergeStatus> saved = [];

        public void Save(Foundry.Domain.Proposal.AutomaticMerge merge)
        {
            kept.RemoveAll(other => other.IsFor(merge.ProposalId(), merge.TeamSpaceId()));
            kept.Add(merge);
            saved[(merge.ProposalId(), merge.TeamSpaceId())] = merge.Status();
        }

        public MergeStatus? Saved(ProposalId proposal, TeamSpaceId teamSpace) => saved.GetValueOrDefault((proposal, teamSpace));

        public Foundry.Domain.Proposal.AutomaticMerge? Find(ProposalId proposal, TeamSpaceId teamSpace) =>
            kept.FirstOrDefault(merge => merge.IsFor(proposal, teamSpace));

        public IReadOnlyList<Foundry.Domain.Proposal.AutomaticMerge> Awaiting() => [.. kept.Where(merge => merge.IsAwaiting())];

        public ValueTask SaveAsync(Foundry.Domain.Proposal.AutomaticMerge merge, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Save(merge);
            return ValueTask.CompletedTask;
        }

        public ValueTask ForgetAsync(Foundry.Domain.Proposal.AutomaticMerge merge, CancellationToken cancellationToken)
        {
            kept.RemoveAll(other => other.IsFor(merge.ProposalId(), merge.TeamSpaceId()));
            return ValueTask.CompletedTask;
        }

        public ValueTask<Foundry.Domain.Proposal.AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Find(proposal, teamSpace));

        public ValueTask<IReadOnlyList<Foundry.Domain.Proposal.AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult(Awaiting());
    }

    /// <summary>The <c>config.yaml</c> texts of the team folders, by team space.</summary>
    private sealed class ConfigurationTexts(Dictionary<TeamSpaceId, string> texts) : ITeamFolderFilesGateway
    {
        public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
            ValueTask.FromResult<string?>(null);

        public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => texts.GetValueOrDefault(teamSpaceId);

        public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<bool>(false);

        public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionary(dictionary, text));

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) =>
            throw new NotSupportedException("no dictionary is read to merge automatically");

        public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
            ValueTask.FromResult<string?>(null);

        public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ConfiguredSettings>(ConfiguredSettings.Unread());
    }
}
