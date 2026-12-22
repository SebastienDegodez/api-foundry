using System.Net;
using System.Net.Sockets;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The counts of the catalogue and its order at the entry point (EP-001-S19, FR-101, NFR-03): <c>counts</c> of
/// <c>GET /api/portal/catalogue</c> and its parameter <c>sort</c>. The catalogue is the document a last pass kept in the
/// host's shared directory: 24 REST APIs, 19 of six teams (7 of checkout-team, 5 of payments-team, 3 of orders-team, 2 of
/// customer-team, 1 of logistics-team, 1 of loyalty-team) and 5 common; the first API of checkout-team checked 40 minutes
/// before the pass, the first of payments-team 2 hours before, the others never. Microcks is stopped, so every pass of the
/// host fails and writes nothing. Lucas belongs to checkout-team and payments-team.
/// </summary>
public sealed class CatalogueCountsEntryTest
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string Lucas = "checkout-team,payments-team";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Lucas voit que le catalogue tient 24 API de 6 équipes
    [Fact]
    public async Task S1_Lucas_reads_that_the_catalogue_holds_24_APIs_of_6_teams_and_the_APIs_of_each_scope()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Catalogue + "?scope=all&sort=verified");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var catalogue = await ContractApiTest.Body(response);
        Assert.Equal(Lucas.Split(','), catalogue.GetProperty("myTeams").EnumerateArray().Select(team => team.GetString()));
        var counts = catalogue.GetProperty("counts");
        Assert.Equal((24, 6), (counts.GetProperty("apis").GetInt32(), counts.GetProperty("teams").GetInt32()));
        var scopes = counts.GetProperty("scopes");
        Assert.Equal((24, 12, 5), (scopes.GetProperty("all").GetInt32(), scopes.GetProperty("mine").GetInt32(), scopes.GetProperty("common").GetInt32()));
    }

    [Theory]
    [InlineData("?sort=verified", new[] { "checkout-team-01", "payments-team-01", "checkout-team-02" })]
    [InlineData("?sort=name", new[] { "checkout-team-01", "checkout-team-02", "checkout-team-03" })]
    [InlineData("", new[] { "checkout-team-01", "checkout-team-02", "checkout-team-03" })]
    public async Task The_APIs_come_by_last_verification_or_by_name_by_default(string sort, string[] first)
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Catalogue + sort);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(first, (await ContractApiTest.Body(response)).GetProperty("apis").EnumerateArray().Take(3).Select(api => api.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task An_order_the_catalogue_does_not_offer_is_refused_naming_it()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Catalogue + "?sort=popularity");

        await response.AssertMalformedAsync("sort");
    }

    private static async Task<HttpResponseMessage> Get(HttpClient client, string address)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, Lucas);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>The host whose shared directory holds the document of the last pass, Microcks at an address where nothing answers.</summary>
    private sealed class CatalogueHost : FoundryHost
    {
        private static readonly (string Team, int Apis)[] Owners =
            [("checkout-team", 7), ("payments-team", 5), ("orders-team", 3), ("customer-team", 2), ("logistics-team", 1), ("loyalty-team", 1), ("common", 5)];

        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-catalogue-counts-");

        public async Task SeedAsync(CancellationToken cancellationToken) =>
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
                [.. Owners.SelectMany(owner => Enumerable.Range(1, owner.Apis).Select(rank => Checked(Entry(owner.Team, rank))))], LastPass), cancellationToken);

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.microcks.url"] = NothingListening(),
            ["foundry.microcks.timeout"] = "1s",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        private static CatalogueEntry Entry(string team, int rank) => new(
            new ServedApi(ApiIdentity.Of($"{team}-{rank:00}", "1.0.0"), ApiProtocol.Rest),
            new ApiImport(team == "common" ? ApiOwner.Common() : ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(null)));

        /// <summary>The first API of checkout-team checked 40 minutes before the pass, the first of payments-team 2 hours before.</summary>
        private static CatalogueEntry Checked(CatalogueEntry entry) => entry.Api.Identity.Name.Value switch
        {
            "checkout-team-01" => entry.ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), LastPass - TimeSpan.FromMinutes(40))),
            "payments-team-01" => entry.ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), LastPass - TimeSpan.FromHours(2))),
            _ => entry,
        };

        private static string NothingListening()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return "http://127.0.0.1:" + port;
        }
    }
}
