using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The search of the catalogue at the entry point (EP-001-S05, FR-106, NFR-02): <c>GET /api/portal/search?q=</c> reads the
/// documents a last pass kept in the host's shared directory (acme-payments of payments-team, its operations refunds.get and
/// refunds.cancel receiving refundId; ledger-export of an unknown owner), Microcks at an address where nothing answers. The
/// JSON names the kind of each result, its API with its owner, and its operation and field; a missing or blank <c>q</c>
/// finds nothing; the term searched is never written back.
/// </summary>
public sealed class CatalogueSearchEntryTest
{
    private static readonly DateTimeOffset LastPass = new(2026, 12, 13, 10, 50, 0, TimeSpan.Zero);

    [Fact]
    public async Task Each_result_names_its_kind_its_API_with_its_owner_its_operation_and_its_field()
    {
        using var host = new SearchHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var found = await Body(client, "/api/portal/search?q=refund");

        Assert.Equal(4, found.GetProperty("total").GetInt32());
        Assert.Equal(
            ["operation acme-payments 2.1.0 team payments-team refunds.cancel -", "operation acme-payments 2.1.0 team payments-team refunds.get -",
             "field acme-payments 2.1.0 team payments-team refunds.cancel refundId", "field acme-payments 2.1.0 team payments-team refunds.get refundId"],
            found.GetProperty("results").EnumerateArray().Select(Line));
        var unknown = Assert.Single((await Body(client, "/api/portal/search?q=ledger")).GetProperty("results").EnumerateArray());
        Assert.Equal("api ledger-export 1.0.0 unknown  - -", Line(unknown));
    }

    [Theory]
    [InlineData("/api/portal/search")]
    [InlineData("/api/portal/search?q=")]
    [InlineData("/api/portal/search?q=%20-%20")]
    [InlineData("/api/portal/search?q=xyzzy")]
    public async Task A_search_that_finds_nothing_answers_the_same_bytes(string address)
    {
        using var host = new SearchHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Get, address, "checkout-team");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"results":[],"total":0}""", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    // EP-002-S01 (FR-201): the context of an operation the search finds, for an agent, is Markdown in UTF-8
    [Fact]
    public async Task The_context_of_an_operation_found_is_written_in_Markdown_in_UTF8()
    {
        using var host = new SearchHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/acme-payments/operations/refunds.get/context.md", "checkout-team");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/markdown; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        Assert.Contains("refunds.get", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    private static async Task<JsonElement> Body(HttpClient client, string address)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, "checkout-team");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ContractApiTest.Body(response);
    }

    /// <summary>A result on one line: its kind, its API, its version, its owner, its operation and its field (- for none).</summary>
    private static string Line(JsonElement result) => string.Join(' ',
        result.GetProperty("kind").GetString(), result.GetProperty("api").GetString(), result.GetProperty("version").GetString(),
        result.GetProperty("owner").GetProperty("kind").GetString(),
        string.Join(',', result.GetProperty("owner").GetProperty("teams").EnumerateArray().Select(team => team.GetString())),
        result.GetProperty("operation").GetString() ?? "-", result.GetProperty("field").GetString() ?? "-");

    /// <summary>The host whose shared directory holds the documents of the last pass, Microcks at an address where nothing answers.</summary>
    private sealed class SearchHost : FoundryHost
    {
        private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.1.0");

        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-catalogue-search-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
            [
                new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(LastPass))),
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("ledger-export", "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Unknown(), new ImportDate(null))),
            ], []), new CataloguePass(LastPass, VersionComparisons.None)), cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(Payments, new CatalogueOperationDescription(
            [
                new CatalogueOperation("GET /refunds/{refundId}", "refunds.get", null, [Field("refundId")]),
                new CatalogueOperation("POST /refunds/{refundId}/cancel", "refunds.cancel", null, [Field("refundId"), Field("reason")]),
            ]), new OperationsTraffic(LastPass, []), ExampleRequests.None, cancellationToken);
        }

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

        private static CatalogueField Field(string name) =>
            new(name, "path", new CatalogueFieldType("string", null, null, null), true, new CatalogueFieldRules([], null, null, null, null, null, null, null));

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
