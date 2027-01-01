using System.Net;
using System.Text.Json;
using Foundry.Application.ImportedApis;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The input contracts read from Microcks and the repositories (EP-014-S03, E1.1, E2.4), on the host of the audit routes
/// (<see cref="ContractAuditHost"/>: Microcks holds Order API 1.3, owned by the teams bound to <c>payments/order-api</c>,
/// and Payment API 2.1, owned by claims-team; <c>payments/order-api</c> holds Order API at <c>openapi.yaml</c> on
/// <c>main</c>): the primary and secondary source of each contract of the caller's team space (<c>GET
/// /api/contracts/sources</c>), every API Microcks imported with its owners (<c>GET /api/microcks/apis</c>), and the
/// overview of a contract file on a branch (<c>GET /api/repositories/contract</c>), a repository the team space does not
/// reach refused as an absent file (§11 Isolation).
/// </summary>
public sealed class ContractSourcesApiTest(ContractAuditHost host) : IClassFixture<ContractAuditHost>
{
    private const string Groups = "audit-team,claims-team,payments-team,squatter-team";

    [Fact]
    public async Task Each_contract_of_the_team_space_shows_its_primary_and_its_secondary_source()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/contracts/sources", Groups, team: "audit-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sources = await response.JsonAsync();
        var order = Assert.Single(sources.GetProperty("apis").EnumerateArray());
        Assert.Equal(("Order API", "1.3"), (order.GetProperty("apiName").GetString(), order.GetProperty("apiVersion").GetString()));
        Assert.Equal("git:openapi.yaml", order.GetProperty("primary").GetProperty("key").GetString());
        Assert.Equal(("microcks", "Order API-1.3.yaml", "microcks:Order API-1.3.yaml"),
            (order.GetProperty("secondary").GetProperty("source").GetString(), order.GetProperty("secondary").GetProperty("artifact").GetString(), order.GetProperty("secondary").GetProperty("key").GetString()));
        Assert.Equal(("in-sync", 0), (order.GetProperty("comparison").GetString(), order.GetProperty("operations").GetInt32()));
        Assert.Empty(sources.GetProperty("unreached").EnumerateArray());
    }

    [Fact]
    public async Task Another_team_space_sees_only_the_contracts_it_owns()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/contracts/sources", Groups, team: "claims-team");

        var payment = Assert.Single((await response.JsonAsync()).GetProperty("apis").EnumerateArray());
        Assert.Equal("Payment API", payment.GetProperty("apiName").GetString());
        Assert.Equal("microcks:Payment API-2.1.yaml", payment.GetProperty("primary").GetProperty("key").GetString());
        Assert.Equal(JsonValueKind.Null, payment.GetProperty("secondary").ValueKind);
        Assert.Equal("not-compared", payment.GetProperty("comparison").GetString());
    }

    [Fact]
    public async Task Every_imported_API_is_listed_with_its_owners_whatever_the_callers_team()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/microcks/apis", Groups, team: "payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var apis = (await response.JsonAsync()).EnumerateArray().ToList();
        Assert.Equal(["Order API", "Payment API"], apis.Select(api => api.GetProperty("name").GetString()));
        var (order, payment) = (apis[0], apis[1]);
        Assert.Equal("1.3", order.GetProperty("version").GetString());
        Assert.Contains("payments-team", order.GetProperty("owners").Strings());
        Assert.Equal((false, true, true), (order.GetProperty("common").GetBoolean(), order.GetProperty("mine").GetBoolean(), order.GetProperty("changeable").GetBoolean()));
        Assert.Equal(["claims-team"], payment.GetProperty("owners").Strings());
        Assert.Equal((false, false, false), (payment.GetProperty("common").GetBoolean(), payment.GetProperty("mine").GetBoolean(), payment.GetProperty("changeable").GetBoolean()));
        Assert.Empty(payment.GetProperty("labels").EnumerateArray());
    }

    // E1.11: the gRPC services are listed beside the REST APIs for who asks for them, and said to be ones.
    [Theory]
    [InlineData("?grpc=true", "Order API:False", "Payment API:False", "Refunds:True")]
    [InlineData("", "Order API:False", "Payment API:False")]
    public async Task The_gRPC_services_are_listed_to_who_asks_for_them(string asked, params string[] expected)
    {
        using var served = new ContractAuditHost { ServesGrpc = true };

        using var response = await served.SendAsync(HttpMethod.Get, "/api/microcks/apis" + asked, Groups, team: "payments-team");

        Assert.Equal(expected, (await response.JsonAsync()).EnumerateArray().Select(api => api.GetProperty("name").GetString() + ":" + api.GetProperty("grpc").GetBoolean()).Order(StringComparer.Ordinal));
    }

    // #1070: a list alone, whole for who asks no page as the test above, by pages for who asks one.
    [Theory]
    [InlineData("?size=1", "Order API")]
    [InlineData("?page=2&size=1", "Payment API")]
    [InlineData("?page=1", "Order API", "Payment API")]
    [InlineData("?page=2")]
    public async Task The_imported_APIs_can_be_read_by_pages(string asked, params string[] expected)
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/microcks/apis" + asked, Groups, team: "payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, (await response.JsonAsync()).EnumerateArray().Select(api => api.GetProperty("name").GetString()));
    }

    // The APIs of events and of GraphQL come only when they are asked, each on its own.
    [Theory]
    [InlineData("?events=true", ImportedApiKinds.Rest | ImportedApiKinds.Events)]
    [InlineData("?graphql=true", ImportedApiKinds.Rest | ImportedApiKinds.GraphQl)]
    [InlineData("?events=false&graphql=false", ImportedApiKinds.Rest)]
    public async Task The_kinds_of_API_listed_are_those_asked(string asked, ImportedApiKinds expected)
    {
        var imported = new AskedKinds();
        using var asking = host.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<IImportedApiOwnerships>(imported)));
        using var client = asking.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/microcks/apis" + asked, "payments-team");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.OK, expected), (response.StatusCode, imported.Kinds));
    }

    [Fact]
    public async Task Without_Microcks_the_imported_APIs_are_unavailable()
    {
        using var down = new ContractAuditHost { MicrocksDown = true };

        using var response = await down.SendAsync(HttpMethod.Get, "/api/microcks/apis", Groups, team: "payments-team");

        await response.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "MicrocksUnavailable");
    }

    [Fact]
    public async Task A_contract_file_on_a_branch_the_team_reaches_shows_its_operations()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/repositories/contract?repository=payments/order-api&branch=main&path=openapi.yaml", Groups, team: "payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var view = await response.JsonAsync();
        Assert.Equal(("Order API", "1.3"), (view.GetProperty("apiName").GetString(), view.GetProperty("apiVersion").GetString()));
        Assert.NotEmpty(view.GetProperty("operations").EnumerateArray());
    }

    [Theory]
    [InlineData("payments-team", "repository=payments/order-api&branch=main&path=absent.yaml")]
    [InlineData("claims-team", "repository=payments/order-api&branch=main&path=openapi.yaml")]
    [InlineData("squatter-team", "forge=github&repository=payments/order-api&branch=main&path=openapi.yaml")]
    public async Task An_absent_file_or_a_repository_the_team_does_not_reach_is_not_found(string team, string query)
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/repositories/contract?" + query, Groups, team: team);

        await response.AssertRefusedAsync(HttpStatusCode.NotFound, "RepositoryContractNotFound");
    }

    [Theory]
    [InlineData("repository=payments&branch=main&path=openapi.yaml")]
    [InlineData("forge=gitlab&repository=payments/order-api&branch=main&path=openapi.yaml")]
    public async Task A_location_that_names_no_repository_is_a_bad_request(string query)
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/repositories/contract?" + query, Groups, team: "payments-team");

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "RepositoryLocationInvalid");
    }

    [Theory]
    [InlineData("branch=main&path=openapi.yaml", "repository")]
    [InlineData("repository=payments/order-api&path=openapi.yaml", "branch")]
    [InlineData("repository=payments/order-api&branch=main", "path")]
    public async Task A_location_that_leaves_a_part_out_names_it(string query, string missing)
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/repositories/contract?" + query, Groups, team: "payments-team");

        await response.AssertMalformedAsync(missing);
    }

    [Theory]
    [InlineData("/api/contracts/sources")]
    [InlineData("/api/microcks/apis")]
    [InlineData("/api/repositories/contract?repository=payments/order-api&branch=main&path=openapi.yaml")]
    public async Task A_caller_outside_the_team_space_is_refused(string route)
    {
        using var anonymous = await host.SendAsync(HttpMethod.Get, route, groups: null);
        using var stranger = await host.SendAsync(HttpMethod.Get, route, "claims-team", team: "payments-team");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, stranger.StatusCode);
    }

    private sealed class AskedKinds : IImportedApiOwnerships
    {
        internal ImportedApiKinds Kinds { get; private set; }

        public ValueTask<IReadOnlyList<ImportedApiOwnership>> ImportedAsync(ImportedApiKinds kinds, CancellationToken cancellationToken)
        {
            Kinds = kinds;
            return ValueTask.FromResult<IReadOnlyList<ImportedApiOwnership>>([]);
        }
    }
}
