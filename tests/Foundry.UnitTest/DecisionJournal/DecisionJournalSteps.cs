using Foundry.UnitTest.Authorization;
// Bindings of decision-journal.feature: every scenario enters through the use cases of Proposal and decision, with an
// in-memory proposal store and journal and a fixed clock. A proposal is named by its API and version (API Pastry 2.0); its
// items are examples of one operation. Scenario names start with their number (S1_…S4_).
using Foundry.Application.Proposal.Published;
using System.Globalization;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DecisionJournal;

[Binding]
public sealed class DecisionJournalSteps
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly OperationKey Operation = new("GET /pastry/{name}");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly SubmitProposalUseCase submitProposal;
    private readonly AcceptItemUseCase acceptItem;
    private readonly RejectItemUseCase rejectItem;
    private readonly ApproveProposalUseCase approveProposal;
    private readonly ListDecisionsUseCase listDecisions;
    private readonly DownloadExamplesArchiveUseCase downloadArchive;

    private DecisionHistoryViewModel? history;

    public DecisionJournalSteps()
    {
        submitProposal = new SubmitProposalUseCase(proposals, Contributor.OfTheTeam);
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock);
        rejectItem = new RejectItemUseCase(proposals.ToChange(), proposals, journal, clock);
        approveProposal = new ApproveProposalUseCase(proposals.ToChange(), proposals, DeliveryGates.Sources(new LineRejectionFilter(), new ScriptedDeliveryChecks()));
        listDecisions = new ListDecisionsUseCase(journal, proposals, Contributor.OfTheTeam);
        downloadArchive = new DownloadExamplesArchiveUseCase(proposals, new JoiningArchiveWriter(), Contributor.OfTheTeam);
    }

    // S1_Claire voit dans le journal le rejet de Karim avec son motif
    [Given(@"^une proposition « ([^»]+) » dont l'exemple « ([^»]+) » est en attente$")]
    public async Task AProposalWithAPendingExample(string proposal, string example) => await Submit(proposal, [example]);

    [Given(@"^il est (\d{2}:\d{2}) le (\d{4}-\d{2}-\d{2})$")]
    public void ItIs(string time, string date) => clock.Set(Instant(date, time));

    [When(@"^Karim rejette l'exemple « ([^»]+) » avec le motif « ([^»]+) »$")]
    public async Task KarimRejects(string example, string reason) => await Reject(ProposalOf("API Pastry 2.0"), example, reason);

    [When("Claire consulte le journal")]
    public async Task ClaireReadsTheJournal() => history = await listDecisions.HandleAsync(ListDecisionsQuery.Of(Payments), TestContext.Current.CancellationToken);

    [Then(@"^le journal montre que (\w+) a rejeté l'exemple « ([^»]+) » de « ([^»]+) » à (\d{2}:\d{2}) le (\d{4}-\d{2}-\d{2})$")]
    public void TheJournalShowsTheRejection(string reviewer, string example, string proposal, string time, string date)
    {
        var entry = OnlyEntry();
        Assert.Equal(new Reviewer(reviewer), entry.Reviewer);
        Assert.Equal(VerdictKind.Rejected, entry.Decision);
        Assert.Equal(ProposalOf(proposal), entry.ProposalId);
        Assert.Equal(Key(example), entry.Item);
        Assert.Equal(Instant(date, time), entry.DecidedAt);
    }

    [Then(@"^la décision porte le motif « ([^»]+) »$")]
    public void TheDecisionCarriesTheReason(string reason) => Assert.Equal(new DecisionReason(reason), OnlyEntry().Reason);

    // S2_Claire filtre le journal sur une proposition livrée et voit ses 14 acceptations
    [Given(@"^une proposition « ([^»]+) » de (\d+) exemples en attente$")]
    public async Task AProposalOfPendingExamples(string proposal, int count) => await Submit(proposal, Examples(count));

    [Given(@"^une autre proposition « ([^»]+) » dont Karim a rejeté l'exemple « ([^»]+) »$")]
    public async Task AnotherProposalKarimRejectedAnExampleOf(string proposal, string example)
    {
        await Submit(proposal, [example]);
        await Reject(ProposalOf(proposal), example, "doublon");
    }

    [When(@"^Claire accepte les (\d+) exemples de « ([^»]+) »$")]
    public async Task ClaireAcceptsTheExamples(int count, string proposal)
    {
        foreach (var example in Examples(count))
        {
            await acceptItem.HandleAsync(new AcceptItemCommand(ProposalOf(proposal), Payments, Key(example), new Reviewer("Claire")), TestContext.Current.CancellationToken);
        }
    }

    [When(@"^Claire approuve la proposition « ([^»]+) »$")]
    public async Task ClaireApproves(string proposal) => await approveProposal.HandleAsync(new ApproveProposalCommand(ProposalOf(proposal), Payments), TestContext.Current.CancellationToken);

    [When(@"^Claire filtre le journal sur la proposition « ([^»]+) »$")]
    public async Task ClaireFiltersTheJournalOn(string proposal) => history = await listDecisions.HandleAsync(ListDecisionsQuery.On(Payments, ProposalOf(proposal)), TestContext.Current.CancellationToken);

    [Then(@"^le journal montre (\d+) acceptations de (\w+) à (\d{2}:\d{2}) le (\d{4}-\d{2}-\d{2})$")]
    public void TheJournalShowsAcceptations(int count, string reviewer, string time, string date)
    {
        Assert.NotNull(history);
        var entries = history.Entries;
        Assert.Equal(count, entries.Count);
        Assert.True(
            entries.All(entry => entry.Decision == VerdictKind.Accepted && entry.Reviewer == new Reviewer(reviewer) && entry.DecidedAt == Instant(date, time)),
            "chaque entrée est une acceptation de " + reviewer);
        Assert.Equal(
            Examples(count).Select(Key).OrderBy(ItemNameOf, StringComparer.Ordinal).ToList(),
            entries.Select(entry => entry.Item).OrderBy(ItemNameOf, StringComparer.Ordinal).ToList());
    }

    [Then(@"^chacune pointe vers la livraison « ([^»]+) »$")]
    public void EachPointsToTheDelivery(string archive)
    {
        Assert.NotNull(history);
        Assert.True(history.Entries.All(entry => entry.Delivery == new ArchiveName(archive)), "chaque décision pointe vers " + archive);
    }

    // S3_Le journal n'invente aucune entrée pour une proposition sans décision
    [Then(@"^aucune entrée n'apparaît pour la proposition « ([^»]+) »$")]
    public async Task NoEntryForTheProposal(string proposal)
    {
        Assert.NotNull(history);
        Assert.Single(history.Entries);
        Assert.True(history.Entries.All(entry => entry.ProposalId != ProposalOf(proposal)));
        Assert.Empty((await listDecisions.HandleAsync(ListDecisionsQuery.On(Payments, ProposalOf(proposal)), TestContext.Current.CancellationToken)).Entries);
    }

    // S4_Un exemple rejeté ne part pas dans l'archive livrée
    [Given(@"^une proposition « ([^»]+) » dont les exemples « ([^»]+) » et « ([^»]+) » sont en attente$")]
    public async Task AProposalWithTwoPendingExamples(string proposal, string first, string second) => await Submit(proposal, [first, second]);

    [When(@"^Claire accepte l'exemple « ([^»]+) » de « ([^»]+) »$")]
    public async Task ClaireAcceptsTheExample(string example, string proposal) =>
        await acceptItem.HandleAsync(new AcceptItemCommand(ProposalOf(proposal), Payments, Key(example), new Reviewer("Claire")), TestContext.Current.CancellationToken);

    [Then(@"^l'archive livrée de « ([^»]+) » contient l'exemple « ([^»]+) » et pas l'exemple « ([^»]+) »$")]
    public async Task TheDeliveredArchiveHoldsOnly(string proposal, string kept, string rejected)
    {
        var archive = await downloadArchive.HandleAsync(new DownloadExamplesArchiveQuery(ProposalOf(proposal), Payments), TestContext.Current.CancellationToken);
        var delivered = LineRejectionFilter.Lines(Encoding.UTF8.GetString(archive.Content.Span)).ToList();
        Assert.Equal([LineRejectionFilter.Line(Key(kept))], delivered);
        Assert.DoesNotContain(LineRejectionFilter.Line(Key(rejected)), delivered);
    }

    private async Task Submit(string proposal, IReadOnlyList<string> examples)
    {
        var version = proposal[(proposal.LastIndexOf(' ') + 1)..];
        var api = proposal[..proposal.LastIndexOf(' ')];
        var stem = ProposalOf(proposal).Value;
        await submitProposal.HandleAsync(new SubmitProposalCommand(new Foundry.Domain.Proposal.ProposalId(stem), Payments, api, version, stem,
            [new SubmittedFile("examples/" + stem + ".examples.yaml", string.Join("\n", examples.Select(example => LineRejectionFilter.Line(Key(example)))))],
            [.. examples.Select(example => new ReviewItemDraft(Operation, example, "boundary-values"))]), TestContext.Current.CancellationToken);
    }

    private async Task Reject(ProposalId proposal, string example, string reason) =>
        await rejectItem.HandleAsync(new RejectItemCommand(proposal, Payments, Key(example), new Reviewer("Karim"), new DecisionReason(reason)), TestContext.Current.CancellationToken);

    private DecisionEntry OnlyEntry()
    {
        Assert.NotNull(history);
        Assert.Single(history.Entries);
        return history.Entries[0];
    }

    /// <summary><c>API Pastry 2.0</c> is the proposal <c>api-pastry-2.0</c>.</summary>
    private static ProposalId ProposalOf(string proposal) => new(proposal.ToLowerInvariant().Replace(' ', '-'));

    private static ReviewItemKey Key(string example) => new(Operation, new ItemName(example));

    private static List<string> Examples(int count) => [.. Enumerable.Range(1, count).Select(rank => "exemple " + rank.ToString(CultureInfo.InvariantCulture))];

    private static string ItemNameOf(ReviewItemKey key) => key.ItemName.Value;

    private static DateTimeOffset Instant(string date, string time) =>
        DateTimeOffset.Parse(date + "T" + time + ":00Z", CultureInfo.InvariantCulture);

    /// <summary>The archive writer of the scenario: the contents of the files, one per line.</summary>
    private sealed class JoiningArchiveWriter : IArchiveWriterGateway
    {
        public ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken) => ValueTask.FromResult(Encoding.UTF8.GetBytes(string.Join("\n", files.Select(file => file.Content))));
    }
}
