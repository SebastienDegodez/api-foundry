using Foundry.UnitTest.Authorization;
// Bindings of example-editor.feature: the editor asks the query ValidateEditedValue at each keystroke, as the Review
// screen does (E5.5), and a correction goes through CorrectItem; the contract's schema is the one the steps state
// (ContractRules), the examples are line-based files (LineExamples); the team memory a correction teaches is the double
// RecordedMemoryJournal.
using Foundry.Application.Proposal.Published;
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamMemoryScenarios;
using Reqnroll;

namespace Foundry.UnitTest.ProposalReview;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ExampleEditorSteps
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Pastry = new("api-pastry-2.0-editor");
    private static readonly ReviewItemKey PriceAtMinimum = new(new OperationKey("PATCH /pastries/{name}"), new ItemName("Price at minimum"));
    private static readonly Reviewer Claire = new("Claire");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly LineExamples examples = new();
    private readonly ContractRules contract = new();
    private readonly ValidateEditedValueUseCase validate;
    private readonly RecordedMemoryJournal memory = new();
    private readonly CorrectItemUseCase correctItem;
    private readonly AcceptItemUseCase acceptItem;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly ListDecisionsUseCase listDecisions;

    private ConformanceFindings? findings;

    public ExampleEditorSteps()
    {
        validate = new ValidateEditedValueUseCase(proposals, contract, Contributor.OfTheTeam);
        correctItem = new CorrectItemUseCase(proposals.ToChange(), proposals, journal,
            new CorrectionSourcesDouble(clock, new ExampleEditing(contract, examples)),
            new CorrectionEvents(new RememberProposalCorrectionHandler(memory)));
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), proposals, journal, clock);
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
        listDecisions = new ListDecisionsUseCase(journal, proposals, Contributor.OfTheTeam);
    }

    [Given(@"^l'éditeur ouvre « ([^»]+) » de « ([^»]+) », en attente, avec « ([^»]+) » à « ([^»]+) », « ([^»]+) » à « ([^»]+) » et « ([^»]+) » à « ([^»]+) »$")]
    public async Task TheEditorOpens(string example, string api, string firstPath, string firstValue, string secondPath, string secondValue,
        string thirdPath, string thirdValue)
    {
        Assert.Equal(PriceAtMinimum.ItemName.Value, example);
        ValueList<ValueDraft> values = [new ValueDraft(firstPath, firstValue, "technique"),
            new ValueDraft(secondPath, secondValue, "contract"), new ValueDraft(thirdPath, thirdValue, "dictionary")];
        var lines = string.Join("\n", values.Select(value => LineExamples.Line(PriceAtMinimum, value.Path, value.Value)));
        var name = api[..api.LastIndexOf(' ')];
        var version = api[(api.LastIndexOf(' ') + 1)..];
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Pastry, Payments, name, version,
            Pastry.Value, [new SubmittedFile("examples/" + Pastry.Value + ".examples.yaml", lines)],
            [new ReviewItemDraft(PriceAtMinimum.Operation, example, "boundary-values", null, values, [])]), TestContext.Current.CancellationToken);
    }

    [Given(@"^le contrat de l'éditeur exige « ([^»]+) » et limite « ([^»]+) » à « ([^»]+) »$")]
    public void TheContractOfTheEditor(string requiredPath, string limitedPath, string allowed)
    {
        contract.Require(requiredPath);
        contract.Limit(limitedPath, allowed.Split(", "));
    }

    [When(@"^Claire saisit « ([^»]+) » dans « ([^»]+) » de l'éditeur$")]
    public async Task ClaireTypes(string value, string path) =>
        findings = await validate.HandleAsync(new ValidateEditedValueQuery(Pastry, Payments, PriceAtMinimum, new ValueEdit(path, value)), TestContext.Current.CancellationToken);

    [When(@"^Claire vide « ([^»]+) » dans l'éditeur$")]
    public async Task ClaireEmpties(string path) =>
        findings = await validate.HandleAsync(new ValidateEditedValueQuery(Pastry, Payments, PriceAtMinimum, new ValueEdit(path, "")), TestContext.Current.CancellationToken);

    [Then(@"^l'éditeur dit la saisie conforme au contrat$")]
    public void TheEditorSaysItConforms()
    {
        Assert.NotNull(findings);
        Assert.True(findings.Conforms(), "conforms: " + findings);
    }

    [Then(@"^Claire accepte « ([^»]+) » corrigé avec « ([^»]+) » à « ([^»]+) »$")]
    public async Task ClaireAcceptsTheCorrectedExample(string example, string path, string value)
    {
        await correctItem.HandleAsync(new CorrectItemCommand(Pastry, Payments, PriceAtMinimum, Claire, new Correction(path, value)),
            TestContext.Current.CancellationToken);
        await acceptItem.HandleAsync(new AcceptItemCommand(Pastry, Payments, PriceAtMinimum, Claire), TestContext.Current.CancellationToken);

        var item = await Item();
        Assert.Equal(Decision.Accepted, item.Decision);
        Assert.True(item.Values.Contains(new ValueProvenance(path, value, "reviewer")), "values: " + string.Join(", ", item.Values));
        // The correction teaches the team memory (E4.2).
        Assert.Equal([MemoryEntry.Confirmed(LearnedValue.Corrected(path, value) ?? throw new InvalidOperationException(), Pastry.Value)],
            memory.Memory(Payments).Entries);
        Assert.Equal([Claire.Name], memory.Authors());
    }

    [Then(@"^l'éditeur refuse la saisie : hors de l'enum « ([^»]+) »$")]
    public void TheEditorRefusesOutOfEnum(string allowed)
    {
        Assert.NotNull(findings);
        Assert.Equal([new ConformanceFinding(ConformanceReason.OutOfEnum, allowed)], findings.Findings);
    }

    [Then(@"^l'éditeur refuse la saisie : champ obligatoire$")]
    public void TheEditorRefusesARequiredField()
    {
        Assert.NotNull(findings);
        Assert.Equal([new ConformanceFinding(ConformanceReason.RequiredField, "")], findings.Findings);
    }

    [Then(@"^la correction de « ([^»]+) » à « ([^»]+) » est refusée hors contrat : « ([^»]+) » reste en attente sans décision au journal$")]
    public async Task TheCorrectionIsRefusedOutOfContract(string path, string value, string example)
    {
        var refused = await Assert.ThrowsAsync<CorrectedValueOutOfContractException>(() =>
            correctItem.HandleAsync(new CorrectItemCommand(Pastry, Payments, PriceAtMinimum, Claire, new Correction(path, value)),
                TestContext.Current.CancellationToken));
        Assert.Equal(path, refused.Path);
        Assert.Equal(findings, refused.Findings);
        Assert.Equal(Decision.Pending, (await Item()).Decision);
        Assert.DoesNotContain((await Item()).Values, traced => traced.Origin() == "reviewer");
        Assert.Empty((await listDecisions.HandleAsync(ListDecisionsQuery.On(Payments, Pastry), TestContext.Current.CancellationToken)).Entries);
        // A refused correction teaches nothing.
        Assert.Empty(memory.Memory(Payments).Entries);
        Assert.Equal(PriceAtMinimum.ItemName.Value, example);
        // The example keeps its value.
        Assert.DoesNotContain(LineExamples.Line(PriceAtMinimum, path, value),
            (await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Pastry, Payments), TestContext.Current.CancellationToken)).Files[0].Content, StringComparison.Ordinal);
    }

    private async Task<ProposalReviewViewModel.Item> Item() =>
        (await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Pastry, Payments), TestContext.Current.CancellationToken)).Items.First(item => item.Key == PriceAtMinimum);
}
