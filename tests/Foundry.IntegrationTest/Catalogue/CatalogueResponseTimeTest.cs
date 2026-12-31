using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.Data.Sqlite;

namespace Foundry.IntegrationTest.Catalogue;

/// <summary>
/// The response time of the catalogue of the portal (EP-001-S02, AC-05; FR-101, NFR-03), the acceptance test of S5: through
/// the .NET host and its production composition root, <c>GET /api/portal/catalogue</c> reads the projected document of 500
/// APIs a last pass kept (<c>tests/Resources/reference/api-catalogue-500</c>) through the real store of each storage mode of the state (files, SQLite), while nothing
/// answers at the address of Microcks. A load measured on the wall clock, trait <c>Category=Timing</c>, as the other
/// response-time tests of the host: the scenarios of the catalogue read no clock they do not set. It runs alone, in a
/// collection that no other test of the assembly runs beside, so that it measures Foundry rather than the tests next to
/// it; each request is timed from its sending to the last byte of its answer, the names it lists checked once the clock is
/// stopped.
/// </summary>
[Collection(CatalogueResponseTimeTests.Name)]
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
    // In both storage modes of the state (#617): the document kept in the shared directory, or in the SQLite database.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    [Trait("Category", "Timing")]
    public async Task S5_Twenty_clients_read_a_catalogue_of_500_APIs_under_300_ms_at_the_95th_percentile_Microcks_stopped(string mode)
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
            var database = mode == "sqlite" ? Path.Combine(decisions.FullName, "foundry.db") : null;
            var verified = VerifiedBeforeTheStop(decisions.FullName, database);
            Assert.Equal(Apis, verified.Count);
            using var host = new StoppedMicrocksHost(decisions.FullName, NothingListening(), database);
            using var client = host.CreateClient();
            // Warm-up, not measured: one request per client pays for the JIT and the first connection.
            await Task.WhenAll(Enumerable.Range(0, Clients).Select(_ => SendAsync(client, token)));

            var answers = new ConcurrentBag<(TimeSpan Took, HttpStatusCode Status, byte[] Body)>();
            await Task.WhenAll(Enumerable.Range(0, Clients).Select(first => Task.Run(async () =>
            {
                for (var request = first; request < Requests; request += Clients)
                {
                    var start = Stopwatch.GetTimestamp();
                    var (status, body) = await SendAsync(client, token);
                    answers.Add((Stopwatch.GetElapsedTime(start), status, body));
                }
            }, token)));

            Assert.Equal(Requests, answers.Count);
            var times = answers.Select(answer => answer.Took).Order().ToList();
            var percentile = TimeAtPercentile(times, Percentile);
            Assert.True(percentile < limit, $"the {Percentile}th percentile is {Milliseconds(percentile)} ms (50th {Milliseconds(TimeAtPercentile(times, 50))} ms, max {Milliseconds(times[^1])} ms)");
            Assert.All(answers, answer =>
            {
                Assert.Equal(HttpStatusCode.OK, answer.Status);
                Assert.Equal(verified, Listed(answer.Body));
            });
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            decisions.Delete(recursive: true);
        }
    }

    /// <summary>
    /// The document a last pass of the projection kept in the shared directory, or in the SQLite database of the state whose
    /// schema the chart's schema project gives, before Microcks stopped; the names of its APIs, in the order of the catalogue.
    /// </summary>
    private static List<string> VerifiedBeforeTheStop(string decisions, string? database)
    {
        var document = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "api-catalogue-500", "internal.json"));
        if (database is null)
        {
            var folder = Directory.CreateDirectory(Path.Combine(decisions, ".catalogue"));
            File.WriteAllBytes(Path.Combine(folder.FullName, "internal.json"), document);
        }
        else
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Pooling = false }.ToString());
            connection.Open();
            using var schema = connection.CreateCommand();
            schema.CommandText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema", "sqlite", "schema.sql"));
            schema.ExecuteNonQuery();
            using var kept = connection.CreateCommand();
            kept.CommandText = "INSERT INTO catalogue (id, generation, document) VALUES (1, 1, @document)";
            kept.Parameters.AddWithValue("@document", System.Text.Encoding.UTF8.GetString(document));
            kept.ExecuteNonQuery();
        }

        using var stored = JsonDocument.Parse(document);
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

    /// <summary>One request of the catalogue, until the last byte of its answer: its status and its body, unread.</summary>
    private static async Task<(HttpStatusCode Status, byte[] Body)> SendAsync(HttpClient client, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Karim);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        return (response.StatusCode, await response.Content.ReadAsByteArrayAsync(token));
    }

    /// <summary>The names of the APIs an answer lists, in its order.</summary>
    private static List<string> Listed(byte[] body)
    {
        using var catalogue = JsonDocument.Parse(body);
        return [.. catalogue.RootElement.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("name").GetString() ?? string.Empty)];
    }

    /// <summary>The time under which that percent of the sorted times fall (nearest rank).</summary>
    private static TimeSpan TimeAtPercentile(List<TimeSpan> sorted, int percent) => sorted[(int)Math.Ceiling(percent / 100.0 * sorted.Count) - 1];

    private static string Milliseconds(TimeSpan time) => time.TotalMilliseconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// The host reading its catalogue in this shared directory, or in that SQLite database when one is given, Microcks at an
    /// address where nothing answers.
    /// </summary>
    private sealed class StoppedMicrocksHost(string decisions, string microcks, string? database) : FoundryHost
    {
        protected override bool Witnessed => false;

        protected override IReadOnlyDictionary<string, string> Settings => database is null
            ? Common()
            : new Dictionary<string, string>(Common())
            {
                ["foundry.storage.mode"] = "sqlite",
                ["foundry.storage.sqlite.path"] = database,
            };

        private Dictionary<string, string> Common() => new()
        {
            ["foundry.decisions.directory"] = decisions,
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "1s",
        };
    }
}

/// <summary>The response time of the catalogue runs alone: no other test of the assembly runs beside it.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class CatalogueResponseTimeTests
{
    public const string Name = "catalogue-response-time";
}
