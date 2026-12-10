using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.IntegrationTest.Api;

namespace Foundry.IntegrationTest.Catalogue;

/// <summary>
/// The response time of the catalogue of the portal (EP-001-S02, AC-05; FR-101, NFR-03), the acceptance test of S5: through
/// the .NET host and its production composition root, <c>GET /api/portal/catalogue</c> reads the projected document of 500
/// APIs a last pass kept (<c>tests/Resources/reference/api-catalogue-500</c>) through the real file store, while nothing
/// answers at the address of Microcks. A load measured on the wall clock, trait <c>Category=Timing</c>, as the other
/// response-time tests of the host: the scenarios of the catalogue read no clock they do not set.
/// </summary>
public sealed class CatalogueResponseTimeTest
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string Karim = "checkout-team";

    // S5_Vingt clients lisent un catalogue de 500 API sous 300 ms au 95e centile, Microcks arrêté
    // Given 500 API vérifiées au catalogue
    // And Microcks est arrêté depuis la dernière vérification
    // When 20 clients simultanés envoient 1 000 requêtes de catalogue sous « Toutes », sans autre filtre
    // Then le 95e centile du temps de réponse est sous 300 ms
    // And chaque réponse liste les 500 API vérifiées avant l'arrêt du mock
    [Fact]
    [Trait("Category", "Timing")]
    public async Task S5_Twenty_clients_read_a_catalogue_of_500_APIs_under_300_ms_at_the_95th_percentile_Microcks_stopped()
    {
        const int Apis = 500;
        const int Clients = 20;
        const int Requests = 1_000;
        const int Percentile = 95;
        var limit = TimeSpan.FromMilliseconds(300);
        var token = TestContext.Current.CancellationToken;
        var decisions = Directory.CreateTempSubdirectory("foundry-catalogue-500-");
        try
        {
            var verified = VerifiedBeforeTheStop(decisions.FullName);
            Assert.Equal(Apis, verified.Count);
            using var host = new StoppedMicrocksHost(decisions.FullName, NothingListening());
            using var client = host.CreateClient();
            // Warm-up, not measured: one request per client pays for the JIT and the first connection.
            await Task.WhenAll(Enumerable.Range(0, Clients).Select(_ => ReadAsync(client, token)));

            var answers = new ConcurrentBag<(TimeSpan Took, HttpStatusCode Status, List<string> Listed)>();
            await Task.WhenAll(Enumerable.Range(0, Clients).Select(first => Task.Run(async () =>
            {
                for (var request = first; request < Requests; request += Clients)
                {
                    var start = Stopwatch.GetTimestamp();
                    var (status, listed) = await ReadAsync(client, token);
                    answers.Add((Stopwatch.GetElapsedTime(start), status, listed));
                }
            }, token)));

            Assert.Equal(Requests, answers.Count);
            var times = answers.Select(answer => answer.Took).Order().ToList();
            var percentile = times[(int)Math.Ceiling(Percentile / 100.0 * times.Count) - 1];
            Assert.True(percentile < limit, $"the {Percentile}th percentile is {percentile.TotalMilliseconds} ms");
            Assert.All(answers, answer =>
            {
                Assert.Equal(HttpStatusCode.OK, answer.Status);
                Assert.Equal(verified, answer.Listed);
            });
        }
        finally
        {
            decisions.Delete(recursive: true);
        }
    }

    /// <summary>
    /// The document a last pass of the projection kept in the shared directory, before Microcks stopped; the names of its
    /// APIs, in the order of the catalogue.
    /// </summary>
    private static List<string> VerifiedBeforeTheStop(string decisions)
    {
        var folder = Directory.CreateDirectory(Path.Combine(decisions, ".catalogue"));
        var document = Path.Combine(folder.FullName, "internal.json");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "api-catalogue-500", "internal.json"), document);
        using var stored = JsonDocument.Parse(File.ReadAllBytes(document));
        return [.. stored.RootElement.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("name").GetString() ?? string.Empty)];
    }

    /// <summary>The address of a Microcks that is stopped: a local port nothing listens on.</summary>
    private static string NothingListening()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return "http://127.0.0.1:" + port;
    }

    private static async Task<(HttpStatusCode Status, List<string> Listed)> ReadAsync(HttpClient client, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Karim);
        using var response = await client.SendAsync(request, token);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return (response.StatusCode, []);
        }
        var apis = (await ContractApiTest.Body(response)).GetProperty("apis");
        return (response.StatusCode, [.. apis.EnumerateArray().Select(api => api.GetProperty("name").GetString() ?? string.Empty)]);
    }

    /// <summary>The host reading its catalogue in this shared directory, Microcks at an address where nothing answers.</summary>
    private sealed class StoppedMicrocksHost(string decisions, string microcks) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions,
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "1s",
        };
    }
}
