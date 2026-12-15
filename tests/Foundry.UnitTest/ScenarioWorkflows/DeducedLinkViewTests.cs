using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Workflows = Foundry.Application.Design.Published.PublishedScenarioWorkflows;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>The view of a deduced link (E3.4): the producer's success code from the contract, empty where the contract or the link tells nothing.</summary>
public sealed class DeducedLinkViewTests
{
    private static readonly OperationKey Producer = new("POST /orders");

    private readonly WorkflowContract contract;

    public DeducedLinkViewTests()
    {
        var orderApi = new OrderApiWorkflowContract();
        orderApi.Operation("POST /orders", "createOrder", 201, ["commande-creee"], string.Empty);
        contract = orderApi.Contract();
    }

    private static DeducedLink Deduced(OperationKey producer, LinkTarget target) =>
        new(new ProducerLink(producer, new TracedLink(new ContractLink(target, [new LinkParameter("orderId", "$response.body#/id")]), LinkSource.Location)), 3);

    [Fact]
    public void ALinkOfAKnownProducerShowsItsSuccessCodeItsTargetAndItsParameters()
    {
        var view = WorkflowViews.Deduced(Deduced(Producer, new LinkTarget("getOrder", new OperationKey("GET /orders/{orderId}"))), contract);

        Assert.Equal(new Workflows.DeducedLinkView("POST /orders", "201", "GET /orders/{orderId}", "getOrder", [new Workflows.LinkParameterView("orderId", "$response.body#/id")], 3), view);
    }

    [Fact]
    public void AProducerTheContractDoesNotHoldShowsNoSuccessCode() =>
        Assert.Equal(string.Empty, WorkflowViews.Deduced(Deduced(new OperationKey("DELETE /orders"), new LinkTarget("getOrder", new OperationKey("GET /orders/{orderId}"))), contract).Status);

    [Fact]
    public void ATargetWithoutOperationOrIdentifierShowsNoneOfThem()
    {
        var view = WorkflowViews.Deduced(Deduced(Producer, new LinkTarget(null, null)), contract);

        Assert.Equal((string.Empty, string.Empty), (view.Target, view.TargetId));
    }
}
