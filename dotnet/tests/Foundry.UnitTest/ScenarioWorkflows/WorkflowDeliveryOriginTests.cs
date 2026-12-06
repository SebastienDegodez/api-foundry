using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The pull request text of a workflow names what it is really built from (E3.3): a Gherkin scenario, a resource lifecycle
/// or correlated traffic. Port of WorkflowDeliveryOriginTest.java.
/// </summary>
public sealed class WorkflowDeliveryOriginTests
{
    private static readonly string[] BuiltFrom = ["gherkin", "state-transitions", "traffic"];

    [Fact]
    public void ThePullRequestTextNamesWhatTheWorkflowIsBuiltFrom() =>
        Assert.Equal(
            ["a Gherkin scenario", "a resource lifecycle", "correlated traffic"],
            BuiltFrom.Select(WorkflowDelivery.Origin).ToList());

    [Fact]
    public void ThePullRequestTextOfAWorkflowNamesItsOriginThenItsFile()
    {
        WorkflowDelivery delivery = new(new Foundry.Application.Shared.Design.ScenarioWorkflows.ScenarioWorkflowView("Payer une commande", "Payer une commande",
                "commande.feature", "payer-une-commande", true, "workflows/payer-une-commande.arazzo.yaml", [], "arazzo: 1.0.1",
                "traffic"),
            new ContractDocument("order-api.yaml", "openapi: 3.0.3"));

        Assert.Equal(new PullRequestText("workflows/payer-une-commande.arazzo.yaml",
                "Arazzo workflow built from correlated traffic: workflows/payer-une-commande.arazzo.yaml"),
            delivery.Candidate().Content.Description);
    }
}
