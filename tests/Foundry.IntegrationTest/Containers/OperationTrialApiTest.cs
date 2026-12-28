using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Foundry.Application.Shared;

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

    // Walking skeleton of S1_Claire lit la requête et la réponse 201 de l'exemple « remboursement-partiel » de refunds.create
    // (EP-001-S22): each reviewed example of the page carries its request and its response as Microcks imported them; one
    // the team's rule accepted carries none.
    [Fact]
    public async Task Each_reviewed_example_of_refunds_create_carries_its_request_and_its_response()
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(null, token);
        using var client = host.CreateClient();

        var page = await OnceReviewed(client, token);

        var examples = page.Operation.GetProperty("examples");
        var nominal = examples.GetProperty("reviewed").EnumerateArray().Single(example => example.GetProperty("example").GetString() == "remboursement-nominal");
        var exchange = nominal.GetProperty("exchange");
        Assert.Equal(["request", "response", "status"], exchange.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal("EUR", JsonDocument.Parse(exchange.GetProperty("request").GetString()!).RootElement.GetProperty("currency").GetString());
        Assert.Equal("201", exchange.GetProperty("status").GetString());
        Assert.Equal("rf_1042", JsonDocument.Parse(exchange.GetProperty("response").GetString()!).RootElement.GetProperty("id").GetString());
        var automatic = examples.GetProperty("automatic").EnumerateArray().Single(example => example.GetProperty("example").GetString() == "remboursement-partiel");
        Assert.False(automatic.TryGetProperty("exchange", out var none) && none.ValueKind != JsonValueKind.Null, "an example of the team's rule carries no request nor response");
    }

    // The relay of the trial by the server to the mock of acme-payments in the shared Microcks: its answer as it is, whatever its status.
    [Theory]
    [InlineData("remboursement-nominal", 201, "id", "rf_1042")]
    [InlineData("devise-inconnue", 422, "error", "unsupported_currency")]
    public async Task Karim_tries_a_reviewed_example_of_refunds_create_and_gets_the_answer_of_the_mock_as_it_is(string example, int status, string field, string value)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(null, token);
        using var client = host.CreateClient();
        await OnceReviewed(client, token);

        using var request = ContractApiTest.Request(HttpMethod.Post, RefundsCreate + "/examples/" + example + "/try", Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answer = await ContractApiTest.Body(response);
        Assert.Equal(["body", "mediaType", "status"], answer.EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
        Assert.Equal((status, "application/json"), (answer.GetProperty("status").GetInt32(), answer.GetProperty("mediaType").GetString()));
        Assert.Equal(value, JsonDocument.Parse(answer.GetProperty("body").GetString()!).RootElement.GetProperty(field).GetString());
    }

    // P1.5: the values Karim writes reach the mock of acme-payments, whose answer comes back as it is.
    [Theory]
    [InlineData("""{"paymentId":"pay_9","amount":1,"currency":"XYZ"}""", 422, "unsupported_currency")]
    [InlineData("""{"paymentId":"pay_9","amount":"abc","currency":"EUR"}""", 201, "rf_1042")]
    public async Task Karim_tries_a_reviewed_example_with_his_own_values_and_gets_the_answer_of_the_mock(string body, int status, string said)
    {
        var (code, answer) = await TriedWithAsync(new { body });

        Assert.Equal((HttpStatusCode.OK, status), (code, answer.GetProperty("status").GetInt32()));
        Assert.Contains(said, answer.GetProperty("body").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_value_that_has_no_place_in_the_operation_and_a_body_too_long_are_refused()
    {
        var (host, refused) = await TriedWithAsync(new { path = new Dictionary<string, string> { ["host"] = "recette.acme" }, query = (object?)null });
        var (query, unknown) = await TriedWithAsync(new { query = new[] { new { name = "cible", value = "recette" } } });
        var (nothing, _) = await TriedWithAsync(new { query = new object?[] { null } });
        var (length, tooLong) = await TriedWithAsync(new { body = new string('x', 256 * 1024 + 1) });

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TrialValueRefused", """["host"]"""), (host, refused.GetProperty("reason").GetString(), refused.GetProperty("parameters").GetRawText()));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, """["cible"]"""), (query, unknown.GetProperty("parameters").GetRawText()));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, nothing);
        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "TrialBodyTooLong", """["256"]"""), (length, tooLong.GetProperty("reason").GetString(), tooLong.GetProperty("parameters").GetRawText()));
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> TriedWithAsync(object changes)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(null, token);
        using var client = host.CreateClient();
        await OnceReviewed(client, token);
        using var request = ContractApiTest.Request(HttpMethod.Post, RefundsCreate + "/examples/remboursement-nominal/try", Karim);
        request.Content = JsonContent.Create(changes);
        using var response = await client.SendAsync(request, token);
        return (response.StatusCode, await ContractApiTest.Body(response));
    }

    // An example the page does not offer (the team's rule accepted it, never reviewed; or none of that name) is refused: nothing is sent.
    [Theory]
    [InlineData("remboursement-partiel")]
    [InlineData("remboursement-inconnu")]
    public async Task An_example_the_page_does_not_offer_for_the_trial_is_refused(string example)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(null, token);
        using var client = host.CreateClient();
        await OnceReviewed(client, token);

        using var request = ContractApiTest.Request(HttpMethod.Post, RefundsCreate + "/examples/" + example + "/try", Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("ExampleNotTryable", (await ContractApiTest.Body(response)).GetProperty("reason").GetString());
    }

    // AC-03: the mock out of reach (the Microcks the server relays the trial to, where nothing listens) is a bare 502, no answer invented.
    [Fact]
    public async Task The_mock_out_of_reach_is_a_bare_502_and_no_answer()
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(NothingListening(), token);
        using var client = host.CreateClient();
        await OnceReviewed(client, token);

        using var request = ContractApiTest.Request(HttpMethod.Post, RefundsCreate + "/examples/remboursement-nominal/try", Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync(token));
    }

    /// <summary>
    /// The host started on acme-payments imported in the shared Microcks and the journal of payments-team, the trial relayed
    /// to the Microcks at <paramref name="trial"/> when given, else to the shared one.
    /// </summary>
    private async Task<OperationTrialHost> StartedAsync(Uri? trial, CancellationToken token)
    {
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
        File.Copy(SharedInfrastructure.Simulation("reference/mock-trial/payments-team/delivered-examples.jsonl"),
            Path.Combine(team.FullName, "delivered-examples.jsonl"), overwrite: true);
        return new OperationTrialHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName) { Trial = trial };
    }

    private static Uri NothingListening()
    {
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return new Uri("http://127.0.0.1:" + port);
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
        /// <summary>The Microcks the server relays the trial to, in place of <c>foundry.microcks.url</c>; none keeps it.</summary>
        public Uri? Trial { get; init; }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass)));
                if (Trial is { } trial)
                {
                    services.Replace(ServiceDescriptor.Singleton(provider => new TryExampleOnMockUseCase(
                        provider.GetRequiredService<IKeptCatalogueGateway>(), provider.GetRequiredService<IKeptApiOperationsGateway>(), trial,
                        provider.GetRequiredService<IMicrocksMocksGateway>(), provider.GetRequiredService<IUserAuthorization>())));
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
