using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The APIs without contract at the entry point (EP-001-S15, FR-101, FR-107): the parameter <c>state</c> of
/// <c>GET /api/portal/catalogue</c>, the dated review of each proposed contract on its card, and
/// <c>GET /api/portal/apis/{name}/proposed-contract</c>. The catalogue is the document a last pass kept in the host's
/// shared directory (acme-payments with a contract, label-printer rejected, loyalty-points in review, parcel-tracker accepted
/// and owned in common); Microcks is stopped, so every pass of the host fails and writes nothing.
/// </summary>
public sealed class CatalogueWithoutContractEntryTest
{
    private const string Catalogue = "/api/portal/catalogue";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ProposedAt = new(2026, 12, 4, 9, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset RejectedAt = new(2026, 12, 6, 16, 45, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("", new[] { "acme-payments", "label-printer", "loyalty-points", "parcel-tracker" })]
    [InlineData("?scope=", new[] { "acme-payments", "label-printer", "loyalty-points", "parcel-tracker" })]
    [InlineData("?state=without-contract", new[] { "label-printer", "loyalty-points", "parcel-tracker" })]
    [InlineData("?state=proposed", new[] { "loyalty-points", "parcel-tracker" })]
    [InlineData("?scope=common&state=without-contract", new[] { "parcel-tracker" })]
    [InlineData("?protocol=EVENT", new string[0])]
    [InlineData("?protocol=%20", new[] { "acme-payments", "label-printer", "loyalty-points", "parcel-tracker" })]
    public async Task The_state_of_the_contract_keeps_the_APIs_without_contract_or_those_whose_proposed_contract_is_under_way(string filters, string[] listed)
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Catalogue + filters);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(listed, (await ContractApiTest.Body(response)).GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task Each_card_carries_the_dated_review_of_its_proposed_contract_and_none_for_an_API_with_a_contract()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Catalogue);

        var apis = (await ContractApiTest.Body(response)).GetProperty("apis").EnumerateArray().ToDictionary(api => api.GetProperty("name").GetString()!, api => api.GetProperty("proposedContract"));
        Assert.Equal(JsonValueKind.Null, apis["acme-payments"].ValueKind);
        Assert.Equal(("rejected", RejectedAt), (apis["label-printer"].GetProperty("state").GetString(), apis["label-printer"].GetProperty("at").GetDateTimeOffset()));
        Assert.Equal(("inReview", ProposedAt), (apis["loyalty-points"].GetProperty("state").GetString(), apis["loyalty-points"].GetProperty("at").GetDateTimeOffset()));
        Assert.Equal(("accepted", RejectedAt), (apis["parcel-tracker"].GetProperty("state").GetString(), apis["parcel-tracker"].GetProperty("at").GetDateTimeOffset()));
    }

    [Fact]
    public async Task Each_card_names_the_kind_of_its_owner_a_team_or_every_team_in_common()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Catalogue);

        Assert.Equal(["acme-payments team", "label-printer team", "loyalty-points team", "parcel-tracker common"],
            (await ContractApiTest.Body(response)).GetProperty("apis").EnumerateArray()
                .Select(api => api.GetProperty("name").GetString() + " " + api.GetProperty("owner").GetProperty("kind").GetString()));
    }

    [Fact]
    public async Task A_state_or_a_scope_the_catalogue_does_not_offer_is_refused_naming_it()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var state = await Get(client, Catalogue + "?state=rejected");
        using var scope = await Get(client, Catalogue + "?scope=everyone");

        await state.AssertMalformedAsync("state");
        await scope.AssertMalformedAsync("scope");
    }

    [Fact]
    public async Task The_page_of_a_proposed_contract_shows_its_version_owner_review_and_shape_and_is_empty_for_an_API_with_a_contract()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var proposed = await Get(client, "/api/portal/apis/loyalty-points/proposed-contract");
        using var withContract = await Get(client, "/api/portal/apis/acme-payments/proposed-contract");

        Assert.Equal(HttpStatusCode.OK, proposed.StatusCode);
        var page = await ContractApiTest.Body(proposed);
        Assert.Equal(("loyalty-points", "0.1.0", "loyalty-team"), (page.GetProperty("name").GetString(), page.GetProperty("version").GetString(), page.GetProperty("owner").GetProperty("teams")[0].GetString()));
        Assert.Equal("inReview", page.GetProperty("proposedContract").GetProperty("state").GetString());
        var operation = Assert.Single(page.GetProperty("operations").EnumerateArray());
        Assert.Equal(("POST", "/points"), (operation.GetProperty("method").GetString(), operation.GetProperty("path").GetString()));
        var field = Assert.Single(operation.GetProperty("fields").EnumerateArray());
        Assert.Equal(("request", "points", true, "integer"), (field.GetProperty("place").GetString(), field.GetProperty("path").GetString(), field.GetProperty("required").GetBoolean(), field.GetProperty("types")[0].GetString()));
        var empty = await ContractApiTest.Body(withContract);
        Assert.Equal((JsonValueKind.Null, 0), (empty.GetProperty("name").ValueKind, empty.GetProperty("operations").GetArrayLength()));
        Assert.False(empty.TryGetProperty("owner", out _) || empty.TryGetProperty("proposedContract", out _));
    }

    // EP-001-S04, EP-003-S02, EP-002-S01: the pages of an API read from the last pass, whatever Microcks answers now; an
    // API or an operation the pass did not keep refused 404 with its reason and what it names, the « %2F » of an operation
    // without operationId read back
    [Fact]
    public async Task The_pages_of_an_API_are_read_from_the_last_pass_and_what_it_did_not_keep_is_refused_404_naming_it()
    {
        using var host = new CatalogueHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var changes = await Get(client, "/api/portal/apis/acme-payments/changes");
        using var operations = await Get(client, "/api/portal/apis/acme-payments/operations");
        using var unknownApi = await Get(client, "/api/portal/apis/never-imported/operations");
        using var unknownOperation = await Get(client, "/api/portal/apis/acme-payments/operations/GET%20%2Fhealth");
        using var unknownContext = await Get(client, "/api/portal/apis/acme-payments/operations/refunds.cancel/context.md");

        Assert.Equal(HttpStatusCode.OK, changes.StatusCode);
        Assert.Equal(JsonValueKind.Array, (await ContractApiTest.Body(changes)).GetProperty("comparisons").ValueKind);
        Assert.Equal(HttpStatusCode.OK, operations.StatusCode);
        var page = await ContractApiTest.Body(operations);
        Assert.Equal(("acme-payments", "2.3.0"), (page.GetProperty("name").GetString(), page.GetProperty("version").GetString()));
        Assert.Equal(["never-imported"], (await unknownApi.AssertRefusedAsync(HttpStatusCode.NotFound, "ApiNotInCatalogue")).GetProperty("parameters").Strings());
        Assert.Equal(["acme-payments", "GET /health"], (await unknownOperation.AssertRefusedAsync(HttpStatusCode.NotFound, "OperationNotFound")).GetProperty("parameters").Strings());
        Assert.Equal(["acme-payments", "refunds.cancel"], (await unknownContext.AssertRefusedAsync(HttpStatusCode.NotFound, "OperationNotFound")).GetProperty("parameters").Strings());
    }

    private static async Task<HttpResponseMessage> Get(HttpClient client, string address)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, "checkout-team");
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>The host whose shared directory holds the document of the last pass, Microcks at an address where nothing answers.</summary>
    private sealed class CatalogueHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-catalogue-without-contract-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
            [
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))),
                WithoutContract("label-printer", "labelling-team", ProposalReviewState.Rejected, RejectedAt),
                WithoutContract("loyalty-points", "loyalty-team", ProposalReviewState.InReview, null),
                WithoutContract("parcel-tracker", null, ProposalReviewState.Accepted, RejectedAt),
            ], []), new CataloguePass(LastPass, VersionComparisons.None)), cancellationToken);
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

        private static CatalogueEntry WithoutContract(string name, string? team, ProposalReviewState state, DateTimeOffset? decidedAt) =>
            CatalogueEntry.WithoutContract(
                new ServedApi(ApiIdentity.Of(name, "0.1.0"), ApiProtocol.Rest),
                team is null ? ApiOwner.Common() : ApiOwner.Of([new TeamSpaceId(team)]),
                new ContractProposal(
                    new ProposalReview(state, new ReviewDates(ProposedAt, decidedAt)),
                    new ProposedShape([new ShapeOperation(new ShapeRoute("POST", "/points"), [new ShapeField(new FieldSpot("request", "points"), new FieldKind(true, ["integer"]))])])));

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
