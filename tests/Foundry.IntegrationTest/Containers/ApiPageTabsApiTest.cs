using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The page of an API by tabs (EP-001-S24, FR-102, FR-104) against the shared Microcks of the run: the walking skeleton,
/// through the .NET host, its projection at start, which lists acme-payments, and
/// <c>GET /api/portal/apis/{name}/operations</c> read by checkout-team, whose header names its protocol, its team and its
/// version; and the operations Microcks serves for the Events API orders-events, read from the real Microcks and listed on
/// its page.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ApiPageTabsApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 40, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Karim lit l'en-tête d'acme-payments : son nom, son protocole, son équipe et sa version
    [Fact]
    public async Task S1_Walking_skeleton_Karim_reads_the_header_of_acme_payments_its_name_its_protocol_its_team_and_its_version()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new ApiPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var (status, page) = await OnceListed(client, "acme-payments", token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(
            ("acme-payments", "REST", "2.3.0"),
            (page.GetProperty("name").GetString(), page.GetProperty("protocol").GetString(), page.GetProperty("version").GetString()));
        Assert.Equal(["payments-team"], page.GetProperty("owner").GetProperty("teams").EnumerateArray().Select(team => team.GetString()));
    }

    // AC-04 against the real Microcks: the operations it serves for an Events API are listed on its page, by their direction then their channel.
    [Fact]
    public async Task The_page_of_an_Events_API_lists_the_operations_the_real_Microcks_serves_for_it()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-catalogue/orders-events-1.2.0.yaml"));
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/logistics-contracts/contents/orders-events-1.2.0.yaml", "orders-events", "1.2.0", cancellation: token);
        using var host = new ApiPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var (status, page) = await OnceListed(client, "orders-events", token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("EVENT", page.GetProperty("protocol").GetString());
        Assert.Equal(["SUBSCRIBE orders/created"], page.GetProperty("operations").EnumerateArray().Select(operation => operation.GetProperty("key").GetString()));
        // Beside them, the text of its AsyncAPI contract, which is scored (#1013).
        var kept = await host.Services.GetRequiredService<IKeptContracts>().ContractOfAsync(ApiIdentity.Of("orders-events", "1.2.0"), token);
        Assert.StartsWith("asyncapi: 2.6.0", kept, StringComparison.Ordinal);
        // Its channel, by the name Microcks gives the operation, and its AsyncAPI document as a file.
        var (read, channel) = await Read(client, "/api/portal/apis/orders-events/channels?operation=SUBSCRIBE%20orders%2Fcreated", token);
        Assert.Equal((HttpStatusCode.OK, "read"), (read, channel.GetProperty("reading").GetString()));
        Assert.Equal(("sends", "orders/created"), (channel.GetProperty("channel").GetProperty("direction").GetString(), channel.GetProperty("channel").GetProperty("address").GetString()));
        Assert.Equal(["OrderCreated"], channel.GetProperty("channel").GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("name").GetString()));
        // Its mock: this Microcks has no component that sends messages, so that no address is given, and its operation opens in its console.
        var mock = channel.GetProperty("mock");
        Assert.Equal(("noComponent", 0), (mock.GetProperty("standing").GetString(), mock.GetProperty("targets").GetArrayLength()));
        Assert.EndsWith("/#/services/orders-events:1.2.0?operation=SUBSCRIBE%20orders%2Fcreated", channel.GetProperty("microcksUrl").GetString(), StringComparison.Ordinal);
        Assert.True(page.GetProperty("downloadable").GetBoolean());
        using var download = await client.SendAsync(ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/orders-events/contract", Karim), token);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(kept, await download.Content.ReadAsStringAsync(token));
        // The same channel for the agent of Karim: found by its message, then read in Markdown at the address the tool get_operation calls.
        var (_, found) = await Read(client, "/api/portal/search?q=OrderCreated", token);
        Assert.Contains("SUBSCRIBE orders/created", found.GetProperty("results").EnumerateArray().Where(result => result.GetProperty("api").GetString() == "orders-events").Select(result => result.GetProperty("operation").GetString()));
        const string InTheQuery = "/api/portal/apis/orders-events/context.md?operation=SUBSCRIBE%20orders%2Fcreated";
        var context = await Markdown(client, InTheQuery, token);
        Assert.All(["The API sends the messages.", "OrderCreated", "Microcks does not send these messages"], text => Assert.Contains(text, context, StringComparison.Ordinal));
        Assert.Contains("(" + InTheQuery + ")", await Markdown(client, "/api/portal/apis/orders-events/context.md", token), StringComparison.Ordinal);
        using var anonymous = await client.GetAsync(InTheQuery, token);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private static async Task<string> Markdown(HttpClient client, string address, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, Karim);
        using var response = await client.SendAsync(request, token);
        Assert.Equal((HttpStatusCode.OK, "text/markdown"), (response.StatusCode, response.Content.Headers.ContentType?.MediaType));
        return await response.Content.ReadAsStringAsync(token);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Read(HttpClient client, string address, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, Karim);
        using var response = await client.SendAsync(request, token);
        return (response.StatusCode, await ContractApiTest.Body(response));
    }

    /// <summary>
    /// The page of the API once the projection at start listed its operations, or as it last answered when the patience of
    /// the test runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Body)> OnceListed(HttpClient client, string api, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Body) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/" + api + "/operations", Karim);
            using var response = await client.SendAsync(request, token);
            answer = (response.StatusCode, await ContractApiTest.Body(response));
            if (answer.Status == HttpStatusCode.OK && answer.Body.GetProperty("operations").GetArrayLength() > 0)
            {
                return answer;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }

        return answer;
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team and the one
    /// of orders-events to logistics-team, its clock fixed at the pass of 2026-12-09 at 10:40.
    /// </summary>
    private sealed class ApiPageHost(string url) : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github.url"] = GitHub,
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts,logistics-team=acme/logistics-contracts",
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
