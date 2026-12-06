using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using static Foundry.Application.Design.ContractCoverageViewModel;
using ContractReferences = Foundry.Domain.Contract.ContractReferences;

namespace Foundry.UnitTest.ContractTrafficCoverage;

/// <summary>
/// What contract-traffic-coverage.feature does not reach: the coverage of one API asked by name, a team folder whose
/// dictionary cannot be read, path patterns that cannot be computed, the total of the calls, the implicit calls of a
/// bound flow and the response status most calls of an undocumented operation got.
/// </summary>
public sealed class MeasureContractCoverageTest
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly ApiIdentity PaymentApi = ApiIdentity.Of("Payment API", "2.1");

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly CoverageTraffic traffic = new();

    public MeasureContractCoverageTest()
    {
        Import(OrderApi, "GET /orders");
        Import(PaymentApi, "GET /payments");
    }

    [Fact]
    public void The_coverage_of_one_api_asked_by_name_measures_that_api_alone()
    {
        var measured = Coverage(new FixedTeamFolder(null)).Handle(new MeasureContractCoverageQuery(PaymentsTeam, PaymentApi));

        Assert.Equal(["Payment API 2.1"], measured.Apis.Select(api => api.ApiName + " " + api.ApiVersion));
        Assert.Equal(0, measured.ApisLeftOut);
    }

    [Fact]
    public void A_dictionary_that_cannot_be_read_names_nothing_and_the_patterns_go_on()
    {
        traffic.Export(PaymentsTeam, "order-api", [new CoverageTraffic.Call("GET", "/orders/C-1042/history", null)], TimeSpan.Zero);
        var unreadable = new FixedTeamFolder(new DictionaryNotReadableException(new DictionaryName("customers.csv")));

        var api = Order(Coverage(unreadable).Handle(new MeasureContractCoverageQuery(PaymentsTeam)));

        Assert.Equal(["/orders/{orderId}/history"], api.Undocumented.Select(operation => operation.Pattern));
    }

    [Fact]
    public void Path_patterns_that_cannot_be_computed_count_each_undocumented_call_unread()
    {
        traffic.Export(
            PaymentsTeam,
            "order-api",
            [new CoverageTraffic.Call("GET", "/orders/C-1/history", null), new CoverageTraffic.Call("GET", "/orders/C-2/history", null)],
            TimeSpan.Zero);
        var failing = new FixedTeamFolder(new InvalidOperationException("the team folder cannot be read"));

        var api = Order(Coverage(failing).Handle(new MeasureContractCoverageQuery(PaymentsTeam)));

        Assert.Empty(api.Undocumented);
        Assert.Equal([new OmittedView("unread-call", 2)], api.Omitted);
    }

    [Fact]
    public void The_calls_counted_are_the_documented_the_implicit_and_the_undocumented_ones()
    {
        Export(Calls("GET", "/orders", 1), Calls("OPTIONS", "/orders", 2), Calls("GET", "/orders/C-1/history", 3));

        Assert.Equal(6, Measured().Calls);
    }

    [Fact]
    public void A_post_on_a_path_whose_get_alone_is_documented_is_undocumented_never_implicit()
    {
        Export(Calls("POST", "/orders", 2));

        var api = Measured();

        Assert.Equal(["POST /orders 2"], api.Undocumented.Select(operation => operation.Method + " " + operation.Pattern + " " + operation.Calls));
        Assert.Empty(api.Omitted);
    }

    [Fact]
    public void Options_of_a_bound_flow_on_a_path_no_operation_has_is_implicit_head_is_undocumented()
    {
        Export(Calls("HEAD", "/refunds", 1), Calls("OPTIONS", "/refunds", 2));

        var api = Measured();

        Assert.Equal(["HEAD /refunds 1"], api.Undocumented.Select(operation => operation.Method + " " + operation.Pattern + " " + operation.Calls));
        Assert.Equal([new OmittedView("implicit-call", 2)], api.Omitted);
    }

    [Fact]
    public void An_undocumented_operation_answers_the_status_most_of_its_calls_got_the_first_among_equals()
    {
        Export(Calls("GET", "/orders/C-1/history", 1, 201), Calls("GET", "/orders/C-1/history", 3, 404), Calls("GET", "/orders/C-1/history", 3, 409));

        var history = Measured().Undocumented.Single();

        Assert.Equal(("404", 7), (history.Response, history.Calls));
    }

    [Fact]
    public void A_seventeenth_distinct_status_is_never_kept_its_calls_counted()
    {
        Export([.. Enumerable.Range(200, 16).SelectMany(status => Calls("GET", "/orders/C-1/history", 1, status)), .. Calls("GET", "/orders/C-1/history", 2, 299)]);

        var history = Measured().Undocumented.Single();

        Assert.Equal(("200", 18), (history.Response, history.Calls));
    }

    private void Export(params IEnumerable<CoverageTraffic.Call>[] calls) =>
        traffic.Export(PaymentsTeam, "order-api", calls.SelectMany(call => call), TimeSpan.Zero);

    private static IEnumerable<CoverageTraffic.Call> Calls(string method, string path, int count, int status = 200) =>
        Enumerable.Repeat(new CoverageTraffic.Call(method, path, null, status), count);

    private ApiCoverage Measured() => Order(Coverage(new FixedTeamFolder(null)).Handle(new MeasureContractCoverageQuery(PaymentsTeam)));

    private static ApiCoverage Order(ContractCoverageViewModel measured) => measured.Apis.Single(api => api.ApiName == "Order API");

    private MeasureContractCoverageUseCase Coverage(ITeamFolderGateway teamFolder)
    {
        var observedExchanges = new ListObservedExchangesUseCase(traffic, traffic, traffic);
        var teamContracts = new ListTeamContractsUseCase(
            new ApiOwnership(sources, new IdentifyRepositoryOwnerUseCase(sources)),
            sources,
            new RetrieveDeclaredContractFilesUseCase(sources),
            new RepositoryDeclaration(sources),
            sources,
            sources);
        var decisions = new NoPathDecisions();
        return new MeasureContractCoverageUseCase(
            new TrafficFlows(teamContracts, contractReader, sources, new RetrieveTrafficMappingsUseCase(new NoTrafficMappings())),
            observedExchanges,
            new PathPatterns(teamContracts, contractReader, observedExchanges, new RetrieveTeamDictionariesUseCase(teamFolder), decisions),
            decisions,
            new RetrieveObservationWindowUseCase(traffic, traffic, traffic),
            new CoverageServers());
    }

    private void Import(ApiIdentity api, string operation)
    {
        var artifact = api.Name.Value + "-" + api.Version.Value + ".yaml";
        sources.ImportApi(api, artifact, "contrat " + api.DisplayName(), new ContractOutline(api, new OutlineBody(
            new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        contractReader.Prepare(artifact, CoverageContracts.Contract(api, [new(operation, [])]));
    }

    /// <summary>A team folder whose dictionaries are none, or whose reading fails with that exception.</summary>
    private sealed class FixedTeamFolder(Exception? failure) : ITeamFolderGateway
    {
        public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => throw new NotSupportedException();

        public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => DictionaryNames.None;

        public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => failure is null ? [] : throw failure;
    }

    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([]);
    }
}
