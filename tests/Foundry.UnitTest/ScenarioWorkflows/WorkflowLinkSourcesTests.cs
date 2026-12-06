using Foundry.UnitTest.ContractCorrection;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Workflows = Foundry.Application.Shared.Design.ScenarioWorkflows;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Which exchanges and which declared links reach the composition (E3.4): the success responses of the team space's own
/// traffic that carry a <c>Location</c>, the first thousand read; the links the team declares between two operations of the
/// contract. Port of WorkflowLinkSourcesTest.java.
/// </summary>
public sealed class WorkflowLinkSourcesTests
{
    private const string ContractFile = "order-api-1.3.yaml";
    private const string Created = "{\"id\":\"ORD-104233\",\"status\":\"CREATED\"}";
    private const string Location = "http.response.header.location";
    private const string Feature = "features/order-flow.feature";
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ContractDocument Contract = new(ContractFile, "openapi: 3.0.3");

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly ClaireFeatures features = new();
    private readonly ClaireMappings mappings = new(PaymentsTeam);
    private readonly OrderApiWorkflowContract orderApi = new();
    private readonly ClaireLinks links = new(PaymentsTeam);
    private readonly PaymentsTraffic traffic = new();
    private readonly ComposeScenarioWorkflowsUseCase compose;

    public WorkflowLinkSourcesTests()
    {
        compose = new ComposeScenarioWorkflowsUseCase(
            new ApiChangeRights(new ApiOwnership(sources, new IdentifyRepositoryOwnerUseCase(sources)), contractReader),
            features,
            new RetrieveGherkinMappingsUseCase(mappings),
            new PreparedWorkflowContracts(orderApi.Contract),
            new FlatWorkflowDocuments(),
            new RetrieveTeamLinksUseCase(links),
            new ListObservedExchangesUseCase(traffic, traffic, traffic),
            new RetrieveDisabledAlgorithmsUseCase(new InMemoryTeamFolder()));
        ClaireReadsTheCreatedOrder();
    }

    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(299)]
    public void ASuccessResponseThatCarriesALocationChainsTheNextStep(int status)
    {
        traffic.Answered(PaymentsTeam, "POST /orders", status, 1, new Dictionary<string, string> { [Location] = "/orders/ORD-104233" }, Created);

        Assert.Equal(["POST /orders GET /orders/{orderId} 1"], Deduced(Composed()));
    }

    [Theory]
    [InlineData(199)]
    [InlineData(300)]
    [InlineData(404)]
    public void AnotherResponseOrOneWithoutLocationChainsNothing(int status)
    {
        traffic.Answered(PaymentsTeam, "POST /orders", status, 1, new Dictionary<string, string> { [Location] = "/orders/ORD-104233" }, Created);
        traffic.Answered(PaymentsTeam, "POST /orders", 201, 1, new Dictionary<string, string>(), Created);
        traffic.Answered(new TeamSpaceId("orders-team"), "POST /orders", 201, 1, new Dictionary<string, string> { [Location] = "/orders/ORD-104233" }, Created);

        Assert.Equal([], Deduced(Composed()));
        Assert.Equal("UnchainedParameter", Composed().Workflows[0].Steps[1].Flag);
    }

    [Fact]
    public void OnlyTheMostRecentThousandLocationsAreReadWhateverCameBefore()
    {
        traffic.Answered(PaymentsTeam, "POST /orders", 404, 1000, new Dictionary<string, string> { [Location] = "/orders/ORD-104233" }, Created);
        traffic.Creations(PaymentsTeam, "POST /orders", 18, "/orders/ORD-104233", Created);

        Assert.Equal(["POST /orders GET /orders/{orderId} 18"], Deduced(Composed()));

        traffic.Creations(PaymentsTeam, "POST /orders", 1000, "/orders/ORD-104233", "{\"ref\":\"ORD-104233\"}");

        Assert.Equal(
            ["POST /orders GET /orders/{orderId} 1000 $response.body#/ref"],
            Composed().DeducedLinks.Select(link => link.Operation + " " + link.Target + " " + link.Calls + " " + link.Parameters[0].Expression).ToList());
    }

    [Fact]
    public void ADeclaredLinkChainsOnlyBetweenTwoOperationsOfTheContract()
    {
        links.Link("POST /payments", "GET /orders/{orderId}", "orderId", "$response.body#/id");
        links.Link("POST /orders", "GET /orders/{id}", "orderId", "$response.body#/id");

        Assert.Equal("UnchainedParameter", Composed().Workflows[0].Steps[1].Flag);

        links.Link("POST /orders", "GET /orders/{orderId}", "orderId", "$response.body#/id");

        Assert.Equal("dictionary", Composed().Workflows[0].Steps[1].Inputs[0].Origin);
    }

    [Fact]
    public void ADeducedLinkThatNoBuiltWorkflowChainsIsNotShown()
    {
        traffic.Creations(PaymentsTeam, "POST /orders", 3, "/carts/C-1", "{\"cart\":\"C-1\"}");
        traffic.Creations(PaymentsTeam, "POST /orders", 2, "/orders/ORD-104233", Created);

        var workflows = Composed();

        Assert.Equal(["POST /orders GET /orders/{orderId} 2"], Deduced(workflows));
        Assert.Equal(
            ["201 getOrder orderId=$response.body#/id"],
            workflows.DeducedLinks.Select(link => link.Status + " " + link.TargetId + " " + link.Parameters[0].Name + "=" + link.Parameters[0].Expression).ToList());
    }

    private void ClaireReadsTheCreatedOrder()
    {
        contractReader.Prepare(
            ContractFile,
            ContractMother.RestContract("Order API", [new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}")]));
        orderApi.Operation("GET /carts/{cartId}", "getCart", 200, ["panier"], string.Empty);
        orderApi.Operation("POST /orders", "createOrder", 201, ["commande-creee"], string.Empty);
        orderApi.Operation("GET /orders/{orderId}", "getOrder", 200, ["commande-en-attente"], string.Empty);
        orderApi.Body("createOrder", "commande-creee", "/id", "ORD-104233");
        orderApi.Parameter("getOrder", "commande-en-attente", "orderId", "ORD-104233");
        orderApi.Body("getOrder", "commande-en-attente", "/status", "CREATED");
        orderApi.Enumerate("getOrder", "status", ["CREATED"]);
        mappings.Pattern("Claire crée une commande", "POST /orders");
        mappings.Pattern("Claire relit la commande au statut {status}", "GET /orders/{orderId}");
        features.Scenario(Feature, "Relire la commande créée", ["Claire crée une commande", "Claire relit la commande au statut CREATED"]);
    }

    private Workflows Composed() =>
        compose.Compose(new ComposeScenarioWorkflowsQuery(PaymentsTeam, Contract, features.Documents().ToValueList()));

    private static List<string> Deduced(Workflows workflows) =>
        [.. workflows.DeducedLinks.Select(link => link.Operation + " " + link.Target + " " + link.Calls)];
}
