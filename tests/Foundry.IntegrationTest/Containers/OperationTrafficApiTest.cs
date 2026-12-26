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
/// The calls of recette traffic of each field on the page of an operation (EP-001-S11, FR-103, NFR-02, NFR-03) against the
/// shared Microcks of the run: the walking skeleton, through the .NET host and its projection at start, which describes
/// acme-payments and reads the traffic counts a replica of payments-team kept in the shared directory (tests/Resources, the
/// hour of 07:00 UTC: refunds.create called 1 284 times, reason in 1 102 of them), and
/// <c>GET /api/portal/apis/{name}/operations/{operation}</c> read by checkout-team; then a replica of payments-team that
/// receives a call of recette on its OTLP receiver, whose values never reach the page nor the document the pass keeps.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OperationTrafficApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-operation-traffic-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Karim voit pour chaque champ de refunds.create le nombre d'appels de recette où il apparaît, sur le total, daté
    [Fact]
    public async Task S1_Walking_skeleton_Karim_sees_for_each_field_of_refunds_create_the_calls_it_appears_in_out_of_the_total()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        var counts = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team", "traffic-counts"));
        File.Copy(SharedInfrastructure.Simulation("reference/operation-traffic/traffic-counts/payments-team/replica-0.json"), Path.Combine(counts.FullName, "replica-0.json"));
        using var host = new OperationTrafficHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName);
        using var client = host.CreateClient();

        var page = await OnceDescribed(client, RefundsCreate, token);

        Assert.Equal(HttpStatusCode.OK, page.Status);
        Assert.True(page.Body.GetProperty("operation").TryGetProperty("traffic", out var traffic), "the operation asked carries the traffic counted of it");
        Assert.Equal(JsonValueKind.Object, traffic.ValueKind);
        Assert.Equal(
            ["ageMinutes", "calls", "consumers", "countedAt", "fields", "observed", "stale", "unidentified"],
            traffic.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(1284, traffic.GetProperty("calls").GetInt32());
        Assert.Equal(1102, Assert.Single(traffic.GetProperty("fields").EnumerateArray(), field => field.GetProperty("name").GetString() == "reason")
            .GetProperty("calls").GetInt32());
    }

    // AC-02: a value the recette traffic carried never reaches the page of the operation, nor the document the pass keeps.
    [Fact]
    public async Task S2_Karim_reads_the_calls_of_paymentId_and_never_a_value_the_recette_traffic_carried()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        // The label that binds the flow refunds-svc of the replica to acme-payments 2.3.0 (E2.4).
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0-metadata.yaml"));
        using var replica = new CountsReplica(
            infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName, new ManualClock(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero)));
        await replica.ReceiveAsync(1, "{\"paymentId\":\"pay_8F3K2Q\",\"amount\":4990,\"reason\":\"colis jamais livré\"}", string.Empty, token);
        Assert.Equal(1, CountsReplica.CallsOf(await replica.OperationOnceCountedAsync("POST /refunds", 1, token)));

        var text = await OnceCounted(replica, RefundsCreate, token);

        var traffic = JsonDocument.Parse(text).RootElement.GetProperty("operation").GetProperty("traffic");
        Assert.Equal(1, Assert.Single(traffic.GetProperty("fields").EnumerateArray(), field => field.GetProperty("name").GetString() == "paymentId")
            .GetProperty("calls").GetInt32());
        var documents = new List<string>();
        // A pass writes <document>.json.<guid>.tmp and then renames it: only the documents it kept are read, never a file it is writing.
        foreach (var document in Directory.EnumerateFiles(Path.Combine(shared.FullName, ".catalogue", "operations"))
            .Where(path => path.EndsWith(".json", StringComparison.Ordinal)))
        {
            documents.Add(await ReadBetweenPasses(document, token));
        }

        foreach (var value in new[] { "pay_8F3K2Q", "4990", "colis jamais livré" })
        {
            Assert.DoesNotContain(value, text, StringComparison.Ordinal);
            Assert.DoesNotContain(documents, document => document.Contains(value, StringComparison.Ordinal));
        }
    }

    /// <summary>A document the projection keeps, read once no pass of the projection holds it.</summary>
    private static async Task<string> ReadBetweenPasses(string document, CancellationToken token)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await File.ReadAllTextAsync(document, token);
            }
            catch (IOException) when (attempt < 40)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50), token);
            }
        }
    }

    /// <summary>
    /// The page of the operation as the replica answers it once it shows a call counted, moving the clock of the replica ten
    /// minutes at a time (a pass of the projection each), or as it is after the patience.
    /// </summary>
    private static async Task<string> OnceCounted(CountsReplica replica, string path, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            var text = await replica.TextAsync(path, token);
            var counted = JsonDocument.Parse(text).RootElement.TryGetProperty("operation", out var operation)
                && operation.ValueKind == JsonValueKind.Object
                && operation.TryGetProperty("traffic", out var traffic) && traffic.ValueKind == JsonValueKind.Object
                && traffic.GetProperty("calls").GetInt32() > 0;
            if (counted || DateTimeOffset.UtcNow > deadline)
            {
                return text;
            }
            replica.Clock.MoveTo(replica.Clock.GetUtcNow() + TimeSpan.FromMinutes(10));
            await Task.Delay(TimeSpan.FromMilliseconds(300), token);
        }
    }

    /// <summary>
    /// The page once the projection at start described the operation, or as it last answered when the patience of the test
    /// runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Body)> OnceDescribed(HttpClient client, string path, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Body) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, path, Karim);
            using var response = await client.SendAsync(request, token);
            answer = (response.StatusCode, await ContractApiTest.Body(response));
            if (answer.Status == HttpStatusCode.OK && answer.Body.TryGetProperty("operation", out var operation)
                && operation.ValueKind == JsonValueKind.Object && operation.GetProperty("fields").GetArrayLength() > 0)
            {
                return answer;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
        return answer;
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team, its shared
    /// directory the one holding the counts of the replica of payments-team; its clock fixed at the pass of 2026-12-09 at
    /// 08:30 UTC.
    /// </summary>
    private sealed class OperationTrafficHost(string url, string directory) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["acme-payments"] = "payments-team" };

        private static readonly DateTimeOffset Pass = new(2026, 12, 9, 8, 30, 0, TimeSpan.Zero);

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
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts",
            ["foundry.decisions.directory"] = directory,
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
