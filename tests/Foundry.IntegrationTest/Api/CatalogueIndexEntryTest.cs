using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The index of the catalogue for an agent and the context of an API at the entry point (EP-002-S02, FR-201, FR-202,
/// NFR-02): <c>GET /llms.txt</c> at the root of the portal and the address of the Markdown of acme-payments its entry
/// gives, read by a member of checkout-team, in French. The host reads the documents a last pass kept in its shared
/// directory: 42 APIs, acme-payments of payments-team among them with the summary of its audit and two operations, Microcks at
/// an address where nothing answers. Neither the index nor the Markdown names a private record of payments-team, the
/// detail of its audit or a value of its traffic: the internal view holds none of them.
/// </summary>
public sealed partial class CatalogueIndexEntryTest
{
    private const string Karim = "checkout-team";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    private static readonly string[] PrivateRecords =
    [
        "refundReason : motif métier interne", "ne jamais exposer l'IBAN", "operation-must-have-description", "refund-wording",
        "le champ reason n'a pas de description", "pay_31Fz9c", "2500",
    ];

    // Walking skeleton of S1_L'agent de Karim trouve dans l'index du catalogue une entrée par API de la vue interne, dont celle d'acme-payments qui mène à son Markdown
    [Fact]
    public async Task S1_Walking_skeleton_the_index_at_the_root_of_the_portal_holds_one_entry_per_API_and_leads_to_the_Markdown_of_acme_payments()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, mediaType, index) = await Read(client, "/llms.txt");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("text/plain", mediaType);
        var entries = Entry().Matches(index).Select(entry => (Name: entry.Groups["name"].Value, Address: entry.Groups["address"].Value)).ToList();
        Assert.Equal(42, entries.Count);
        Assert.Equal("/api/portal/apis/acme-payments/context.md", Assert.Single(entries, entry => entry.Name == "acme-payments").Address);
    }

    // AC-04: the entry of acme-payments followed, as the agent of Karim does: the Markdown answers, with the summary of the audit only
    [Fact]
    public async Task The_Markdown_the_entry_of_acme_payments_leads_to_answers_without_any_private_record()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (_, _, index) = await Read(client, "/llms.txt");
        var address = Entry().Matches(index).Single(entry => entry.Groups["name"].Value == "acme-payments").Groups["address"].Value;
        var (status, mediaType, markdown) = await Read(client, address);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("text/markdown", mediaType);
        Assert.Contains("audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20 UTC", markdown, StringComparison.Ordinal);
        Assert.Contains("](/api/portal/apis/acme-payments/operations/refunds.create/context.md)", markdown, StringComparison.Ordinal);
        Assert.All(PrivateRecords, text =>
        {
            Assert.DoesNotContain(text, index, StringComparison.Ordinal);
            Assert.DoesNotContain(text, markdown, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task The_index_is_closed_to_a_caller_not_signed_in()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await client.GetAsync(new Uri("/llms.txt", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<(HttpStatusCode Status, string? MediaType, string Text)> Read(HttpClient client, string address)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, Karim);
        request.Headers.Add("Accept-Language", "fr");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return (response.StatusCode, response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [GeneratedRegex(@"^- \[(?<name>[^\]]+)\]\((?<address>[^)]+)\)", RegexOptions.Multiline)]
    private static partial Regex Entry();

    /// <summary>The host whose shared directory holds the documents of the last pass, Microcks at an address where nothing answers.</summary>
    private sealed class IndexHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-catalogue-index-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            var payments = new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(LastPass.AddDays(-8))))
                .AuditedAs(CatalogueAudit.Succeeded(new AuditedPrint("sha256:acme-payments"), new FindingCounts(0, 2), LastPass));
            var others = Enumerable.Range(2, 41).Select(rank => new CatalogueEntry(
                new ServedApi(ApiIdentity.Of($"acme-api-{rank:00}", "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId($"team-{rank % 5}")]), new ImportDate(LastPass))));
            await new FileCatalogueStore(decisions.FullName).WriteAsync(
                InternalCatalogue.Of(CatalogueEntries.Of([payments, .. others], []), new CataloguePass(LastPass, VersionComparisons.None)), cancellationToken);
            var described = new CatalogueOperationDescription(
            [
                new CatalogueOperation("POST /refunds", "refunds.create", "remboursements", [Field("amount")]),
                new CatalogueOperation("GET /refunds/{refundId}", "refunds.get", "remboursements", [Field("refundId")]),
            ]);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(Payments, described,
                new OperationsTraffic(LastPass, [new OperationTraffic("POST /refunds", 1284, [new FieldTraffic("amount", 1284)])]), [], cancellationToken);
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
            new(name, "body", new CatalogueFieldType("string", null, null, null), true, new CatalogueFieldRules([], null, null, null, null, null, null, null));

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
