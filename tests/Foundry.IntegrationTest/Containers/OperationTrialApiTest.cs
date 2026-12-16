using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105) against the shared Microcks of the run: the
/// walking skeleton, through the .NET host and its projection at start, which lists acme-payments from the test contract of
/// tests/Resources/reference/mock-trial (its examples « remboursement-nominal », « devise-inconnue » and
/// « remboursement-partiel », imported by Microcks with their requests), keeps the requests of the examples the delivered
/// examples journal of payments-team gives as reviewed (« remboursement-nominal », relu par Inès le 2027-01-05; never
/// « remboursement-partiel », accepted by the team rule), and <c>GET /api/portal/apis/{name}/operations/{operation}</c>
/// read by checkout-team.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OperationTrialApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private const string Karim = "checkout-team";
    private const string Contract = "acme-payments-2.3.0.yaml";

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
        try
        {
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/" + Contract), Contract);
            await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
                .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/" + Contract, "acme-payments", "2.3.0", cancellation: token);
            var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
            File.Copy(SharedInfrastructure.Simulation("reference/mock-trial/payments-team/delivered-examples.jsonl"),
                Path.Combine(team.FullName, "delivered-examples.jsonl"));
            using var host = new OperationTrialHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName);
            using var client = host.CreateClient();

            var (status, page) = await OnceTryable(client, token);

            Assert.Equal(HttpStatusCode.OK, status);
            var operation = page.GetProperty("operation");
            Assert.True(operation.TryGetProperty("trial", out var trial), "the page of an operation carries its trial on the mock");
            Assert.Equal(JsonValueKind.Object, trial.ValueKind);
            Assert.Equal(["examples", "target"], trial.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
            Assert.Contains("remboursement-nominal", trial.GetProperty("examples").EnumerateArray().Select(example => example.GetProperty("example").GetString()));
        }
        finally
        {
            // The other tests of the run read acme-payments from its reference contract, without the examples of the trial.
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/" + Contract), Contract);
        }
    }

    /// <summary>
    /// The page of refunds.create once the projection at start kept an example to try, or as it last answered when the
    /// patience of the test runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Page)> OnceTryable(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Page) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, RefundsCreate, Karim);
            using var response = await client.SendAsync(request, token);
            answer = (response.StatusCode, await ContractApiTest.Body(response));
            if (answer.Status == HttpStatusCode.OK && answer.Page.TryGetProperty("operation", out var operation)
                && operation.ValueKind == JsonValueKind.Object && operation.TryGetProperty("trial", out var trial)
                && trial.ValueKind == JsonValueKind.Object && trial.TryGetProperty("examples", out var examples)
                && examples.ValueKind == JsonValueKind.Array && examples.GetArrayLength() > 0)
            {
                return answer;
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
