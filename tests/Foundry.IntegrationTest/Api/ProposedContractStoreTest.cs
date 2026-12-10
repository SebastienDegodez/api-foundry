using System.Net;
using System.Text;
using Foundry.Api.Traffic;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Traffic;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The proposed contracts through the host and on disk (FR-107, NFR-02, E1.13): payments-team's Collector exports the
/// recorded recette session of payment-webhooks (<c>payment-webhooks.otlp.json</c>), whose bodies carry an iban and a
/// merchant name, to the OTLP receiver; the team confirms the path pattern of each operation and previews the consolidated
/// OpenAPI of the flow, which proposes its contract. The files of the proposed contracts hold none of those values; the
/// contract is read whole, decided once, and only by its team space; accepted or rejected, with no body for a rejection, it
/// tells who decided and when, in UTC. The contract sources are the shared Microcks.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ProposedContractStoreTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string TeamSpace = "payments-team";
    private const string Flow = "payment-webhooks";

    /// <summary>The caller of the test host when the request names none (<see cref="TestIdentity"/>).</summary>
    private const string DefaultCaller = "nadia";

    /// <summary>The values of the traffic the proposed contract never keeps (NFR-02).</summary>
    private static readonly string[] RawValues = ["FR7630006000011234567890189", "Boulangerie Martin"];

    private static readonly string[] Paths = ["/webhooks/settlements", "/webhooks/chargebacks", "/webhooks/health"];

    private readonly string decisions = Directory.CreateTempSubdirectory("foundry-proposed-contract-store-").FullName;

    [Fact]
    public async Task ProposedContractStore_KeepsNoRawTrafficValue()
    {
        await using var host = Host();
        await ProposeAsync(host);

        var documents = Directory.GetFiles(Path.Combine(decisions, TeamSpace, "proposed-contracts"), "*.json");

        var document = File.ReadAllText(Assert.Single(documents));
        Assert.Contains("\"iban\"", document, StringComparison.Ordinal);
        Assert.All(RawValues, value => Assert.DoesNotContain(value, document, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_proposed_contract_is_read_whole_then_decided_once_and_only_by_its_team_space()
    {
        await using var host = Host();
        var id = await ProposeAsync(host);

        using var read = await host.SendAsync(HttpMethod.Get, "/api/proposed-contracts/" + id, TeamSpace);
        using var elsewhere = await host.SendAsync(HttpMethod.Post, "/api/proposed-contracts/" + id + "/accept", "claims-team");
        using var rejected = await host.SendAsync(HttpMethod.Post, "/api/proposed-contracts/" + id + "/reject", TeamSpace, new { reason = "legacy" });
        using var again = await host.SendAsync(HttpMethod.Post, "/api/proposed-contracts/" + id + "/accept", TeamSpace);
        using var decisionsRead = await host.SendAsync(HttpMethod.Get, "/api/decisions?proposal=" + id, TeamSpace);

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var whole = await read.JsonAsync();
        Assert.Equal((Flow, "pending", 3), (whole.GetProperty("flow").GetString(), whole.GetProperty("state").GetString(),
            whole.GetProperty("operations").GetArrayLength()));
        await elsewhere.AssertRefusedAsync(HttpStatusCode.NotFound, "ProposedContractNotFound");
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var decided = await rejected.JsonAsync();
        Assert.Equal(("rejected", DefaultCaller), (decided.GetProperty("state").GetString(), decided.GetProperty("decidedBy").GetString()));
        await again.AssertRefusedAsync(HttpStatusCode.Conflict, "ProposedContractAlreadyDecided");
        var entry = Assert.Single((await decisionsRead.JsonAsync()).GetProperty("entries").EnumerateArray());
        Assert.Equal(("rejected", "legacy"), (entry.GetProperty("decision").GetString(), entry.GetProperty("reason").GetString()));
    }

    [Theory]
    [InlineData("accept", "accepted")]
    [InlineData("reject", "rejected")]
    public async Task A_proposed_contract_accepted_or_rejected_with_no_body_is_decided_by_the_caller_at_a_UTC_time(string action, string state)
    {
        await using var host = Host();
        var id = await ProposeAsync(host);

        using var decided = await host.SendAsync(HttpMethod.Post, "/api/proposed-contracts/" + id + "/" + action, TeamSpace);

        Assert.Equal(HttpStatusCode.OK, decided.StatusCode);
        var contract = await decided.JsonAsync();
        Assert.Equal((id, state, DefaultCaller), (contract.GetProperty("id").GetString(), contract.GetProperty("state").GetString(),
            contract.GetProperty("decidedBy").GetString()));
        Assert.EndsWith("Z", contract.GetProperty("decidedAt").GetString(), StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(decisions, recursive: true);

    private StoreHost Host() => new(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), decisions);

    /// <summary>Receives the recorded session, confirms the path patterns and previews the flow: the id of the contract it proposed.</summary>
    private static async Task<string> ProposeAsync(StoreHost host)
    {
        await ReceiveAsync(host, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "payment-webhooks.otlp.json")));
        foreach (var path in Paths)
        {
            using var confirmed = await host.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/confirmation", TeamSpace, new { pattern = path });
            Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        }

        using var preview = await host.SendAsync(HttpMethod.Get, "/api/traffic/contracts?flow=" + Flow, TeamSpace);
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        return (await preview.JsonAsync()).GetProperty("proposal").GetString()!;
    }

    /// <summary>Exports the session to the host's OTLP receiver in JSON with payments-team's token, and waits until it is kept.</summary>
    private static async Task ReceiveAsync(StoreHost host, string session)
    {
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"http://{OtlpExports.Loopback}:{receiver.Port}/v1/traces")
        {
            Content = new StringContent(session, Encoding.UTF8, OtlpExports.Json),
        };
        request.Headers.Add("x-foundry-token", OtlpExports.PaymentsToken);

        using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (receiver.Exporting() > 0 && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>The host as it runs, reading the shared Microcks as its contract sources, its decisions in the test's directory.</summary>
    private sealed class StoreHost(string microcks, string decisions) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = decisions,
        };
    }
}
