using System.Net;
using System.Text;
using Foundry.Api.Traffic;
using Foundry.Application.Proposal;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Traffic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The contracts proposed from traffic through the host (FR-107): payments-team's Collector exports the recorded recette
/// session of payment-webhooks (<c>payment-webhooks.otlp.json</c>, 412 calls on 3 operations) to the OTLP receiver, the
/// team confirms the path pattern of each operation and previews the consolidated OpenAPI of the flow, which proposes its
/// contract; the host is stopped and started again on the same decisions directory, and the team space still lists the
/// proposed contract. The contract sources are the shared Microcks; the decision clock is fixed at the time of the proposal.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ProposedContractsApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string TeamSpace = "payments-team";
    private const string Flow = "payment-webhooks";

    /// <summary>2026-12-09 à 10:00, when S1 says the contract was proposed.</summary>
    private static readonly DateTimeOffset ProposedAt = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private static readonly string[] Paths = ["/webhooks/settlements", "/webhooks/chargebacks", "/webhooks/health"];

    // Walking skeleton of S1_Inès retrouve après un redéploiement le contrat proposé de payment-webhooks et le relit en entier
    [Fact]
    public async Task S1_the_contract_proposed_from_the_traffic_of_payment_webhooks_is_listed_after_the_host_restarts()
    {
        var decisions = Directory.CreateTempSubdirectory("foundry-proposed-contracts-").FullName;
        try
        {
            await using (var before = new ProposedContractsHost(Url(), decisions))
            {
                await ReceiveAsync(before, Session());
                foreach (var path in Paths)
                {
                    using var confirmed = await before.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/confirmation", TeamSpace, new { pattern = path });
                    Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
                }

                using var preview = await before.SendAsync(HttpMethod.Get, "/api/traffic/contracts?flow=" + Flow, TeamSpace);
                Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
            }

            await using var after = new ProposedContractsHost(Url(), decisions);
            using var listed = await after.SendAsync(HttpMethod.Get, "/api/proposed-contracts", TeamSpace);

            Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
            var contract = Assert.Single((await listed.JsonAsync()).GetProperty("contracts").EnumerateArray());
            Assert.Equal((Flow, 3, "2026-12-09T10:00:00Z"), (contract.GetProperty("flow").GetString(),
                contract.GetProperty("operations").GetInt32(), contract.GetProperty("proposedAt").GetString()));
        }
        finally
        {
            Directory.Delete(decisions, recursive: true);
        }
    }

    private string Url() => infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/');

    private static string Session() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "payment-webhooks.otlp.json"));

    /// <summary>Exports the session to the host's OTLP receiver in JSON with payments-team's token, and waits until it is kept.</summary>
    private static async Task ReceiveAsync(ProposedContractsHost host, string session)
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

    /// <summary>
    /// The host as it runs, reading the shared Microcks as its contract sources, its decisions in a directory that outlives
    /// it, its decision clock fixed at the time of the proposal.
    /// </summary>
    private sealed class ProposedContractsHost(string microcks, string decisions) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = decisions,
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IDecisionClock>(new FixedClock(ProposedAt))));
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : IDecisionClock
    {
        public DateTimeOffset Now() => now;
    }
}
