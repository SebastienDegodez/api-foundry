using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The page of an operation of the portal (EP-001-S04, FR-103, FR-105, NFR-03) against the shared Microcks of the run: the
/// walking skeleton, through the .NET host, its projection at start, which lists acme-payments and keeps the operations its
/// contract describes, and <c>GET /api/portal/apis/{name}/operations/{operation}</c> read by checkout-team.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ApiOperationPageApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 40, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Karim lit les champs de refunds.create, leur type en français et les règles du contrat
    [Fact]
    public async Task S1_Walking_skeleton_Karim_reads_the_fields_of_refunds_create_their_type_and_the_rules_of_the_contract()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new OperationPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var page = await OnceDescribed(client, RefundsCreate, token);

        Assert.Equal(HttpStatusCode.OK, page.Status);
        Assert.Equal(
            ["audit", "divergences", "downloadable", "examples", "importedAt", "mockUrl", "name", "operation", "operations", "owner", "protocol", "repository", "stale", "traffic", "verifiedAt", "version"],
            page.Body.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal("acme/payments-contracts", page.Body.GetProperty("repository").GetString());
        var operation = page.Body.GetProperty("operation");
        Assert.Equal(JsonValueKind.Object, operation.ValueKind);
        Assert.Equal(["201"], operation.GetProperty("responses").EnumerateArray().Select(status => status.GetString()));
        Assert.Contains("paymentId", operation.GetProperty("fields").EnumerateArray().Select(field => field.GetProperty("name").GetString()));
    }

    /// <summary>
    /// AC-02, AC-05, AC-06 through the host: Microcks stopped (a dead address) and the clock beyond the threshold, a second
    /// host on the same shared folder still reads the page the last pass kept, « ancienne », with the address of the mock
    /// in the Microcks the browser reaches (<c>foundry.microcks.console-url</c>); an operation the version in force does not
    /// hold is refused 404 in French; the page of the API lists its operations without asking one.
    /// </summary>
    [Fact]
    public async Task The_page_kept_by_the_last_pass_stays_readable_Microcks_stopped_stale_beyond_the_threshold_and_refuses_an_unknown_operation()
    {
        var token = TestContext.Current.CancellationToken;
        var decisions = Directory.CreateTempSubdirectory("foundry-decisions-").FullName;
        try
        {
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
            await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
                .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
            using (var projecting = new OperationPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), decisions))
            {
                using var first = projecting.CreateClient();
                Assert.Equal(HttpStatusCode.OK, (await OnceDescribed(first, RefundsCreate, token)).Status);
            }

            using var stopped = new OperationPageHost("http://127.0.0.1:9", decisions, Pass.AddDays(7).AddHours(1), "https://microcks.acme.internal/");
            using var client = stopped.CreateClient();

            var page = await Answer(client, RefundsCreate, token);
            Assert.Equal(HttpStatusCode.OK, page.Status);
            Assert.Equal((true, Pass, "https://microcks.acme.internal/rest/acme-payments/2.3.0"),
                (page.Body.GetProperty("stale").GetBoolean(), page.Body.GetProperty("verifiedAt").GetDateTimeOffset(), page.Body.GetProperty("mockUrl").GetString()));
            Assert.Equal("https://microcks.acme.internal/#/services/acme-payments:2.3.0?operation=" + Uri.EscapeDataString(page.Body.GetProperty("operation").GetProperty("key").GetString()!),
                page.Body.GetProperty("operation").GetProperty("microcksUrl").GetString());
            Assert.Contains("amount", page.Body.GetProperty("operation").GetProperty("fields").EnumerateArray().Select(field => field.GetProperty("name").GetString()));

            var api = await Answer(client, "/api/portal/apis/acme-payments/operations", token);
            Assert.Equal(HttpStatusCode.OK, api.Status);
            Assert.Equal(JsonValueKind.Null, api.Body.GetProperty("operation").ValueKind);
            Assert.Equal(["payments.capture", "refunds.create"],
                api.Body.GetProperty("operations").EnumerateArray().Select(operation => operation.GetProperty("operation").GetString()).Order(StringComparer.Ordinal));

            var unknown = await Answer(client, "/api/portal/apis/acme-payments/operations/refunds.cancel", token);
            Assert.Equal(HttpStatusCode.NotFound, unknown.Status);
            Assert.Equal("OperationNotFound", unknown.Body.GetProperty("reason").GetString());
            Assert.StartsWith("Opération inconnue dans la version en vigueur", unknown.Body.GetProperty("detail").GetString(), StringComparison.Ordinal);
            Assert.Equal(["acme-payments", "refunds.cancel", "payments.capture", "refunds.create"],
                unknown.Body.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()).Take(2)
                    .Concat(unknown.Body.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()).Skip(2).Order(StringComparer.Ordinal)));

            // A name no test of the shared Microcks imports: its catalogue holds the APIs of every test of the run.
            var other = await Answer(client, "/api/portal/apis/never-imported/operations", token);
            Assert.Equal(HttpStatusCode.NotFound, other.Status);
            Assert.Equal("ApiNotInCatalogue", other.Body.GetProperty("reason").GetString());
        }
        finally
        {
            Directory.Delete(decisions, recursive: true);
        }
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Answer(HttpClient client, string path, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, path, Karim);
        request.Headers.Add("Accept-Language", "fr");
        using var response = await client.SendAsync(request, token);
        return (response.StatusCode, await ContractApiTest.Body(response));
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
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team; its clock
    /// fixed at the pass of 2026-12-09 at 10:40, or at the moment given; its shared folder its own, or the one given; the
    /// Microcks the browser reaches, when given.
    /// </summary>
    private sealed class OperationPageHost(string url, string? decisions = null, DateTimeOffset? now = null, string? console = null) : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(now ?? Pass))));
        }

        protected override IReadOnlyDictionary<string, string> Settings
        {
            get
            {
                var settings = new Dictionary<string, string>
                {
                    ["foundry.microcks.url"] = url,
                    ["foundry.microcks.timeout"] = "5s",
                    ["foundry.github.url"] = GitHub,
                    ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts",
                };
                if (decisions is not null)
                {
                    settings["foundry.decisions.directory"] = decisions;
                }

                if (console is not null)
                {
                    settings["foundry.microcks.console-url"] = console;
                }

                return settings;
            }
        }
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
