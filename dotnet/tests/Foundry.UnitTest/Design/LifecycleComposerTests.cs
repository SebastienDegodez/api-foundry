using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.Design.LifecycleContracts;

namespace Foundry.UnitTest.Design;

/// <summary>
/// One workflow per path of each lifecycle (E3.5, E3.4): its steps grounded as the steps of a scenario, its id, title and
/// reference, and what the bounds left. Port of LifecycleComposerTest.java.
/// </summary>
public sealed class LifecycleComposerTests
{
    private static readonly Dictionary<string, string> NoParameters = [];

    [Fact]
    public void APathGivesAGroundedWorkflowCheckingEachStateItLeadsTo()
    {
        var contract = Linked(Orders());

        var composed = LifecycleComposer.Compose(StateTransitionsV1.Lifecycles(contract), contract, []);

        var workflow = composed.Workflows[0];
        Assert.Single(composed.Workflows);
        Assert.True(workflow.Built());
        Assert.Equal("status-pending-paid-shipped", workflow.Heading.Id.Value);
        Assert.Equal("status: PENDING → PAID → SHIPPED", workflow.Heading.Title.Name);
        Assert.Equal("state-transitions#status-pending-paid-shipped", workflow.Heading.Title.Reference.Text());
        var steps = Grounded(workflow);
        Assert.Equal(["createOrder", "payOrder", "shipOrder"], steps.Select(step => step.Call.Id.Value));
        Assert.Equal(["$statusCode == 200", "$response.body#/status == 'PAID'"], steps[1].Wiring.Criteria.Conditions());
        Assert.Equal([1, 2, 3], workflow.Steps.Steps.Select(step => step.Heading.Position));
        Assert.Equal(["PENDING", "PENDING → PAID", "PAID → SHIPPED"], workflow.Steps.Steps.Select(step => step.Heading.Text));
        Assert.Empty(composed.Omissions.Omissions);
    }

    [Fact]
    public void ATakenIdGetsARankAndAStepThatCannotBeGroundedLeavesTheWorkflowUnbuilt()
    {
        var contract = Contract(
            Operation(
                "POST /orders",
                "createOrder",
                [Status],
                [Example("creee", NoParameters, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })],
                Link("payOrder", "orderId", "$response.body#/id")),
            Operation(
                "POST /orders/{orderId}/payments",
                "payOrder",
                [Status],
                [Example("payee", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "PAID" })]));
        var linked = Linked(contract);
        var lifecycles = StateTransitionsV1.Lifecycles(linked);
        var unlinked = Linked(
            Contract(
                Operation(
                    "POST /orders",
                    "createOrder",
                    [Status],
                    [Example("creee", NoParameters, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })]),
                Operation(
                    "POST /orders/{orderId}/payments",
                    "payOrder",
                    [Status],
                    [Example("payee", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "PAID" })])));

        var workflow = LifecycleComposer.Compose(lifecycles, unlinked, ["status-pending-paid"]).Workflows[0];

        Assert.Equal("status-pending-paid-2", workflow.Heading.Id.Value);
        Assert.False(workflow.Built());
    }

    [Fact]
    public void EachLifecycleStoppedOnABoundCountsOnePath()
    {
        var operations = Enumerable.Range(0, 22)
            .Select(index => index == 0
                ? Operation(
                    "POST /orders",
                    "createOrder",
                    [new EnumeratedField("status", States())],
                    [Example("creee", NoParameters, new Dictionary<string, string> { ["/id"] = "ORD-1", ["/status"] = "PENDING" })],
                    Enumerable.Range(1, 21).Select(target => Link("o" + target, "orderId", "$response.body#/id")).ToArray())
                : Operation(
                    "POST /orders/{orderId}/o" + index,
                    "o" + index,
                    [new EnumeratedField("status", States())],
                    [Example("e", new Dictionary<string, string> { ["orderId"] = "ORD-1" }, new Dictionary<string, string> { ["/status"] = "S" + index })]))
            .ToArray();
        var contract = Linked(Contract(operations));

        var composed = LifecycleComposer.Compose(StateTransitionsV1.Lifecycles(contract), contract, []);

        Assert.Equal(PathSearch.MostPaths, composed.Workflows.Count);
        Assert.Equal([new WorkflowOmission("path", 1)], composed.Omissions.Omissions);
    }

    [Fact]
    public void WorkflowIdsAreAsciiBoundedAndUnique()
    {
        var ids = new WorkflowIds(["status-a"], "lifecycle");

        Assert.Equal("status-a-2", ids.Next("status-A").Value);
        Assert.Equal("status-a-3", ids.Next("status A").Value);
        Assert.Equal("lifecycle", ids.Next("日本").Value);
        Assert.Equal(new string('x', WorkflowIds.LongestId), ids.Next(new string('x', 70)).Value);
        Assert.Equal(new string('a', 63), ids.Next(new string('a', 63) + " c").Value);
        Assert.Equal("order_state-open", ids.Next("-order_state--OPEN-").Value);
    }

    private static ValueList<string> States() => ["PENDING", .. Enumerable.Range(1, 21).Select(index => "S" + index)];

    private static List<GroundedStep> Grounded(ScenarioWorkflow workflow) =>
        workflow.Steps.Steps.Select(step => step.Verdict).OfType<GroundedStep>().ToList();
}
