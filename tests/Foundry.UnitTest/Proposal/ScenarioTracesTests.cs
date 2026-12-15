using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The rules of the Gherkin coverage the acceptance scenario does not pin down (E1.3, E1.13, E5.2): a scenario whose
/// only example is rejected is read but no longer traced, two rows of one scenario count once, a linked scenario that
/// gives no example is read, a note of another reason counts no scenario; a proposal whose producer gave no contract
/// tells none.
/// </summary>
public sealed class ScenarioTracesTests
{
    private static readonly ProposalId Proposal = new("proposal-scenario-traces");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly OperationKey Order = new("POST /orders");

    private readonly InMemoryProposalRepository proposals = new();

    private static ReviewItemDraft ScenarioItem(string name, string scenario) =>
        new(Order, name, "gherkin", null, [], [], new ScenarioDraft("orders.feature#" + scenario, "tag"));
}
