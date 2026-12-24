using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using Foundry.Api.Traffic;
using Foundry.Application.Proposal;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Traffic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The state of an instance in SQLite through the host (#617, PRD of the portal §12): the schema of the chart's schema
/// project applied by Atlas, as the chart's schema Job applies it, then Foundry started in <c>sqlite</c> mode on that
/// database. payments-team's Collector exports the recorded recette session of payment-webhooks, the team confirms its
/// path patterns and previews its OpenAPI, which proposes its contract; Inès accepts it, Foundry restarts on the same
/// database and lists it accepted. The contract sources are the shared Microcks.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class SqliteStateStorageApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    /// <summary>Atlas, community edition, the image the chart's schema Job runs.</summary>
    private const string AtlasImage = "arigaio/atlas:1.4.4-community";

    private const string TeamSpace = "payments-team";
    private const string Flow = "payment-webhooks";
    private const string DecidedAt = "2027-01-06T10:00:00Z";
    private const string Catalogue = "/api/portal/catalogue";

    private static readonly string[] Paths = ["/webhooks/settlements", "/webhooks/chargebacks", "/webhooks/health"];

    /// <summary>The pastries payments-team's traffic reads, each twice: both proposed to its dictionary of pastry names.</summary>
    private static readonly string[] Pastries = ["Fraisier", "Opera"];

    private static readonly string SchemaProject = Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sqlite-state-").FullName;

    // Walking skeleton of S1_Inès retrouve après un redémarrage en mode sqlite le contrat proposé qu'elle a accepté
    [Fact]
    public async Task A_proposed_contract_accepted_by_Ines_is_listed_accepted_after_a_restart_on_the_same_SQLite_database()
    {
        var database = await AppliedByAtlasAsync();
        string id;
        await using (var host = Host(database))
        {
            id = await ProposeAsync(host);
            using var accepted = await SendAsAsync(host, HttpMethod.Post, "/api/proposed-contracts/" + id + "/accept", "Inès");
            Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        }

        await using var restarted = Host(database);
        using var listed = await SendAsAsync(restarted, HttpMethod.Get, "/api/proposed-contracts", "Inès");

        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var contract = Assert.Single((await listed.JsonAsync()).GetProperty("contracts").EnumerateArray());
        Assert.Equal((id, "accepted", "Inès", DecidedAt), (contract.GetProperty("id").GetString(), contract.GetProperty("state").GetString(),
            contract.GetProperty("decidedBy").GetString(), contract.GetProperty("decidedAt").GetString()));
    }

    // AC-04 de #618 : la carte « Base de données » des Réglages dit que la base SQLite de l'instance répond
    [Fact]
    public async Task The_settings_say_the_SQLite_database_of_the_instance_answers()
    {
        await using var host = Host(await AppliedByAtlasAsync());

        using var connection = await SendAsAsync(host, HttpMethod.Get, "/api/storage/connection", "Inès");

        Assert.Equal(HttpStatusCode.OK, connection.StatusCode);
        Assert.Equal("""{"mode":"sqlite","reachable":true}""", await connection.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    // Walking skeleton of S8_Karim retrouve après un redémarrage en mode sqlite le catalogue que la dernière passe a vérifié
    [Fact]
    public async Task The_catalogue_a_pass_read_from_Microcks_is_listed_after_a_restart_on_the_same_SQLite_database_without_a_pass()
    {
        // acme-payments v2.3.0 in the shared Microcks, under the name the other tests of the catalogue import it.
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-catalogue/acme-payments-2.3.0-audited.yaml"), "acme-payments-2.3.0.yaml");
        var database = await AppliedByAtlasAsync();
        JsonElement projected;
        await using (var host = Host(database))
        {
            projected = await OnceProjectedAsync(host);
        }

        await using var restarted = Host(database, projection: "PT0S");
        using var listed = await SendAsAsync(restarted, HttpMethod.Get, Catalogue, "Karim");

        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var catalogue = await listed.JsonAsync();
        Assert.Contains("acme-payments", Names(projected));
        Assert.Equal(Names(projected), Names(catalogue));
        Assert.NotNull(projected.GetProperty("verifiedAt").GetString());
        Assert.Equal(projected.GetProperty("verifiedAt").GetString(), catalogue.GetProperty("verifiedAt").GetString());
        Assert.False(Directory.Exists(Path.Combine(folder, "decisions", ".catalogue")), "the catalogue and its lock are kept in the database");
    }

    // Walking skeleton of the stores of StoresModule in sqlite mode (S3, AC-04): whatever the order in which the composition
    // registers them, the path decisions go to the database and are read back from it after a restart.
    [Fact]
    public async Task Path_decisions_confirmed_before_a_restart_are_listed_after_it_from_the_SQLite_database()
    {
        var database = await AppliedByAtlasAsync();
        await using (var host = Host(database))
        {
            await ReceiveAsync(host, await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "payment-webhooks.otlp.json"),
                TestContext.Current.CancellationToken));
            using var confirmed = await SendAsAsync(host, HttpMethod.Post, "/api/traffic/path-patterns/confirmation", "Inès", new { pattern = Paths[0] });
            Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        }

        await using var restarted = Host(database);
        using var listed = await SendAsAsync(restarted, HttpMethod.Get, "/api/traffic/path-patterns", "Inès");

        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var decision = Assert.Single((await listed.JsonAsync()).GetProperty("decisions").EnumerateArray());
        Assert.Equal(("confirmed", Paths[0], "Inès"), (decision.GetProperty("decision").GetString(), decision.GetProperty("pattern").GetString(),
            decision.GetProperty("decider").GetString()));
        Assert.False(File.Exists(Path.Combine(folder, "decisions", TeamSpace, "path-decisions.jsonl")));
    }

    // Walking skeleton of S10_Inès retrouve après un redémarrage en mode sqlite la valeur qu'elle a écartée pour de bon de la mémoire de son équipe:
    // through the host the value is one of the traffic proposed to a dictionary, discarded into the same memory journal (a
    // value of the memory needs three reviewed proposals); every state of the walk is in the database, not one file.
    [Fact]
    public async Task A_value_Ines_discarded_for_good_is_still_discarded_after_a_restart_and_nothing_is_written_in_the_decisions_directory()
    {
        var database = await AppliedByAtlasAsync();
        await using (var host = Host(database))
        {
            await ReceivePastriesAsync(host);
            Assert.Equal([("pastry.name", "Fraisier"), ("pastry.name", "Opera")], await DictionaryProposalsAsync(host));
            using var discarded = await SendAsAsync(host, HttpMethod.Post, "/api/dictionary-proposals/discard", "Inès", new { field = "pastry.name", value = "Opera" });
            Assert.Equal(HttpStatusCode.OK, discarded.StatusCode);
        }

        await using var restarted = Host(database);
        await ReceivePastriesAsync(restarted);

        Assert.Equal([("pastry.name", "Fraisier")], await DictionaryProposalsAsync(restarted));
        Assert.Empty(Directory.Exists(Path.Combine(folder, "decisions"))
            ? Directory.EnumerateFileSystemEntries(Path.Combine(folder, "decisions"), "*", SearchOption.AllDirectories)
            : []);
    }

    [Fact]
    public void Foundry_does_not_start_on_a_SQLite_database_without_the_schema_and_creates_no_table()
    {
        var database = Path.Combine(folder, "empty.db");
        using (var connection = new SqliteConnection("Data Source=" + database + ";Pooling=False"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version = 0";
            command.ExecuteNonQuery();
        }

        using var host = Host(database);

        var refused = Assert.Throws<InvalidOperationException>(() => host.CreateClient());
        Assert.Contains("schema version none, Foundry expects version 18", refused.Message, StringComparison.Ordinal);
        using var check = new SqliteConnection("Data Source=" + database + ";Pooling=False;Mode=ReadOnly");
        check.Open();
        using var tables = check.CreateCommand();
        tables.CommandText = "SELECT count(*) FROM sqlite_schema";
        Assert.Equal(0L, (long)tables.ExecuteScalar()!);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    /// <summary>The values of payments-team's traffic proposed to its dictionaries, in the order listed.</summary>
    private static async Task<List<(string? Field, string? Value)>> DictionaryProposalsAsync(SqliteHost host)
    {
        using var listed = await SendAsAsync(host, HttpMethod.Get, "/api/dictionary-proposals", "Inès");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        return [.. (await listed.JsonAsync()).GetProperty("proposed").EnumerateArray()
            .Select(proposal => (proposal.GetProperty("field").GetString(), proposal.GetProperty("value").GetString()))
            .OrderBy(proposal => proposal.Item2, StringComparer.Ordinal)];
    }

    /// <summary>payments-team's Collector exports two reads of each of two pastries, in protobuf.</summary>
    private static Task ReceivePastriesAsync(SqliteHost host) => ReceiveAsync(host, new ByteArrayContent(OtlpExports.Export(
        Pastries.SelectMany(name => Enumerable.Range(1, 2).Select(read =>
            new OtlpExports.ServerCall("GET", "/pastries/" + name + "/" + read, 200, "{\"pastry\":{\"name\":\"" + name + "\"}}"))), 0))
    {
        Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(OtlpExports.Protobuf) },
    });

    /// <summary>A database file holding the schema of the chart's schema project, as Atlas applied it in its container.</summary>
    private async Task<string> AppliedByAtlasAsync()
    {
        await using var atlas = new ContainerBuilder(AtlasImage)
            .WithResourceMapping(new FileInfo(Path.Combine(SchemaProject, "atlas.hcl")), "/schema/")
            .WithResourceMapping(new FileInfo(Path.Combine(SchemaProject, "sqlite", "schema.sql")), "/schema/sqlite/")
            .WithResourceMapping(Array.Empty<byte>(), "/state/.keep")
            .WithWorkingDirectory("/schema")
            .WithCommand("schema", "apply", "--env", "sqlite", "--url", "sqlite:///state/foundry.db", "--auto-approve")
            .Build();
        await atlas.StartAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0, await atlas.GetExitCodeAsync(TestContext.Current.CancellationToken));
        var database = Path.Combine(folder, "foundry.db");
        await File.WriteAllBytesAsync(database, await atlas.ReadFileAsync("/state/foundry.db", TestContext.Current.CancellationToken),
            TestContext.Current.CancellationToken);
        return database;
    }

    private SqliteHost Host(string database, string projection = "PT10M") =>
        new(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), Path.Combine(folder, "decisions"), database, projection);

    /// <summary>The catalogue once the pass at the start of the host listed acme-payments, or the last one read when the patience runs out.</summary>
    private static async Task<JsonElement> OnceProjectedAsync(SqliteHost host)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (true)
        {
            using var response = await SendAsAsync(host, HttpMethod.Get, Catalogue, "Karim");
            var catalogue = await response.JsonAsync();
            if (Names(catalogue).Contains("acme-payments") || DateTimeOffset.UtcNow > deadline)
            {
                return catalogue;
            }

            await Task.Delay(200, TestContext.Current.CancellationToken);
        }
    }

    private static List<string?> Names(JsonElement catalogue) =>
        [.. catalogue.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("name").GetString())];

    /// <summary>Receives the recorded session, confirms the path patterns and previews the flow: the id of the contract it proposed.</summary>
    private static async Task<string> ProposeAsync(SqliteHost host)
    {
        await ReceiveAsync(host, await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "payment-webhooks.otlp.json"),
            TestContext.Current.CancellationToken));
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
    private static Task ReceiveAsync(SqliteHost host, string session) => ReceiveAsync(host, new StringContent(session, Encoding.UTF8, OtlpExports.Json));

    /// <summary>Exports that content to the host's OTLP receiver with payments-team's token, and waits until it is kept.</summary>
    private static async Task ReceiveAsync(SqliteHost host, HttpContent content)
    {
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"http://{OtlpExports.Loopback}:{receiver.Port}/v1/traces")
        {
            Content = content,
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

    /// <summary>A request of payments-team by that person, with that JSON body when one is given.</summary>
    private static async Task<HttpResponseMessage> SendAsAsync(SqliteHost host, HttpMethod method, string path, string subject, object? body = null)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        request.Headers.Add(TestIdentity.Header, TeamSpace);
        request.Headers.Add(TestIdentity.SubjectHeader, subject);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The host as it runs in <c>sqlite</c> mode on that database, reading the shared Microcks as its contract sources; its
    /// decisions taken at <see cref="DecidedAt"/>.
    /// </summary>
    private sealed class SqliteHost(string microcks, string decisions, string database, string projection) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = decisions,
            ["foundry.storage.mode"] = "sqlite",
            ["foundry.storage.sqlite.path"] = database,
            ["foundry.catalogue.projection-interval"] = projection,
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IDecisionClock>(new FixedClock())));
        }

        private sealed class FixedClock : IDecisionClock
        {
            public DateTimeOffset Now() => DateTimeOffset.Parse(DecidedAt, CultureInfo.InvariantCulture);
        }
    }
}
