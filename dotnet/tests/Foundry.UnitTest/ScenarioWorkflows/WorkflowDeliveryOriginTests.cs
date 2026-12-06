using Foundry.Application.Proposal;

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
}
