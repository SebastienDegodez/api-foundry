using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The examples reviewed and delivered of each API of the catalogue (EP-001-S07, FR-102, FR-104) against the shared Microcks
/// of the run: the walking skeleton, through the .NET host and its projection at start, which lists acme-payments and keeps
/// on its card the examples the delivered examples journal of payments-team holds (the reference journal of tests/Resources:
/// 12 reviewed by a person and merged, the last one on 2026-12-08, 3 the team rule accepted, one pull request open and one
/// closed without a merge), and <c>GET /api/portal/catalogue</c> read by checkout-team.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueReviewedExamplesApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string Claire = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-reviewed-examples-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Claire voit sur la carte d'acme-payments le compte de ses exemples relus et livrés, daté de la fusion du dernier
    [Fact]
    public async Task S1_Walking_skeleton_Claire_sees_on_the_card_of_acme_payments_the_count_of_its_reviewed_and_delivered_examples()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
        File.Copy(SharedInfrastructure.Simulation("reference/reviewed-examples/payments-team/delivered-examples.jsonl"),
            Path.Combine(team.FullName, "delivered-examples.jsonl"));
        using var host = new ReviewedExamplesHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName);
        using var client = host.CreateClient();

        var (status, acme) = await OnceCounted(client, "acme-payments", token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(acme.TryGetProperty("examples", out var examples), "each API of the catalogue carries its examples reviewed and delivered");
        Assert.Equal(["deliveredAt", "reviewed", "verified", "verifiedAt"], examples.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(12, examples.GetProperty("reviewed").GetInt32());
        Assert.Equal(new DateTimeOffset(2026, 12, 8, 16, 30, 0, TimeSpan.Zero), examples.GetProperty("deliveredAt").GetDateTimeOffset());
    }

    /// <summary>
    /// The card of this API once the projection at start counted its examples, or as it last answered when the patience of
    /// the test runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Api)> OnceCounted(HttpClient client, string name, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Api) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Claire);
            using var response = await client.SendAsync(request, token);
            var body = await ContractApiTest.Body(response);
            var card = response.StatusCode == HttpStatusCode.OK && body.TryGetProperty("apis", out var apis)
                ? apis.EnumerateArray().Where(api => api.GetProperty("name").GetString() == name).Select(api => (JsonElement?)api).FirstOrDefault()
                : null;
            if (card is { } listed)
            {
                answer = (response.StatusCode, listed);
                if (listed.TryGetProperty("examples", out var examples) && examples.TryGetProperty("reviewed", out var reviewed)
                    && reviewed.ValueKind == JsonValueKind.Number && reviewed.GetInt32() > 0)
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
    /// folder the one holding the journal of payments-team; its clock fixed at 2026-12-12 10:00 UTC.
    /// </summary>
    private sealed class ReviewedExamplesHost(string url, string directory) : FoundryHost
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
