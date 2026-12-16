using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The trial of an operation on the mock of its API from its page (EP-001-S08, FR-104, FR-105) against the shared Microcks of
/// the run: the walking skeleton, through the .NET host and its projection at start, which lists acme-payments, keeps the
/// operations its contract describes and the examples the delivered examples journal of payments-team holds (the reference
/// journal of tests/Resources/reference/mock-trial: « remboursement-nominal » and « devise-inconnue » reviewed by Inès on
/// 2027-01-05, « remboursement-partiel » accepted by the team rule), with the request of each reviewed example Microcks
/// imported from the contract of acme-payments, and <c>GET /api/portal/apis/{name}/operations/{operation}</c> read by
/// checkout-team.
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
        using var host = await HostAsync(token);
        using var client = host.CreateClient();

        var page = await OnceProjected(client, token);

        Assert.Equal(HttpStatusCode.OK, page.Status);
        var operation = page.Body.GetProperty("operation");
        Assert.True(operation.TryGetProperty("trial", out var trial) && trial.ValueKind == JsonValueKind.Object,
            "the page of refunds.create carries its trial on the mock of acme-payments");
        Assert.Equal(["examples", "target"], trial.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Contains("remboursement-nominal", trial.GetProperty("examples").EnumerateArray().Select(example => example.GetProperty("example").GetString()));
    }

    // S3_Karim essaie refunds.create et lit la réponse du mock telle quelle, quel que soit son statut
    [Theory]
    [InlineData("remboursement-nominal", 201, """{"id":"rf_1042","status":"pending"}""")]
    [InlineData("devise-inconnue", 422, """{"error":"unsupported_currency"}""")]
    public async Task S3_Karim_tries_refunds_create_and_reads_the_answer_of_the_mock_as_it_is(string example, int status, string body)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await HostAsync(token);
        using var client = host.CreateClient();
        await OnceProjected(client, token);

        using var request = ContractApiTest.Request(HttpMethod.Post, Trial(example), Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answer = await ContractApiTest.Body(response);
        Assert.Equal((status, "application/json", body),
            (answer.GetProperty("status").GetInt32(), answer.GetProperty("mediaType").GetString(), answer.GetProperty("body").GetString()));
    }

    [Fact]
    public async Task An_example_the_team_rule_accepted_is_not_tried()
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await HostAsync(token);
        using var client = host.CreateClient();
        await OnceProjected(client, token);

        using var request = ContractApiTest.Request(HttpMethod.Post, Trial("remboursement-partiel"), Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("ExampleNotTryable", (await ContractApiTest.Body(response)).GetProperty("reason").GetString());
    }

    // S4_Karim lit « mock injoignable » quand le mock ne répond pas, et aucune réponse
    [Fact]
    public async Task S4_A_mock_that_does_not_answer_is_a_bad_gateway_without_body()
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await HostAsync(token, mocks: new Uri("http://127.0.0.1:" + ClosedPort()));
        using var client = host.CreateClient();
        await OnceProjected(client, token);

        using var request = ContractApiTest.Request(HttpMethod.Post, Trial("remboursement-nominal"), Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync(token));
    }

    private static string Trial(string example) => RefundsCreate + "/examples/" + example + "/try";

    /// <summary>
    /// The host once acme-payments is imported in the shared Microcks, declared from its repository, and the journal of
    /// payments-team in its shared folder; the trial sent to the mocks at <paramref name="mocks"/> when given, a Microcks
    /// where nothing listens, else to the one of the run.
    /// </summary>
    private async Task<OperationTrialHost> HostAsync(CancellationToken token, Uri? mocks = null)
    {
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
        File.Copy(SharedInfrastructure.Simulation("reference/mock-trial/payments-team/delivered-examples.jsonl"),
            Path.Combine(team.FullName, "delivered-examples.jsonl"), overwrite: true);
        return new OperationTrialHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName, mocks);
    }

    /// <summary>A port of the loopback interface where nothing listens any more.</summary>
    private static int ClosedPort()
    {
        var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        return port;
    }

    /// <summary>
    /// The page of refunds.create once the projection at start kept its operations, its reviewed examples and their requests, or
    /// as it last answered when the patience of the test runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Body)> OnceProjected(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Body) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, RefundsCreate, Karim);
            using var response = await client.SendAsync(request, token);
            answer = (response.StatusCode, await ContractApiTest.Body(response));
            if (answer.Status == HttpStatusCode.OK && answer.Body.TryGetProperty("operation", out var operation) && operation.ValueKind == JsonValueKind.Object
                && operation.GetProperty("examples").GetProperty("reviewed").GetArrayLength() > 0
                && operation.TryGetProperty("trial", out var trial) && trial.ValueKind == JsonValueKind.Object
                && trial.GetProperty("examples").GetArrayLength() > 0)
            {
                return answer;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
        return answer;
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team, its shared
    /// folder the one holding the journal of payments-team; its clock fixed at 2027-01-06 10:00 UTC; the trial sent to the
    /// Microcks at <paramref name="mocks"/> when given.
    /// </summary>
    private sealed class OperationTrialHost(string url, string directory, Uri? mocks) : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass)));
                if (mocks is not null)
                {
                    services.Replace(ServiceDescriptor.Singleton(provider => new TryExampleOnMockUseCase(
                        provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptApiOperationsGateway>(),
                        mocks, provider.GetRequiredService<IMicrocksMocksGateway>())));
                }
            });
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
