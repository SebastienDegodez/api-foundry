// Bindings of example-editor.feature, from scripts/migration/steps2reqnroll.py on ExampleEditorSteps.java: the editor asks
// the query ValidateEditedValue at each keystroke, as the Review screen does (E5.5), and a correction goes through
// CorrectItem; the contract's schema is the one the steps state (ContractRules), the examples are line-based files
// (LineExamples). The two steps that read the team memory (the double RecordedMemoryJournal of team memory) or the decision
// journal (ListDecisions, EP-013-S03 #286) wait for those stories: they stay pending, and S1 and S2 are listed in
// PendingScenarios.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

namespace Foundry.UnitTest.ProposalReview;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ExampleEditorSteps
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Pastry = new("api-pastry-2.0-editor");
    private static readonly ReviewItemKey PriceAtMinimum = new(new OperationKey("PATCH /pastries/{name}"), new ItemName("Price at minimum"));

    private readonly InMemoryProposalRepository proposals = new();
    private readonly ContractRules contract = new();
    private readonly ValidateEditedValueUseCase validate;

    private ConformanceFindings? findings;

    public ExampleEditorSteps()
    {
        validate = new ValidateEditedValueUseCase(proposals, contract);
    }

    [Given(@"^l'éditeur ouvre « ([^»]+) » de « ([^»]+) », en attente, avec « ([^»]+) » à « ([^»]+) », « ([^»]+) » à « ([^»]+) » et « ([^»]+) » à « ([^»]+) »$")]
    public void TheEditorOpens(string example, string api, string firstPath, string firstValue, string secondPath, string secondValue,
        string thirdPath, string thirdValue)
    {
        Assert.Equal(PriceAtMinimum.ItemName.Value, example);
        ValueList<ValueDraft> values = [new ValueDraft(firstPath, firstValue, "technique"),
            new ValueDraft(secondPath, secondValue, "contract"), new ValueDraft(thirdPath, thirdValue, "dictionary")];
        var lines = string.Join("\n", values.Select(value => LineExamples.Line(PriceAtMinimum, value.Path, value.Value)));
        var name = api[..api.LastIndexOf(' ')];
        var version = api[(api.LastIndexOf(' ') + 1)..];
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Pastry.Value, Payments, name, version,
            Pastry.Value, [new SubmittedFile("examples/" + Pastry.Value + ".examples.yaml", lines)],
            [new ReviewItemDraft(PriceAtMinimum.Operation, example, "boundary-values", null, values, [])]));
    }

    [Given(@"^le contrat de l'éditeur exige « ([^»]+) » et limite « ([^»]+) » à « ([^»]+) »$")]
    public void TheContractOfTheEditor(string requiredPath, string limitedPath, string allowed)
    {
        contract.Require(requiredPath);
        contract.Limit(limitedPath, allowed.Split(", "));
    }

    [When(@"^Claire saisit « ([^»]+) » dans « ([^»]+) » de l'éditeur$")]
    public void ClaireTypes(string value, string path) =>
        findings = validate.Handle(new ValidateEditedValueQuery(Pastry, Payments, PriceAtMinimum, new ValueEdit(path, value)));

    [When(@"^Claire vide « ([^»]+) » dans l'éditeur$")]
    public void ClaireEmpties(string path) =>
        findings = validate.Handle(new ValidateEditedValueQuery(Pastry, Payments, PriceAtMinimum, new ValueEdit(path, "")));

    [Then(@"^l'éditeur dit la saisie conforme au contrat$")]
    public void TheEditorSaysItConforms()
    {
        Assert.NotNull(findings);
        Assert.True(findings.Conforms(), "conforms: " + findings);
    }

    // Asserts what the correction teaches the team memory (RecordedMemoryJournal, team memory story, not ported yet).
    [Then(@"^Claire accepte « ([^»]+) » corrigé avec « ([^»]+) » à « ([^»]+) »$")]
    public void ClaireAcceptsTheCorrectedExample(string example, string path, string value) => throw new PendingStepException();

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

    // Reads the decision journal (ListDecisions, EP-013-S03 #286) and the team memory (RecordedMemoryJournal): not ported yet.
    [Then(@"^la correction de « ([^»]+) » à « ([^»]+) » est refusée hors contrat : « ([^»]+) » reste en attente sans décision au journal$")]
    public void TheCorrectionIsRefusedOutOfContract(string path, string value, string example) => throw new PendingStepException();
}
