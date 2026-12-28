using Foundry.UnitTest.Authorization;
// Bindings of coverage.feature: the producer's submission is the given (the published records of SubmitProposal), then the
// queries the entry point chains when Claire opens the coverage, as the CLI does: RetrieveSourceContract, the contract's
// operations, ReportOperationCoverage, ReportScenarioTraces. The contract is read by Test design's InspectContract at the
// entry point; here the steps give its operations. Scenario names start with their number (S1_…S4_).
using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

namespace Foundry.UnitTest.Coverage;

[Binding]
public sealed class CoverageSteps
{
    private const string Nominal = "nominal";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Proposal = new("coverage-1");
    private static readonly SubmittedFile Contract = new("payments.yaml", "openapi: 3.0.3");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly List<OperationKey> operations = [];
    private readonly List<ReviewItemDraft> items = [];
    private readonly List<ProposalNoteDraft> notes = [];
    private bool submitted;
    private SourceContract? contract;
    private OperationCoverageReportViewModel? coverage;
    private ScenarioTraceReportViewModel? scenarios;

    // S1_Chaque technique affiche les opérations couvertes sur le total
    [Given(@"^une proposition sur un contrat de (\d+) opérations, avec son contrat$")]
    public void AProposalOnAContractOf(int count)
    {
        operations.AddRange(Enumerable.Range(1, count).Select(index => new OperationKey("GET /resources/" + index)));
        items.AddRange(operations.Select(operation => new ReviewItemDraft(operation, Nominal, Nominal)));
    }

    [Given(@"^des exemples « ([^»]+) » pour (\d+) opérations et « ([^»]+) » pour (\d+) opérations$")]
    public void ExamplesForOperations(string first, int firstCount, string second, int secondCount)
    {
        ExamplesOf(first, firstCount);
        ExamplesOf(second, secondCount);
    }

    // S2_Un exemple rejeté ne couvre plus son opération
    [Given(@"^Claire rejette l'exemple « ([^»]+) » de l'opération (\d+)$")]
    public async Task ClaireRejectsTheExampleOf(string technique, int rank)
    {
        await Submit();
        await new RejectItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock()).HandleAsync(
            new RejectItemCommand(Proposal, Payments, new ReviewItemKey(operations[rank - 1], new ItemName(technique)),
                new Reviewer("Claire"), new DecisionReason("doublon")), TestContext.Current.CancellationToken);
    }

    // S3_Une opération sans exemple d'erreur est signalée sans cas d'erreur
    [Given(@"^une proposition sur « ([^»]+) » dont « ([^»]+) » n'a qu'un exemple nominal$")]
    public void AProposalWhoseOperationHasOnlyANominal(string api, string operation)
    {
        var key = new OperationKey(operation);
        operations.Add(key);
        items.Add(new ReviewItemDraft(key, Nominal, Nominal));
    }

    [Given(@"^« ([^»]+) » a un exemple nominal et un exemple « ([^»]+) »$")]
    public void AnOperationWithANominalAndAnError(string operation, string technique)
    {
        var key = new OperationKey(operation);
        operations.Add(key);
        items.Add(new ReviewItemDraft(key, Nominal, Nominal));
        items.Add(new ReviewItemDraft(key, technique, technique));
    }

    // S4_La couverture Gherkin affiche les scénarios reliés sur le total
    [Given(@"^une proposition issue de (\d+) scénarios dont (\d+) reliés à une opération du contrat$")]
    public void AProposalFromScenarios(int count, int linked)
    {
        var order = new OperationKey("POST /orders");
        operations.Add(order);
        items.AddRange(Enumerable.Range(1, linked).Select(rank => new ReviewItemDraft(order, "scenario-" + rank, "gherkin",
            null, [], [], new ScenarioDraft(Reference(rank), "tag"))));
        notes.AddRange(Enumerable.Range(linked + 1, count - linked)
            .Select(rank => new ProposalNoteDraft("UncoveredScenario", [Reference(rank)])));
    }

    [When("Claire ouvre la couverture")]
    public async Task ClaireOpensTheCoverage()
    {
        await Submit();
        contract = await new RetrieveSourceContractUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveSourceContractQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        coverage = await new ReportOperationCoverageUseCase(proposals, Contributor.OfTheTeam)
            .HandleAsync(new ReportOperationCoverageQuery(Proposal, Payments, [.. operations]), TestContext.Current.CancellationToken);
        scenarios = await new ReportScenarioTracesUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new ReportScenarioTracesQuery(Proposal, Payments), TestContext.Current.CancellationToken);
    }

    [Then(@"^la couverture de « ([^»]+) » affiche (\d+) opérations sur (\d+)$")]
    public void TheCoverageOfTheTechniqueReads(string technique, int covered, int total)
    {
        Assert.NotNull(coverage);
        Assert.NotNull(contract);
        Assert.Equal(Contract.Content, contract.Content.Value);
        Assert.Equal(covered, coverage.CoveredBy(new TechniqueCode(technique)));
        Assert.Equal(total, coverage.OperationCount());
    }

    [Then(@"^l'opération « ([^»]+) » est signalée sans cas d'erreur$")]
    public void TheOperationIsFlaggedWithoutErrorCase(string operation) => Assert.False(CoverageOf(operation).HasError(), operation + " sans cas d'erreur");

    [Then(@"^l'opération « ([^»]+) » n'est pas signalée$")]
    public void TheOperationIsNotFlagged(string operation) => Assert.True(CoverageOf(operation).HasError(), operation + " a un cas d'erreur");

    [Then(@"^la couverture Gherkin affiche (\d+) sur (\d+)$")]
    public void TheGherkinCoverageReads(int traced, int total)
    {
        Assert.NotNull(scenarios);
        Assert.Equal(traced, scenarios.Traced);
        Assert.Equal(total, scenarios.Scenarios);
    }

    private void ExamplesOf(string technique, int count) =>
        items.AddRange(operations.Take(count).Select(operation => new ReviewItemDraft(operation, technique, technique)));

    private async Task Submit()
    {
        if (submitted)
        {
            return;
        }

        submitted = true;
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Proposal, Payments, "Payment API", "2.1",
            "payment-api-2.1", [], [.. items], [], [], [.. notes], Contract), TestContext.Current.CancellationToken);
    }

    private OperationCoverage CoverageOf(string operation)
    {
        Assert.NotNull(coverage);
        return coverage.Operations.First(line => line.Operation.Value == operation);
    }

    private static string Reference(int rank) => "features/payments.feature#scenario-" + rank;
}
