using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The examples verified in Microcks (EP-001-S13, FR-102, FR-104) against the shared Microcks of the run: the walking
/// skeleton, through the .NET host and its projection at start. The shared Microcks imported acme-payments 2.3.0 with
/// « refund-25-eur » on refunds.create, which the delivered examples journal of payments-team holds, reviewed by Inès and
/// merged; a team's CI replayed it with success against Microcks' own mocks. One pass of the projection reads that test in
/// Microcks first, then keeps the examples of each API with their last test, and
/// <c>GET /api/portal/apis/{name}/operations/{operation}</c>, read by Claire of payments-team, serves « refund-25-eur » verified.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueVerifiedExamplesApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private const string Claire = "payments-team";
    private const string Example = "refund-25-eur";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-verified-examples-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Claire voit refund-25-eur rejoué dans Microcks le 2026-12-08 et « vérifié » sur la page de refunds.create
    [Fact]
    public async Task S1_Walking_skeleton_Claire_sees_refund_25_eur_verified_on_the_page_of_refunds_create()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/verified-examples/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(microcks)
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        await new MicrocksLaunchedTests(microcks)
            .LaunchAsync("acme-payments:2.3.0", MicrocksLaunchedTests.ItsOwnMocks + "acme-payments/2.3.0", ["POST /refunds"], token);
        var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
        File.Copy(SharedInfrastructure.Simulation("reference/verified-examples/payments-team/delivered-examples.jsonl"),
            Path.Combine(team.FullName, "delivered-examples.jsonl"));
        using var host = new VerifiedExamplesHost(microcks.ToString().TrimEnd('/'), shared.FullName);
        using var client = host.CreateClient();

        var (status, example) = await OnceVerified(client, token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(JsonValueKind.Object, example.ValueKind);
        Assert.True(example.TryGetProperty("verified", out var verified), "each example of the page says whether it is verified: " + example);
        Assert.True(example.TryGetProperty("lastTest", out var lastTest), "each example of the page carries its last test in Microcks: " + example);
        Assert.True(lastTest.ValueKind == JsonValueKind.Object, "the projection kept no last test of « refund-25-eur »: " + example);
        Assert.Equal(["at", "outcome"], lastTest.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal("passed", lastTest.GetProperty("outcome").GetString());
        Assert.True(verified.GetBoolean(), "« refund-25-eur », reviewed by Inès and replayed with success, is not « vérifié »: " + example);
    }

    /// <summary>
    /// « refund-25-eur » on the page of refunds.create once a pass of the projection kept it verified, or as the page last
    /// served it when the patience of the test runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Example)> OnceVerified(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Example) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, RefundsCreate, Claire);
            using var response = await client.SendAsync(request, token);
            var body = await ContractApiTest.Body(response);
            var shown = response.StatusCode == HttpStatusCode.OK && body.TryGetProperty("operation", out var operation) && operation.ValueKind == JsonValueKind.Object
                && operation.TryGetProperty("examples", out var examples) && examples.TryGetProperty("reviewed", out var reviewed)
                ? reviewed.EnumerateArray().Where(item => item.GetProperty("example").GetString() == Example).Select(item => (JsonElement?)item).FirstOrDefault()
                : null;
            if (shown is { } found)
            {
                answer = (response.StatusCode, found);
                if (found.TryGetProperty("verified", out var verified) && verified.ValueKind == JsonValueKind.True)
                {
                    return answer;
                }
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
        return answer;
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team, its shared
    /// folder the one holding the journal of payments-team; its clock fixed at 2026-12-09 10:00 UTC.
    /// </summary>
    private sealed class VerifiedExamplesHost(string url, string directory) : FoundryHost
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
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts",
            ["foundry.decisions.directory"] = directory,
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
