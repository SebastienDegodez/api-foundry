// Bindings of automatic-acceptance.feature: a proposal enters through SubmitProposalUseCase, followed by the team's rule
// as the composition root wires it (AcceptAutomaticallyUseCase, the rule read by Team context's
// RetrieveAutomaticAcceptanceUseCase from the team folder's config.yaml held in memory); the cancellation through
// CancelAutomaticAcceptanceUseCase, the command the Review screen calls. Every example is an example of POST /orders,
// one line each in the proposal's file, which LineRejectionFilter edits as the YAML filter edits APIExamples.
using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.AutomaticAcceptance;

[Binding]
public sealed class AutomaticAcceptanceSteps
{
    private const string File = "examples/order-api-1.3.examples.yaml";
    private const string Unreadable = "<unreadable>";
    private const string Day = "2026-12-04T";

    private static readonly OperationKey Operation = new("POST /orders");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly LineRejectionFilter filter = new();
    private readonly IDeliverySources gate;
    private readonly Dictionary<TeamSpaceId, string> configurations = [];
    private readonly ITeamAcceptanceRules rules;
    private readonly Journal failing;
    private readonly SubmitProposalUseCase submitProposal;
    private readonly CancelAutomaticAcceptanceUseCase cancel;
    private readonly RetrieveWithdrawalUseCase withdrawals;
    private readonly Dictionary<string, Example> proposed = [];
    private readonly List<string> extraLines = [];

    private TeamSpaceId? team;
    private ProposalId? proposal;
    private List<string> approvedFiles = [];
    private ProposalId? withdrawal;
    private AutomaticAcceptanceNotFoundException? refusal;
    private int cancellations;

    public AutomaticAcceptanceSteps()
    {
        gate = DeliveryGates.Sources(filter, checks);
        var retrieveAcceptance = new RetrieveAutomaticAcceptanceUseCase(new ConfigurationTexts(configurations));
        rules = new Rules(teamSpace => Setting(retrieveAcceptance.Handle(new RetrieveAutomaticAcceptanceQuery(teamSpace))));
        failing = new Journal(journal);
        var acceptAutomatically = new AcceptAutomaticallyUseCase(proposals, proposals, failing, clock, gate, rules);
        submitProposal = new SubmitProposalUseCase(proposals, acceptAutomatically.Handle, acceptAutomatically.HandleAsync, ISubmissionLog.Silent);
        cancel = new CancelAutomaticAcceptanceUseCase(proposals, proposals, journal, clock, filter);
        withdrawals = new RetrieveWithdrawalUseCase(proposals);
    }

    [Given(@"^il est (\d{2}:\d{2})$")]
    public void ItIs(string time) => clock.Set(At(time));

    [Given(@"^le fichier « \.foundry/config\.yaml » de « ([^»]+) » écrit :$")]
    public void TheConfigurationWrites(string teamSpace, string text) => configurations[new TeamSpaceId(teamSpace)] = text + "\n";

    [Given(@"^le fichier « \.foundry/config\.yaml » de « ([^»]+) » ne se lit pas$")]
    public void TheConfigurationCannotBeRead(string teamSpace) => configurations[new TeamSpaceId(teamSpace)] = Unreadable;

    // Reqnroll binds only the groups that matched: each step with an optional « et N valeurs « … » » part is bound
    // twice, without it and with it.
    [Given(@"^une génération de « ([^»]+) » propose « ([^»]+) » avec (\d+) valeurs? « ([^»]+) »$")]
    public void AGenerationProposes(string teamSpace, string example, int count, string origin) =>
        AGenerationProposes(teamSpace, example, count, origin, 0, "");

    [Given(@"^une génération de « ([^»]+) » propose « ([^»]+) » avec (\d+) valeurs? « ([^»]+) » et (\d+) valeurs? « ([^»]+) »$")]
    public void AGenerationProposes(string teamSpace, string example, int count, string origin, int more, string otherOrigin)
    {
        team = new TeamSpaceId(teamSpace);
        ItProposes(example, count, origin, more, otherOrigin);
    }

    [Given(@"^elle propose « ([^»]+) » avec (\d+) valeurs? « ([^»]+) »$")]
    public void ItProposes(string example, int count, string origin) => ItProposes(example, count, origin, 0, "");

    [Given(@"^elle propose « ([^»]+) » avec (\d+) valeurs? « ([^»]+) » et (\d+) valeurs? « ([^»]+) »$")]
    public void ItProposes(string example, int count, string origin, int more, string otherOrigin) =>
        proposed[example] = new Example([.. Values(count, origin, 0), .. Values(more, otherOrigin, count)], []);

    [Given(@"^elle propose « ([^»]+) » avec (\d+) valeurs « ([^»]+) » et la note « ([^»]+) »$")]
    public void ItProposesWithANote(string example, int count, string origin, string note) =>
        proposed[example] = new Example([.. Values(count, origin, 0)], [new NoteDraft("response.body.v0", note)]);

    [Given(@"^elle propose « ([^»]+) » sans valeur$")]
    public void ItProposesWithoutValues(string example) => proposed[example] = new Example([], []);

    [Given(@"^le fichier proposé contient aussi la clé « ([^»]+) »$")]
    public void TheFileHoldsASecret(string secret) => extraLines.Add("# " + secret);

    [Given(@"^la génération se termine$")]
    [When(@"^la génération se termine$")]
    public async Task TheGenerationEnds()
    {
        proposal = new ProposalId("order-api-1.3");
        await submitProposal.HandleAsync(new SubmitProposalCommand(proposal.Value, team!, "Order API", "1.3", "order-api-1.3",
            [new SubmittedFile(File, string.Join("\n", proposed.Keys.Select(example => LineRejectionFilter.Line(Key(example))).Concat(extraLines)))],
            [.. proposed.Select(example => new ReviewItemDraft(Operation, example.Key, "nominal", null,
                [.. example.Value.Values], [.. example.Value.Notes]))]), TestContext.Current.CancellationToken);
    }

    [Given(@"^Karim approuve la proposition de l'Order API$")]
    [When(@"^Karim approuve la proposition de l'Order API$")]
    public async Task KarimApproves()
    {
        await new ApproveProposalUseCase(proposals, proposals, gate).HandleAsync(new ApproveProposalCommand(proposal!, team!), TestContext.Current.CancellationToken);
        approvedFiles = await Files(proposal!);
    }

    [Given(@"^Karim accepte « ([^»]+) »$")]
    public async Task KarimAccepts(string example) =>
        await new AcceptItemUseCase(proposals, proposals, journal, clock)
            .HandleAsync(new AcceptItemCommand(proposal!, team!, Key(example), new Reviewer("Karim")), TestContext.Current.CancellationToken);

    [Given(@"^Karim annule la fusion automatique de « ([^»]+) »$")]
    [When(@"^Karim annule la fusion automatique de « ([^»]+) »$")]
    public async Task KarimCancels(string example)
    {
        try
        {
            cancellations++;
            var withdrawalId = new ProposalId("withdrawal-" + cancellations);
            await cancel.HandleAsync(new CancelAutomaticAcceptanceCommand(proposal!, team!, Key(example), new Reviewer("Karim"), withdrawalId), TestContext.Current.CancellationToken);
            withdrawal = await withdrawals.HandleAsync(new RetrieveWithdrawalQuery(team!, withdrawalId), TestContext.Current.CancellationToken);
        }
        catch (AutomaticAcceptanceNotFoundException refused)
        {
            refusal = refused;
        }
    }

    [Then(@"^« ([^»]+) » est accepté automatiquement$")]
    public async Task IsAcceptedAutomatically(string example) => Assert.Equal(Decision.AutomaticallyAccepted, (await Item(example)).Decision);

    [Then(@"^« ([^»]+) » attend une décision$")]
    public async Task AwaitsADecision(string example) => Assert.Equal(Decision.Pending, (await Item(example)).Decision);

    [Then(@"^« ([^»]+) » reste accepté$")]
    public async Task StaysAccepted(string example) => Assert.Equal(Decision.Accepted, (await Item(example)).Decision);

    [Then(@"^« ([^»]+) » a le score (\d\.\d{2})$")]
    public async Task TheScoreIs(string example, string score) =>
        Assert.Equal(decimal.Parse(score, CultureInfo.InvariantCulture), (await Item(example)).Confidence.Score());

    [Then(@"^la proposition est approuvée$")]
    public async Task TheProposalIsApproved() => Assert.True((await Review(proposal!)).Approved);

    [Then(@"^le journal de « ([^»]+) » garde « ([^»]+) » accepté automatiquement par « ([^»]+) » à (\d{2}:\d{2}) pour « ([^»]+) »$")]
    public void TheJournalKeepsTheAcceptance(string teamSpace, string example, string reviewer, string time, string reason)
    {
        var decided = Only(Entries(new TeamSpaceId(teamSpace), example));
        Assert.Equal(VerdictKind.AutomaticallyAccepted, decided.Ruling.Verdict.Decision);
        Assert.Equal(new Reviewer(reviewer), decided.Ruling.Stamp.Reviewer);
        Assert.Equal(At(time), decided.Ruling.Stamp.DecidedAt);
        Assert.Equal(reason, decided.Ruling.Verdict.Reason.Text);
    }

    [Then(@"^le journal de « ([^»]+) » ne garde rien sur « ([^»]+) »$")]
    public void TheJournalKeepsNothingOn(string teamSpace, string example) => Assert.Empty(Entries(new TeamSpaceId(teamSpace), example));

    [Then(@"^le journal de « ([^»]+) » est vide$")]
    public void TheJournalIsEmpty(string teamSpace) => Assert.Empty(journal.Decisions(new TeamSpaceId(teamSpace)));

    [Then(@"^la revue dit que la fusion automatique est autorisée et que le seuil est invalide$")]
    public async Task TheReviewSaysAllowedButInvalid()
    {
        var review = await Review(proposal!);
        Assert.True(review.AutomaticAcceptance, "autorisée");
        Assert.True(review.ThresholdInvalid, "seuil invalide");
    }

    [Then(@"^la revue dit que la fusion automatique n'est pas autorisée$")]
    public async Task TheReviewSaysNotAllowed() => Assert.False((await Review(proposal!)).AutomaticAcceptance);

    [Then(@"^aucune PR de retrait n'est proposée$")]
    public void NoWithdrawal()
    {
        Assert.Null(withdrawal);
        Assert.Null(proposals.Find(new ProposalId("withdrawal-" + cancellations), team!));
    }

    [Then(@"^le journal de « ([^»]+) » garde l'annulation de « ([^»]+) » par « ([^»]+) » à (\d{2}:\d{2})$")]
    public void TheJournalKeepsTheCancellation(string teamSpace, string example, string reviewer, string time)
    {
        var decided = Cancellation(new TeamSpaceId(teamSpace), example);
        Assert.Equal(new Reviewer(reviewer), decided.Ruling.Stamp.Reviewer);
        Assert.Equal(At(time), decided.Ruling.Stamp.DecidedAt);
        Assert.Equal("", decided.Ruling.Verdict.Reason.Text);
    }

    [Then(@"^le journal de « ([^»]+) » garde l'annulation de « ([^»]+) » par « ([^»]+) » avec la PR de retrait$")]
    public void TheJournalKeepsTheCancellationWithTheWithdrawal(string teamSpace, string example, string reviewer)
    {
        var decided = Cancellation(new TeamSpaceId(teamSpace), example);
        Assert.Equal(new Reviewer(reviewer), decided.Ruling.Stamp.Reviewer);
        Assert.Equal(withdrawal!.Value, decided.Ruling.Verdict.Reason.Text);
    }

    [Then(@"^une PR de retrait est proposée dont les fichiers ne gardent que « ([^»]+) »$")]
    public async Task AWithdrawalIsProposed(string kept)
    {
        Assert.Equal(new ProposalId("withdrawal-" + cancellations), withdrawal);
        Assert.Equal([LineRejectionFilter.Line(Key(kept))], await Files(withdrawal!));
    }

    [Given(@"^le journal de l'équipe refuse sa (\d+)e écriture$")]
    public void TheJournalRefuses(int write) => failing.Refuse(write);

    [Then(@"^« ([^»]+) » est retiré$")]
    public async Task IsWithdrawn(string example) => Assert.Equal(Decision.Withdrawn, (await Item(example)).Decision);

    [Then(@"^la PR de retrait n'a aucun exemple à décider et note le retrait de « ([^»]+) »$")]
    public async Task TheWithdrawalHasNoItem(string example)
    {
        var review = await Review(withdrawal!);
        Assert.Empty(review.Items);
        Assert.Equal(0, review.PendingCount);
        Assert.Equal(
            [new ProposalNote("AutomaticAcceptanceWithdrawn", new[] { Operation.Value, example, proposal!.Value }.ToValueList())],
            review.Notes);
        Assert.Equal((await Review(proposal)).Subject, review.Subject);
    }

    [Then(@"^la proposition approuvée reste telle qu'elle a été approuvée$")]
    public async Task TheApprovedProposalStays()
    {
        Assert.True((await Review(proposal!)).Approved);
        Assert.Equal(approvedFiles, await Files(proposal!));
        Assert.Equal(2, approvedFiles.Count);
    }

    [Then(@"^l'annulation est refusée : « ([^»]+) » n'est pas accepté automatiquement$")]
    public void TheCancellationIsRefused(string example) => Assert.Equal(Key(example), refusal!.Key);

    [Then(@"^le journal de « ([^»]+) » garde une seule annulation$")]
    public void TheJournalKeepsOneCancellation(string teamSpace)
    {
        Assert.Single(journal.Decisions(new TeamSpaceId(teamSpace)),
            decided => decided.Ruling.Verdict.Decision == VerdictKind.AcceptanceCancelled);
        Assert.IsType<AutomaticAcceptanceNotFoundException>(refusal);
    }

    private ProposalItemDecided Cancellation(TeamSpaceId teamSpace, string example) =>
        Only([.. Entries(teamSpace, example).Where(decided => decided.Ruling.Verdict.Decision == VerdictKind.AcceptanceCancelled)]);

    private static ProposalItemDecided Only(List<ProposalItemDecided> decisions)
    {
        Assert.True(decisions.Count == 1, string.Join(", ", decisions));
        return decisions[0];
    }

    private List<ProposalItemDecided> Entries(TeamSpaceId teamSpace, string example) =>
        [.. journal.Decisions(teamSpace).Where(decided => decided.Item.Key == Key(example))];

    private async Task<List<string>> Files(ProposalId id)
    {
        var review = await Review(id);
        IEnumerable<ProposedFile> files = review.Approved && id == proposal
            ? proposals.Find(id, team!)!.ApprovedSnapshot().Files()
            : review.Files;
        return [.. files.SelectMany(file => LineRejectionFilter.Lines(file.Content))];
    }

    private async Task<ProposalReviewViewModel> Review(ProposalId id) =>
        await RetrieveProposalUseCase.WithAcceptance(proposals, rules).HandleAsync(new RetrieveProposalQuery(id, team!), TestContext.Current.CancellationToken);

    private async Task<ProposalReviewViewModel.Item> Item(string example) =>
        (await Review(proposal!)).Items.First(item => item.Key == Key(example));

    private static ReviewItemKey Key(string example) => new(Operation, new ItemName(example));

    private static DateTimeOffset At(string time) => DateTimeOffset.Parse(Day + time + ":00Z", CultureInfo.InvariantCulture);

    private static IEnumerable<ValueDraft> Values(int count, string origin, int from) =>
        Enumerable.Range(from, count).Select(index => new ValueDraft("response.body.v" + index, "\"v" + index + "\"", origin));

    private static AcceptanceSetting Setting(AutomaticAcceptanceSetting setting) =>
        new(setting.Allowed, new ReviewThreshold(setting.Threshold.Threshold.Value, setting.Threshold.Valid));

    /// <summary>The team's rule, read again on every question.</summary>
    private sealed class Rules(Func<TeamSpaceId, AcceptanceSetting> of) : ITeamAcceptanceRules
    {
        public AcceptanceSetting Of(TeamSpaceId teamSpaceId) => of(teamSpaceId);

        public ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(of(teamSpaceId));
    }

    /// <summary>The journal, refusing the write it is told to refuse, as a full disk would.</summary>
    private sealed class Journal(InMemoryDecisionJournal kept) : IDecisionJournalGateway
    {
        private int writes;
        private int refused;

        public void Refuse(int write) => refused = write;

        public void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided)
        {
            writes++;
            if (writes == refused)
            {
                throw new IOException("journal.jsonl cannot be written");
            }

            kept.Record(teamSpaceId, decided);
        }

        public IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId) => kept.Decisions(teamSpaceId);

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, decided);
            return ValueTask.CompletedTask;
        }

        public ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Decisions(teamSpaceId));
    }

    /// <summary>The values and notes of one proposed example.</summary>
    private sealed record Example(List<ValueDraft> Values, List<NoteDraft> Notes);

    /// <summary>The <c>config.yaml</c> texts of the team folders, by team space; one that cannot be read is refused.</summary>
    private sealed class ConfigurationTexts(Dictionary<TeamSpaceId, string> texts) : ITeamFolderFilesGateway
    {
        public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
            ValueTask.FromResult(DictionaryText(teamSpaceId, dictionary));

        public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

        public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) =>
            texts.GetValueOrDefault(teamSpaceId) == Unreadable
                ? throw new TeamFolderUnreadableException()
                : texts.GetValueOrDefault(teamSpaceId);

        public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationUnreadable(teamSpaceId));

        public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

        public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionary(dictionary, text));

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) =>
            throw new NotSupportedException("no dictionary is read to accept automatically");

        public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
            ValueTask.FromResult(MemoryText(teamSpaceId, file));

        public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

        public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadConfiguration(text));

        public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
    }
}
