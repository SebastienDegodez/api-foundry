using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The filters of the catalogue and the date of its last verification at the entry point (EP-001-S02, FR-101, NFR-03):
/// <c>GET /api/portal/catalogue</c> with bearer tokens of the <c>foundry</c> realm of the shared Keycloak, the caller's
/// teams read from the <c>groups</c> claim. Lucas belongs to checkout-team and payments-team, the administrator only to
/// the administrators' group (<c>foundry-admins</c>), Karim to claims-team. The catalogue is the document a last pass kept
/// in the host's shared directory (acme-payments of payments-team with no divergence, acme-orders of orders-team with
/// divergences none of which is accepted, acme-admin of a team named
/// as the administrators' group, acme-geo common, acme-legacy of an unknown owner): the administrator's group is never one
/// of their teams, so acme-admin is listed under « Toutes » and never under their « Mes API »; Microcks is stopped (nothing listens at its address), so every pass of the host fails
/// and writes nothing; the clock of the host is the test's.
/// </summary>
public sealed class CatalogueFiltersEntryTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string AdministratorsGroup = "foundry-admins";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly string[] EveryApi = ["acme-admin", "acme-geo", "acme-legacy", "acme-orders", "acme-payments"];
    private static readonly HttpClient Keycloak = new();

    [Theory]
    [InlineData("lucas", "?scope=mine", new[] { "acme-payments" })]
    [InlineData("administrator", "?scope=mine", new string[0])]
    [InlineData("lucas", "", new[] { "acme-admin", "acme-geo", "acme-legacy", "acme-orders", "acme-payments" })]
    [InlineData("administrator", "?scope=all", new[] { "acme-admin", "acme-geo", "acme-legacy", "acme-orders", "acme-payments" })]
    [InlineData("karim", "?scope=common", new[] { "acme-geo" })]
    [InlineData("karim", "?scope=all&protocol=REST", new[] { "acme-admin", "acme-geo", "acme-legacy", "acme-orders", "acme-payments" })]
    [InlineData("karim", "?scope=common&protocol=REST", new[] { "acme-geo" })]
    [InlineData("karim", "?state=divergences", new[] { "acme-orders" })]
    [InlineData("karim", "?scope=all&state=", new[] { "acme-admin", "acme-geo", "acme-legacy", "acme-orders", "acme-payments" })]
    [InlineData("karim", "?scope=common&state=divergences", new string[0])]
    [InlineData("lucas", "?scope=mine&state=divergences", new string[0])]
    public async Task Each_person_reads_the_APIs_of_the_scope_protocol_and_state_they_chose_and_the_protocol_filter_offers_every_protocol(
        string person, string filters, string[] listed)
    {
        using var host = new CatalogueHost(Realm(), LastPass);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = await SignedIn(host, person);

        using var response = await client.GetAsync(Catalogue + filters, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var catalogue = await ContractApiTest.Body(response);
        Assert.Equal(listed, Names(catalogue));
        Assert.Equal(["REST", "EVENT", "GRAPHQL", "GRPC"], catalogue.GetProperty("protocols").EnumerateArray().Select(protocol => protocol.GetString()));
    }

    [Fact]
    public async Task The_team_space_header_does_not_narrow_my_APIs_to_one_team()
    {
        using var host = new CatalogueHost(Realm(), LastPass);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = await SignedIn(host, "lucas");
        client.DefaultRequestHeaders.Add("Foundry-Team-Space", "checkout-team");

        using var response = await client.GetAsync(Catalogue + "?scope=mine", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["acme-payments"], Names(await ContractApiTest.Body(response)));
    }

    [Fact]
    public async Task A_scope_the_catalogue_does_not_offer_is_refused_400()
    {
        using var host = new CatalogueHost(Realm(), LastPass);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = await SignedIn(host, "karim");

        using var response = await client.GetAsync(Catalogue + "?scope=team", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_state_the_catalogue_does_not_offer_is_refused_400()
    {
        using var host = new CatalogueHost(Realm(), LastPass);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = await SignedIn(host, "karim");

        using var response = await client.GetAsync(Catalogue + "?state=conform", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(8, 8, false)]
    [InlineData(7 * 24 * 60, 7 * 24 * 60, false)]
    [InlineData(7 * 24 * 60 + 60, 7 * 24 * 60 + 60, true)]
    public async Task Microcks_stopped_the_last_APIs_verified_stay_listed_dated_by_their_pass_and_stale_beyond_seven_days_only(
        int minutesLater, long ageMinutes, bool stale)
    {
        using var host = new CatalogueHost(Realm(), LastPass + TimeSpan.FromMinutes(minutesLater));
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = await SignedIn(host, "karim");

        using var response = await client.GetAsync(Catalogue, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var catalogue = await ContractApiTest.Body(response);
        Assert.Equal(EveryApi, Names(catalogue));
        Assert.Equal(LastPass, catalogue.GetProperty("verifiedAt").GetDateTimeOffset());
        Assert.Equal((ageMinutes, stale), (catalogue.GetProperty("ageMinutes").GetInt64(), catalogue.GetProperty("stale").GetBoolean()));
    }

    private static List<string?> Names(JsonElement catalogue) =>
        [.. catalogue.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("name").GetString())];

    private string Realm() => new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/foundry").ToString();

    private async Task<HttpClient> SignedIn(CatalogueHost host, string person)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenOf(person));
        return client;
    }

    private async Task<string> TokenOf(string user)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "microcks-foundry",
            ["client_secret"] = "foundry-test-secret",
            ["username"] = user,
            ["password"] = user + "-password",
        });
        using var response = await Keycloak.PostAsync(new Uri(Realm() + "/protocol/openid-connect/token"), form, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("access_token").GetString()!;
    }

    /// <summary>
    /// The host with OIDC on, as the Helm chart starts it, the staleness threshold of the chart (<c>P7D</c>), its shared
    /// directory holding the document of the last pass, Microcks at an address where nothing answers, its clock at
    /// <paramref name="now"/>.
    /// </summary>
    private sealed class CatalogueHost(string realm, DateTimeOffset now) : WebApplicationFactory<Program>
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-catalogue-filters-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
            [
                Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")])).ObservedAs(Divergences(0, 0)),
                Entry("acme-orders", "1.2.0", ApiOwner.Of([new TeamSpaceId("orders-team")])).ObservedAs(Divergences(1, 3)),
                Entry("acme-admin", "1.0.0", ApiOwner.Of([new TeamSpaceId(AdministratorsGroup)])),
                Entry("acme-geo", "1.3.0", ApiOwner.Common()),
                Entry("acme-legacy", "1.0.0", ApiOwner.Unknown()),
            ], LastPass), cancellationToken);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("foundry:decisions:directory", decisions.FullName);
            builder.UseSetting("foundry:microcks:url", NothingListening());
            builder.UseSetting("foundry:microcks:timeout", "1s");
            builder.UseSetting("foundry:catalogue:stale-after", "P7D");
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", realm);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(now))));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        private static CatalogueEntry Entry(string name, string version, ApiOwner owner) =>
            new(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)));

        /// <summary>These divergences, none accepted, checked 40 minutes before the last pass (EP-001-S10).</summary>
        private static TrafficDivergences Divergences(int breaking, int nonBreaking) =>
            TrafficDivergences.Of(new DivergenceCounts(breaking, nonBreaking, 0), LastPass - TimeSpan.FromMinutes(40));

        /// <summary>The address of a Microcks that is stopped: a local port nothing listens on.</summary>
        private static string NothingListening()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return "http://127.0.0.1:" + port;
        }
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
