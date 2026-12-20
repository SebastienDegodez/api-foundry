using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The « Fiabilité du catalogue » panel at the entry point (EP-001-S20, FR-102, FR-104): <c>reliability</c> of
/// <c>GET /api/portal/catalogue</c>, over the whole catalogue whatever the filters. The catalogue is the document a last pass
/// kept in the host's shared directory: 24 REST APIs of payments-team with a contract, the first 21 with recette traffic
/// observed in the window; Microcks is stopped, so every pass of the host fails and writes nothing.
/// </summary>
public sealed class CatalogueReliabilityEntryTest
{
    private const string Catalogue = "/api/portal/catalogue";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Karim voit que 21 des 24 contrats ont du trafic de recette observé
    [Fact]
    public async Task S1_Karim_reads_that_21_of_the_24_contracts_met_recette_traffic_whatever_his_filters()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue + "?scope=mine", "checkout-team");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reliability = (await ContractApiTest.Body(response)).GetProperty("reliability");
        var confronted = reliability.GetProperty("trafficConfronted");
        Assert.Equal((21, 24), (confronted.GetProperty("count").GetInt32(), confronted.GetProperty("of").GetInt32()));
        Assert.Equal(JsonValueKind.Number, reliability.GetProperty("replayedExamples").ValueKind);
    }

    /// <summary>The host whose shared directory holds the document of the last pass, Microcks at an address where nothing answers.</summary>
    private sealed class CatalogueHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-catalogue-reliability-");

        public async Task SeedAsync(CancellationToken cancellationToken) =>
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
                [.. Enumerable.Range(1, 24).Select(rank => Observed(Entry(rank), rank <= 21))], LastPass), cancellationToken);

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

        private static CatalogueEntry Entry(int rank) => new(
            new ServedApi(ApiIdentity.Of($"payments-{rank:00}", "1.0.0"), ApiProtocol.Rest),
            new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)));

        private static CatalogueEntry Observed(CatalogueEntry entry, bool observed) => observed
            ? entry.ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), LastPass - TimeSpan.FromHours(1)))
            : entry;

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
