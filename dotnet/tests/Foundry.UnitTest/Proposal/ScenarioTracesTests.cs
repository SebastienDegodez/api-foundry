using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// Port of ScenarioTracesTest.java, the rules of the Gherkin coverage the acceptance scenario does not pin down
/// (E1.3, E1.13, E5.2): a scenario whose only example is rejected is read but no longer traced, two rows of one scenario
/// count once, a linked scenario that gives no example is read, a note of another reason counts no scenario; a proposal
/// whose producer gave no contract tells none.
/// </summary>
public sealed class ScenarioTracesTests
{
    private static readonly ProposalId Proposal = new("proposal-scenario-traces");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly OperationKey Order = new("POST /orders");

    private readonly InMemoryProposalRepository proposals = new();

    [Fact]
    public void ARejectedScenarioIsReadButNoLongerTracedAndTwoRowsOfOneScenarioCountOnce()
    {
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Proposal.Value, Payments, "Pastry Orders", "1.0", "pastry-orders-1.0", [],
            [ScenarioItem("commander-1", "commander"), ScenarioItem("commander-2", "commander"), ScenarioItem("annuler", "annuler"),
                new ReviewItemDraft(Order, "nominal", "nominal")],
            [], [],
            [new ProposalNoteDraft("UncoveredScenario", ["orders.feature#suivre"]),
                new ProposalNoteDraft("ScenarioWithoutExample", ["orders.feature#rembourser"]),
                new ProposalNoteDraft("UnusedDictionary", ["vat-numbers.yaml", "vatNumber"])],
            null));
        new RejectItemUseCase(proposals, proposals, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .Handle(new RejectItemCommand(Proposal, Payments, new ReviewItemKey(Order, new ItemName("annuler")),
                new Reviewer("Claire"), new DecisionReason("doublon")));

        var report = new ReportScenarioTracesUseCase(proposals).Handle(new ReportScenarioTracesQuery(Proposal, Payments));

        Assert.Equal(new ScenarioTraceReportViewModel(1, 4), report);
        Assert.Null(new RetrieveSourceContractUseCase(proposals).Handle(new RetrieveSourceContractQuery(Proposal, Payments)));
    }

    private static ReviewItemDraft ScenarioItem(string name, string scenario) =>
        new(Order, name, "gherkin", null, [], [], new ScenarioDraft("orders.feature#" + scenario, "tag"));
}
