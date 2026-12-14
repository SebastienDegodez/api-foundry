using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.ScenarioWorkflows;

namespace Foundry.UnitTest.TrafficWorkflows;

/// <summary>
/// The edges of the workflows from traffic that the scenarios leave open: a header the response carries, a failed call, a
/// call nothing correlates, the header's name refused, a download no preview gave, a request and a response that carry
/// different values, the contract of another team (§11 Isolation). The contract and the doubles are those of
/// traffic-workflows.feature.
/// </summary>
public sealed class TrafficWorkflowEdgesTests
{
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly ContractDocument Contract = new("order-api-1.3.yaml", "openapi: 3.0.3");

    private readonly CorrelatedTraffic traffic = new();
    private readonly CorrectionSources sources = new();
    private readonly TrafficWorkflowComposition composition;

    public TrafficWorkflowEdgesTests()
    {
        var reader = new InMemoryContractReader();
        reader.Prepare(Contract.Name, ContractMother.RestContract("Order API 1.3", [new OperationKey("POST /orders")]));
        var orderApi = new OrderApiWorkflowContract();
        orderApi.Operation("POST /orders", "createOrder", 201, ["commande-creee"], "getOrder orderId=$response.body#/id");
        orderApi.Operation("GET /orders/{orderId}", "getOrder", 200, ["commande-relue"], string.Empty);
        composition = new TrafficWorkflowComposition(new TrafficWorkflowsOfDesign(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), reader),
            new PreparedWorkflowContracts(orderApi.Contract),
            new FlatWorkflowDocuments(),
            TeamInputs.Of(Team, new ClaireLinks(Team), new Foundry.UnitTest.TeamSpace.InMemoryTeamFolder(), traffic)));
    }

    [Fact]
    public async Task AHeaderTheResponseCarriesCorrelatesAndAFailedCallIsNoStep()
    {
        Export(
            Call("GET", "/orders/A", 500, "http.request.header.x-correlation-id", "j-1"),
            Call("POST", "/orders", 201, "http.response.header.x-correlation-id", "j-1"),
            Call("GET", "/orders/A", 200, "http.response.header.x-correlation-id", "j-1"));

        var workflow = (await BuildAsync(new CorrelationView("", false))).Workflows[0];

        Assert.Equal(["POST /orders", "GET /orders/{orderId}"], workflow.Workflow.Steps.Select(step => step.Operation));
        Assert.Equal("x-correlation-id", workflow.Journey.Correlation);
    }

    [Fact]
    public async Task TheHeaderOfTheRequestCorrelatesBeforeTheOneOfItsResponse()
    {
        Export(
            Call("POST", "/orders", 201, new() { ["http.request.header.x-correlation-id"] = "j-1", ["http.response.header.x-correlation-id"] = "j-2" }),
            Call("GET", "/orders/A", 200, new() { ["http.request.header.x-correlation-id"] = "j-1" }));

        var workflows = await BuildAsync(new CorrelationView("", false));

        Assert.Equal(["POST /orders", "GET /orders/{orderId}"], workflows.Workflows.Single().Workflow.Steps.Select(step => step.Operation));
        Assert.Empty(workflows.Unread);
    }

    [Fact]
    public async Task AWorkflowFromTrafficCitesNoFeature()
    {
        Export(
            Call("POST", "/orders", 201, "http.request.header.x-correlation-id", "j-1"),
            Call("GET", "/orders/A", 200, "http.request.header.x-correlation-id", "j-1"));

        Assert.Equal(string.Empty, (await BuildAsync(new CorrelationView("", false))).Workflows.Single().Workflow.Feature);
    }

    [Fact]
    public async Task TheWorkflowsOfTheTrafficOfAContractAnotherTeamOwnsAreRefused()
    {
        var orderApi = ApiIdentity.Of("Order API", "1.3");
        sources.ImportApi(orderApi, Contract.Name, Contract.Content, new ContractOutline(orderApi, new OutlineBody(
            new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        sources.ImportFrom(orderApi, new RepositoryName(Forge.GitHub, "orders/order-api"));
        sources.Bind(new TeamSpaceId("orders-team"), new RepositoryScope(Forge.GitHub, "orders/*"));
        Export(
            Call("POST", "/orders", 201, "http.request.header.x-correlation-id", "j-1"),
            Call("GET", "/orders/A", 200, "http.request.header.x-correlation-id", "j-1"));

        var refusal = await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(async () => await BuildAsync(new CorrelationView("", false)));
        Assert.Equal(orderApi, refusal.Api);
    }

    [Fact]
    public async Task TheCallsNothingCorrelatesAreCountedAndAnInvalidHeaderIsRefused()
    {
        Export(
            Call("POST", "/orders", 201, "http.request.header.x-other", "j-1"),
            Call("GET", "/orders/A", 200, "http.request.header.x-other", "j-1"));

        Assert.Equal([new Application.Shared.Design.ScenarioWorkflows.UnreadView("uncorrelated", 2)], (await BuildAsync(new CorrelationView("", false))).Unread);
        await Assert.ThrowsAsync<CorrelationHeaderInvalidException>(async () => await BuildAsync(new CorrelationView("x correlation", true)));
    }

    [Fact]
    public async Task ADownloadOfAWorkflowNoPreviewGaveIsOutdated()
    {
        var download = new DownloadTrafficWorkflowUseCase(composition, new ScriptedDeliveryChecks());

        var outdated = await Assert.ThrowsAsync<ScenarioWorkflowOutdatedException>(async () => await download.DownloadAsync(
            new DownloadTrafficWorkflowQuery(Team, Contract, new CorrelationView("", true), "traffic-createorder", new string('0', 64)), TestContext.Current.CancellationToken));
        Assert.Equal("traffic-createorder", outdated.WorkflowId);
    }

    [Fact]
    public async Task ADownloadOfAPreviewedWorkflowTheChecksBlockIsRefused()
    {
        Export(
            Call("POST", "/orders", 201, "http.request.header.x-correlation-id", "j-1"),
            Call("GET", "/orders/A", 200, "http.request.header.x-correlation-id", "j-1"));
        var correlation = new CorrelationView("x-correlation-id", true);
        var workflow = (await BuildAsync(correlation)).Workflows[0].Workflow;
        var checks = new ScriptedDeliveryChecks();
        checks.Finds(DeliveryCheck.ArazzoValid, new CheckFinding(FindingReason.SchemaViolation, workflow.File, "steps"));

        var blocked = await Assert.ThrowsAsync<DeliveryBlockedException>(async () => await new DownloadTrafficWorkflowUseCase(composition, checks).DownloadAsync(
            new DownloadTrafficWorkflowQuery(Team, Contract, correlation, workflow.WorkflowId, ContentDigest.Of(workflow.Document).Value), TestContext.Current.CancellationToken));
        Assert.Equal([DeliveryCheck.ArazzoValid], blocked.Failed().Select(result => result.Check));
    }

    private async Task<Application.Shared.Design.TrafficWorkflows> BuildAsync(CorrelationView correlation) =>
        await composition.TrafficAsync(Team, Contract, correlation, TestContext.Current.CancellationToken);

    private void Export(params Span[] spans) =>
        traffic.Append(Team, new ReceivedTraffic(DateTimeOffset.Parse("2026-12-04T09:00:00Z", CultureInfo.InvariantCulture), new Spans(spans).Receive(BodyAttributes.Standard())));

    private static Span Call(string method, string path, int status, string header, string value) =>
        Call(method, path, status, new Dictionary<string, string> { [header] = value });

    private static Span Call(string method, string path, int status, Dictionary<string, string> headers)
    {
        var attributes = new Dictionary<string, string>(headers)
        {
            ["http.request.method"] = method,
            ["url.path"] = path,
            ["http.response.status_code"] = status.ToString(CultureInfo.InvariantCulture),
            ["http.response.body.content"] = """{"id":"A"}""",
            [SpanAttributes.Trace] = $"{path.Length + status:x32}",
        };
        return new(SpanKind.Server, new SpanAttributes(attributes));
    }
}
