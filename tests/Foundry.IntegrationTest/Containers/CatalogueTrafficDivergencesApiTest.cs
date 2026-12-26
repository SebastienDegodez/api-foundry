using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Traffic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The dated contract / traffic divergences on each card of the catalogue (EP-001-S10, FR-102, NFR-03) against the shared
/// Microcks of the run: the walking skeleton, through the .NET host and its projection at start, which reads the traffic
/// counts a replica of payments-team kept in the shared directory (tests/Resources, the hour of 08:00 UTC, no divergence),
/// and <c>GET /api/portal/catalogue</c> read by checkout-team at 10:00 UTC; then AC-02 end to end, a replica that counts in
/// OTLP the call of refunds.create that carried orderId ord_7Kp2 and amount 2500, its projection that sums them and
/// counts their divergences into the catalogue, which shows them without a value of the traffic.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueTrafficDivergencesApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string Karim = "checkout-team";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-catalogue-divergences-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Karim voit sur la carte d'une API sans écart un fait daté, jamais un verdict
    [Fact]
    public async Task S1_Walking_skeleton_Karim_sees_on_the_card_of_an_API_without_divergence_a_dated_fact()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0.yaml"));
        var counts = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team", "traffic-counts"));
        File.Copy(SharedInfrastructure.Simulation("reference/api-catalogue/traffic-counts/payments-team/replica-0.json"), Path.Combine(counts.FullName, "replica-0.json"));
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName);
        using var client = host.CreateClient();
        await OnceProjected(client, "acme-payments", token);

        using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var acme = Assert.Single((await ContractApiTest.Body(response)).GetProperty("apis").EnumerateArray(), api => api.GetProperty("name").GetString() == "acme-payments");
        Assert.True(acme.TryGetProperty("divergences", out var divergences), "each API of the catalogue carries its contract / traffic divergences");
        Assert.Equal(JsonValueKind.Object, divergences.ValueKind);
        Assert.Equal(
            ["accepted", "ageMinutes", "breaking", "checkedAt", "nonBreaking"],
            divergences.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(((int?)0, (int?)0), (Number(divergences, "breaking"), Number(divergences, "nonBreaking")));
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero), divergences.GetProperty("checkedAt").GetDateTimeOffset());
        Assert.Equal(120, divergences.GetProperty("ageMinutes").GetInt64());
    }

    // AC-02: a value the traffic carried never reaches the catalogue, which shows the divergence it made counted.
    [Fact]
    public async Task S2_The_catalogue_shows_the_divergences_counted_from_the_traffic_and_never_a_value_it_carried()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0-metadata.yaml"));
        using var replica = new CountsReplica(
            infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName, new ManualClock(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero)));
        await replica.ReceiveAsync(1, "{\"paymentId\":\"pay_31Fz9c\",\"amount\":2500,\"orderId\":\"ord_7Kp2\"}", string.Empty, token);
        Assert.Equal(1, CountsReplica.CallsOf(await replica.OperationOnceCountedAsync("POST /refunds", 1, token)));

        var text = await OnceObserved(replica, "acme-payments", token);

        var acme = Assert.Single(JsonDocument.Parse(text).RootElement.GetProperty("apis").EnumerateArray(), api => api.GetProperty("name").GetString() == "acme-payments");
        var divergences = acme.GetProperty("divergences");
        Assert.Equal(((int?)0, (int?)1, (int?)0), (Number(divergences, "breaking"), Number(divergences, "nonBreaking"), Number(divergences, "accepted")));
        Assert.DoesNotContain("ord_7Kp2", text, StringComparison.Ordinal);
        Assert.DoesNotContain(Leaves(JsonDocument.Parse(text).RootElement), leaf => leaf == "2500");
    }

    /// <summary>
    /// The catalogue as the replica answers it once the card of this API dates its divergences, moving the clock of the
    /// replica ten minutes at a time (a pass of the projection each), or as it is after the patience.
    /// </summary>
    private static async Task<string> OnceObserved(CountsReplica replica, string name, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            var text = await replica.TextAsync(Catalogue, token);
            var observed = JsonDocument.Parse(text).RootElement.GetProperty("apis").EnumerateArray()
                .Any(api => api.GetProperty("name").GetString() == name && api.GetProperty("divergences").GetProperty("checkedAt").ValueKind == JsonValueKind.String);
            if (observed || DateTimeOffset.UtcNow > deadline)
            {
                return text;
            }
            replica.Clock.MoveTo(replica.Clock.GetUtcNow() + TimeSpan.FromMinutes(10));
            await Task.Delay(TimeSpan.FromMilliseconds(300), token);
        }
    }

    /// <summary>Every text and number a JSON document holds.</summary>
    private static IEnumerable<string> Leaves(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(property => Leaves(property.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Leaves),
        JsonValueKind.String => [element.GetString() ?? string.Empty],
        JsonValueKind.Number => [element.GetRawText()],
        _ => [],
    };

    private static int? Number(JsonElement divergences, string field) =>
        divergences.GetProperty(field).ValueKind == JsonValueKind.Number ? divergences.GetProperty(field).GetInt32() : null;

    /// <summary>Waits until the projection at start of the host lists this API, or the patience of the test runs out.</summary>
    private static async Task OnceProjected(HttpClient client, string name, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Karim);
            using var response = await client.SendAsync(request, token);
            var listed = response.StatusCode == HttpStatusCode.OK && (await ContractApiTest.Body(response)).TryGetProperty("apis", out var apis)
                ? apis.EnumerateArray().Select(api => api.GetProperty("name").GetString()).ToList()
                : [];
            if (listed.Contains(name))
            {
                return;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, its shared directory the one holding the counts of the replica of
    /// payments-team; its clock fixed at 2026-12-09 10:00 UTC, two hours after the hour of the counts.
    /// </summary>
    private sealed class CatalogueHost(string url, string directory) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["acme-payments"] = "payments-team" };

        private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = directory,
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
