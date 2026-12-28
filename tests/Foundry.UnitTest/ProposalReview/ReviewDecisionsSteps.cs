using Foundry.UnitTest.Authorization;
// Bindings of review-decisions.feature: every scenario enters through the commands and queries of Proposal and decision
// that the Review screen and « foundry review » both call (E5.4), with an in-memory proposal store and journal, a fixed
// clock and line-based examples files (LineExamples). « Price at minimum » is an example of PATCH /pastries/{name}, every
// other one of GET /pastries/{name}.
using Foundry.Application.Proposal.Published;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Proposal;

namespace Foundry.UnitTest.ProposalReview;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ReviewDecisionsSteps
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Pastry = new("api-pastry-2.0");
    private const string ReviewerOrigin = "reviewer";

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly LineExamples examples = new();
    private readonly SubmitProposalUseCase submitProposal;
    private readonly AcceptItemUseCase acceptItem;
    private readonly RejectItemUseCase rejectItem;
    private readonly CorrectItemUseCase correctItem;
    private readonly ApproveProposalUseCase approveProposal;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly ListDecisionsUseCase listDecisions;
    private readonly DownloadExamplesArchiveUseCase downloadArchive;

    private readonly List<(string Example, List<ValueDraft> Values)> proposed = [];
    private string api = "";
    private bool submitted;
    private Exception? refusal;

    public ReviewDecisionsSteps()
    {
        submitProposal = new SubmitProposalUseCase(proposals, Contributor.OfTheTeam);
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock);
        rejectItem = new RejectItemUseCase(proposals.ToChange(), proposals, journal, clock);
        correctItem = new CorrectItemUseCase(proposals.ToChange(), proposals, journal,
            new CorrectionSourcesDouble(clock, new ExampleEditing(new NoFindings(), examples)), new CorrectionEvents());
        approveProposal = new ApproveProposalUseCase(proposals.ToChange(), proposals, DeliveryGates.Sources(examples, new ScriptedDeliveryChecks()));
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
        listDecisions = new ListDecisionsUseCase(journal, proposals, Contributor.OfTheTeam);
        downloadArchive = new DownloadExamplesArchiveUseCase(proposals, new JoinedLines(), Contributor.OfTheTeam);
    }

    // S1_Claire accepte « Millefeuille found » en un clic
    [Given(@"^la revue de « ([^»]+) » propose les exemples « ([^»]+) » et « ([^»]+) » en attente$")]
    public void TheReviewProposes(string proposal, string first, string second)
    {
        api = proposal;
        proposed.Add((first, []));
        proposed.Add((second, []));
    }

    [Given(@"^l'horloge de la revue marque (\d{2}:\d{2}) le (\d{4}-\d{2}-\d{2})$")]
    public void TheClockOfTheReviewReads(string time, string date) => clock.Set(Instant(date, time));

    [When(@"^Claire accepte « ([^»]+) » dans la revue$")]
    public async Task ClaireAccepts(string example)
    {
        await Submitted();
        await acceptItem.HandleAsync(new AcceptItemCommand(Pastry, Payments, Key(example), new Reviewer("Claire")), TestContext.Current.CancellationToken);
    }

    [Then(@"^« ([^»]+) » est accepté par (\w+) à (\d{2}:\d{2}) le (\d{4}-\d{2}-\d{2})$")]
    public async Task IsAcceptedBy(string example, string reviewer, string time, string date)
    {
        Assert.Equal(Decision.Accepted, (await Item(example)).Decision);
        var entry = await LatestEntry(example);
        Assert.Equal(VerdictKind.Accepted, entry.Decision);
        Assert.Equal(new Reviewer(reviewer), entry.Reviewer);
        Assert.Equal(Instant(date, time), entry.DecidedAt);
    }

    [Then(@"^« ([^»]+) » reste en attente$")]
    public async Task StaysPending(string example) => Assert.Equal(Decision.Pending, (await Item(example)).Decision);

    // S2_Claire corrige le prix de « Price at minimum » de 0.01 à 0.10
    [Given(@"^« ([^»]+) » propose « ([^»]+) » à « ([^»]+) »$")]
    public void ProposesTheValue(string example, string path, string value) =>
        proposed.Single(entry => entry.Example == example).Values.Add(new ValueDraft(path, value, "contract"));

    [When(@"^Claire corrige « ([^»]+) » de « ([^»]+) » à « ([^»]+) » dans la revue$")]
    public async Task ClaireCorrects(string path, string example, string value)
    {
        await Submitted();
        try
        {
            await Correct(path, example, value);
        }
        catch (Exception refused)
        {
            refusal = refused;
        }
    }

    [Then(@"^« ([^»]+) » propose « ([^»]+) » à « ([^»]+) », corrigé par la relectrice$")]
    public async Task ProposesTheCorrectedValue(string example, string path, string value)
    {
        Assert.Equal(new ValueProvenance(path, value, ReviewerOrigin), (await Item(example)).Values.FirstOrDefault(traced => traced.Path == path));
        Assert.Contains(LineExamples.Line(Key(example), path, value), PlainText.Lines((await Retrieve()).Files[0].Content));
    }

    [Then(@"^le journal de la revue garde la correction de (\w+) sur « ([^»]+) » : « ([^»]+) »$")]
    public async Task TheJournalKeepsTheCorrection(string reviewer, string example, string reason)
    {
        var entry = await LatestEntry(example);
        Assert.Equal(VerdictKind.Corrected, entry.Decision);
        Assert.Equal(new Reviewer(reviewer), entry.Reviewer);
        Assert.Equal(new DecisionReason(reason), entry.Reason);
    }

    // S3_L'exemple corrigé est accepté et l'exemple rejeté avec son motif ne part pas
    [Given(@"^Claire a corrigé « ([^»]+) » de « ([^»]+) » à « ([^»]+) »$")]
    public async Task ClaireCorrected(string path, string example, string value)
    {
        await Submitted();
        await Correct(path, example, value);
    }

    [When(@"^Claire rejette « ([^»]+) » dans la revue avec le motif « ([^»]+) »$")]
    public async Task ClaireRejects(string example, string reason)
    {
        await Submitted();
        await rejectItem.HandleAsync(new RejectItemCommand(Pastry, Payments, Key(example), new Reviewer("Claire"), new DecisionReason(reason)), TestContext.Current.CancellationToken);
    }

    [When(@"^Claire approuve la revue$")]
    public async Task ClaireApproves() => await approveProposal.HandleAsync(new ApproveProposalCommand(Pastry, Payments), TestContext.Current.CancellationToken);

    [Then(@"^l'archive livrée porte « ([^»]+) » avec « ([^»]+) » à « ([^»]+) » et pas « ([^»]+) »$")]
    public async Task TheDeliveredArchiveHolds(string kept, string path, string value, string rejected)
    {
        var delivered = PlainText.Lines(Encoding.UTF8.GetString(
            (await downloadArchive.HandleAsync(new DownloadExamplesArchiveQuery(Pastry, Payments), TestContext.Current.CancellationToken)).Content.Span));
        Assert.Equal([LineExamples.Line(Key(kept), path, value)], delivered);
        Assert.DoesNotContain(delivered, line => line.Contains(rejected, StringComparison.Ordinal));
    }

    [Then(@"^le journal de la revue garde le rejet de (\w+) sur « ([^»]+) » avec le motif « ([^»]+) »$")]
    public async Task TheJournalKeepsTheRejection(string reviewer, string example, string reason)
    {
        var entry = await LatestEntry(example);
        Assert.Equal(VerdictKind.Rejected, entry.Decision);
        Assert.Equal(new Reviewer(reviewer), entry.Reviewer);
        Assert.Equal(new DecisionReason(reason), entry.Reason);
        Assert.Equal(Decision.Rejected, (await Item(example)).Decision);
    }

    // S4_Une valeur que l'exemple ne porte pas ne se corrige pas
    [Then(@"^la correction est refusée : « ([^»]+) » ne porte pas « ([^»]+) »$")]
    public async Task TheCorrectionIsRefused(string example, string path)
    {
        var refused = Assert.IsType<CorrectedValueNotTracedException>(refusal);
        Assert.Equal(path, refused.Path);
        Assert.DoesNotContain((await Item(example)).Values, value => value.Origin() == ReviewerOrigin);
    }

    [Then(@"^le journal de la revue ne garde aucune décision$")]
    public async Task TheJournalKeepsNoDecision() => Assert.Empty((await listDecisions.HandleAsync(ListDecisionsQuery.On(Payments, Pastry), TestContext.Current.CancellationToken)).Entries);

    // S5_Un exemple accepté puis corrigé attend de nouveau une décision
    [Given(@"^Claire a accepté « ([^»]+) »$")]
    public async Task ClaireAccepted(string example) => await ClaireAccepts(example);

    private Task Correct(string path, string example, string value) =>
        correctItem.HandleAsync(new CorrectItemCommand(Pastry, Payments, Key(example), new Reviewer("Claire"), new Correction(path, value)),
            TestContext.Current.CancellationToken);

    private async Task Submitted()
    {
        if (submitted)
        {
            return;
        }

        submitted = true;
        var version = api[(api.LastIndexOf(' ') + 1)..];
        var name = api[..api.LastIndexOf(' ')];
        var lines = string.Join("\n", proposed.SelectMany(example =>
            example.Values.Select(value => LineExamples.Line(Key(example.Example), value.Path, value.Value))));
        await submitProposal.HandleAsync(new SubmitProposalCommand(Pastry, Payments, name, version, Pastry.Value,
            [new SubmittedFile("examples/" + Pastry.Value + ".examples.yaml", lines)],
            [.. proposed.Select(example => new ReviewItemDraft(Key(example.Example).Operation, example.Example,
                "boundary-values", null, [.. example.Values], []))]), TestContext.Current.CancellationToken);
    }

    private async Task<ProposalReviewViewModel> Retrieve() => await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Pastry, Payments), TestContext.Current.CancellationToken);

    private async Task<ProposalReviewViewModel.Item> Item(string example) => (await Retrieve()).Items.First(item => item.Key == Key(example));

    private async Task<DecisionEntry> LatestEntry(string example)
    {
        var entries = (await listDecisions.HandleAsync(ListDecisionsQuery.On(Payments, Pastry), TestContext.Current.CancellationToken)).Entries
            .Where(entry => entry.Item == Key(example))
            .ToList();
        Assert.True(entries.Count > 0, "le journal garde une décision sur " + example);
        return entries[0];
    }

    private static ReviewItemKey Key(string example)
    {
        var operation = example == "Price at minimum" ? "PATCH /pastries/{name}" : "GET /pastries/{name}";
        return new ReviewItemKey(new OperationKey(operation), new ItemName(example));
    }

    private static DateTimeOffset Instant(string date, string time) =>
        DateTimeOffset.Parse(date + "T" + time + ":00Z", CultureInfo.InvariantCulture);

    /// <summary>The conformance of these scenarios: every value conforms.</summary>
    private sealed class NoFindings : IValueConformance
    {
        public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) => ConformanceFindings.None();
    }

    /// <summary>The archive of these scenarios: the contents of its files, one after the other.</summary>
    private sealed class JoinedLines : IArchiveWriterGateway
    {
        public byte[] Pack(ProposedFiles files) => Encoding.UTF8.GetBytes(string.Join("\n", files.Select(file => file.Content)));

        public ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken) => ValueTask.FromResult(Pack(files));
    }
}
