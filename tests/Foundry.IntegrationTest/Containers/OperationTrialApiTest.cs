using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The trial of an operation on the mock of its API from its page (EP-001-S08, FR-104, FR-105) against the shared Microcks
/// of the run: the walking skeleton, through the .NET host and its projection at start, which lists acme-payments, keeps
/// the examples the delivered examples journal of payments-team holds (« remboursement-nominal » and « devise-inconnue »
/// reviewed by Inès on 2027-01-05, « remboursement-partiel » accepted by the team's rule) and, beside the operations of
/// acme-payments, the request of each example Microcks imported from its contract of test, and
/// <c>GET /api/portal/apis/{name}/operations/{operation}</c> read by checkout-team.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OperationTrialApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-operation-trial-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Karim ne voit proposer pour l'essai de refunds.create que l'exemple relu, jamais celui marqué « non relu »
    [Fact]
    public async Task S1_Walking_skeleton_Karim_is_offered_for_the_trial_of_refunds_create_the_reviewed_example()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
        File.Copy(SharedInfrastructure.Simulation("reference/mock-trial/payments-team/delivered-examples.jsonl"),
            Path.Combine(team.FullName, "delivered-examples.jsonl"));
        using var host = new OperationTrialHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName);
        using var client = host.CreateClient();

        var page = await OnceReviewed(client, token);

        Assert.Equal(HttpStatusCode.OK, page.Status);
        Assert.True(page.Operation.TryGetProperty("trial", out var trial), "the page of an operation carries its trial on the mock");
        Assert.Equal(JsonValueKind.Object, trial.ValueKind);
        Assert.Equal(["examples", "target"], trial.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        var offered = trial.GetProperty("examples").EnumerateArray().Select(example => example.GetProperty("example").GetString()).ToList();
        Assert.Contains("remboursement-nominal", offered);
        Assert.DoesNotContain("remboursement-partiel", offered);
    }

    /// <summary>
    /// The operation of the page of refunds.create once the projection at start kept its reviewed examples, or as it last
    /// answered when the patience of the test runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Operation)> OnceReviewed(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Operation) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, RefundsCreate, Karim);
            using var response = await client.SendAsync(request, token);
            var body = await ContractApiTest.Body(response);
            if (response.StatusCode == HttpStatusCode.OK && body.TryGetProperty("operation", out var operation) && operation.ValueKind == JsonValueKind.Object)
            {
                answer = (response.StatusCode, operation);
                if (operation.TryGetProperty("examples", out var examples) && examples.TryGetProperty("reviewed", out var reviewed)
                    && reviewed.ValueKind == JsonValueKind.Array && reviewed.GetArrayLength() > 0)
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
    /// folder the one holding the journal of payments-team; its clock fixed at 2027-01-06 10:00 UTC.
    /// </summary>
    private sealed class OperationTrialHost(string url, string directory) : FoundryHost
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
