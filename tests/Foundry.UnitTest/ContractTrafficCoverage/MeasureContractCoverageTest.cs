using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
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
    public async Task A_dictionary_that_cannot_be_read_names_nothing_and_the_patterns_go_on()
    {
        traffic.Export(PaymentsTeam, "order-api", [new CoverageTraffic.Call("GET", "/orders/C-1042/history", null)], TimeSpan.Zero);
        var unreadable = new FixedTeamFolder(new DictionaryNotReadableException(new DictionaryName("customers.csv")));

        var api = Order(await Coverage(unreadable).HandleAsync(new MeasureContractCoverageQuery(PaymentsTeam), TestContext.Current.CancellationToken));

        Assert.Equal(["/orders/{orderId}/history"], api.Undocumented.Select(operation => operation.Pattern));
    }

    [Fact]
    public async Task Path_patterns_that_cannot_be_computed_count_each_undocumented_call_unread()
    {
        traffic.Export(
            PaymentsTeam,
            "order-api",
            [new CoverageTraffic.Call("GET", "/orders/C-1/history", null), new CoverageTraffic.Call("GET", "/orders/C-2/history", null)],
            TimeSpan.Zero);
        var failing = new FixedTeamFolder(new InvalidOperationException("the team folder cannot be read"));

        var api = Order(await Coverage(failing).HandleAsync(new MeasureContractCoverageQuery(PaymentsTeam), TestContext.Current.CancellationToken));

        Assert.Empty(api.Undocumented);
        Assert.Equal([new OmittedView("unread-call", 2)], api.Omitted);
        Assert.Equal(1, failing.ReadCount);
    }

    [Fact]
    public async Task Every_call_matching_a_documented_operation_reads_no_dictionary()
    {
        Export(Calls("GET", "/orders", 2));
        var folder = new FixedTeamFolder(new InvalidOperationException("the team folder cannot be read"));

        var api = Order(await Coverage(folder).HandleAsync(new MeasureContractCoverageQuery(PaymentsTeam), TestContext.Current.CancellationToken));

        Assert.Empty(api.Undocumented);
        Assert.Equal(0, folder.ReadCount);
    }

    [Fact]
    public async Task The_calls_counted_are_the_documented_the_implicit_and_the_undocumented_ones()
    {
        Export(Calls("GET", "/orders", 1), Calls("OPTIONS", "/orders", 2), Calls("GET", "/orders/C-1/history", 3));

        Assert.Equal(6, (await Measured()).Calls);
    }

    [Fact]
    public async Task A_post_on_a_path_whose_get_alone_is_documented_is_undocumented_never_implicit()
    {
        Export(Calls("POST", "/orders", 2));

        var api = await Measured();

        Assert.Equal(["POST /orders 2"], api.Undocumented.Select(operation => operation.Method + " " + operation.Pattern + " " + operation.Calls));
        Assert.Empty(api.Omitted);
    }

    [Fact]
    public async Task Options_of_a_bound_flow_on_a_path_no_operation_has_is_implicit_head_is_undocumented()
    {
        Export(Calls("HEAD", "/refunds", 1), Calls("OPTIONS", "/refunds", 2));

        var api = await Measured();

        Assert.Equal(["HEAD /refunds 1"], api.Undocumented.Select(operation => operation.Method + " " + operation.Pattern + " " + operation.Calls));
        Assert.Equal([new OmittedView("implicit-call", 2)], api.Omitted);
    }

    [Fact]
    public async Task An_undocumented_operation_answers_the_status_most_of_its_calls_got_the_first_among_equals()
    {
        Export(Calls("GET", "/orders/C-1/history", 1, 201), Calls("GET", "/orders/C-1/history", 3, 404), Calls("GET", "/orders/C-1/history", 3, 409));

        var history = (await Measured()).Undocumented.Single();

        Assert.Equal(("404", 7), (history.Response, history.Calls));
    }

    [Fact]
    public async Task A_seventeenth_distinct_status_is_never_kept_its_calls_counted()
    {
        Export([.. Enumerable.Range(200, 16).SelectMany(status => Calls("GET", "/orders/C-1/history", 1, status)), .. Calls("GET", "/orders/C-1/history", 2, 299)]);

        var history = (await Measured()).Undocumented.Single();

        Assert.Equal(("200", 18), (history.Response, history.Calls));
    }

    private void Export(params IEnumerable<CoverageTraffic.Call>[] calls) =>
        traffic.Export(PaymentsTeam, "order-api", calls.SelectMany(call => call), TimeSpan.Zero);

    private static IEnumerable<CoverageTraffic.Call> Calls(string method, string path, int count, int status = 200) =>
        Enumerable.Repeat(new CoverageTraffic.Call(method, path, null, status), count);

    private async Task<ApiCoverage> Measured() => Order(await Coverage(new FixedTeamFolder(null)).HandleAsync(new MeasureContractCoverageQuery(PaymentsTeam), TestContext.Current.CancellationToken));

    private static ApiCoverage Order(ContractCoverageViewModel measured) => measured.Apis.Single(api => api.ApiName == "Order API");

    private MeasureContractCoverageUseCase Coverage(ITeamFolderGateway teamFolder)
    {
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            sources,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)),
            sources,
            sources,
            sources);
        var decisions = new NoPathDecisions();
        var divergences = new TrafficDesignSourceReader(
            teamContracts, contractReader, sources, new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings())),
            observedExchanges, decisions);
        return new MeasureContractCoverageUseCase(new ContractCoverageSourceReader(
            divergences,
            new PathPatternSourceReader(teamContracts, contractReader, observedExchanges, new TeamDictionaryFiles(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices()))),
            new TrafficObservationWindows(new TrafficObservations(traffic, traffic, traffic)),
            new CoverageServers()));
    }

    private void Import(ApiIdentity api, string operation)
    {
        var artifact = api.Name.Value + "-" + api.Version.Value + ".yaml";
        sources.ImportApi(api, artifact, "contrat " + api.DisplayName(), new ContractOutline(api, new OutlineBody(
            new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        contractReader.Prepare(artifact, CoverageContracts.Contract(api, [new(operation, [])]));
    }

    /// <summary>A team folder whose dictionaries are none, or whose reading fails with that exception; it counts its reads.</summary>
    private sealed class FixedTeamFolder(Exception? failure) : ITeamFolderGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(global::Foundry.Domain.SharedKernel.DisabledAlgorithms.None());

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadMemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<TeamDictionary>>([]);

        /// <summary>How many times the dictionaries were read.</summary>
        public int ReadCount { get; private set; }

        public ValueTask<TeamConfiguration> ConfigurationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Configuration(teamSpaceId));

        public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) => throw new NotSupportedException();

        public ValueTask<DictionaryNames> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Dictionaries(teamSpaceId));

        public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => DictionaryNames.None;

        public ValueTask<IReadOnlyList<TeamDictionary>> ReadDictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionaries(teamSpaceId));

        public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId)
        {
            ReadCount++;
            return failure is null ? [] : throw failure;
        }
    }

    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([]);
    }
}
