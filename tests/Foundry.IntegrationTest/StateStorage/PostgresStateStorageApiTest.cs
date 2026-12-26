using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Foundry.Api.Traffic;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The state of an instance in PostgreSQL through the host (#618, PRD of the portal §12): the schema of the chart's schema
/// project applied by Atlas, as the chart's schema Job applies it, then Foundry started in <c>postgresql</c> mode on that
/// database, reached through the file of its connection string as the chart mounts the connection Secret. Two hosts on
/// the same database are two replicas: each its own decisions directory and its own received traffic, nothing shared but
/// the database. payments-team's Collector exports the recorded recette session of payment-webhooks to replica A, the
/// team confirms its path patterns and previews its OpenAPI, which proposes its contract; Inès accepts it on replica A.
/// The contract sources are the shared Microcks; the decision clock is fixed at 2027-01-06 10:00.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class PostgresStateStorageApiTest(SharedInfrastructure infrastructure, PostgresServer postgres)
    : IClassFixture<StartedContainers>, IClassFixture<PostgresServer>, IDisposable
{
    private const string TeamSpace = "payments-team";
    private const string Flow = "payment-webhooks";
    private const string DecidedAt = "2027-01-06T10:00:00Z";
    private const string Catalogue = "/api/portal/catalogue";

    /// <summary>The writes of the catalogue row in one pass: the catalogue, then its delivered examples; its generation rises with each.</summary>
    private const int WritesOfOnePass = 2;

    /// <summary>An interval of the projection no test outlasts: every pass of S6 falls within the same one.</summary>
    private const string OneLongInterval = "PT960H";

    /// <summary>The role and the password of the connection secret of the replica whose logs S4 reads: a marker no concurrent test holds.</summary>
    private const string LoggedReplicaRole = "s4_replica";
    private const string LoggedReplicaPassword = "s4-replica-connection-secret-618";

    /// <summary>The role and the password of the connection secret of a refused start: a marker no concurrent test holds.</summary>
    private const string RefusedRole = "refused_replica";
    private const string RefusedPassword = "refused-replica-connection-secret-618";

    /// <summary>
    /// A message logged at Trace, in a category appsettings.json raises to Warning, as the start resolves the state storage:
    /// found in the logs, it proves they hold every level of every category, the start refused or not.
    /// </summary>
    private const string TraceMarker = "trace-marker-of-the-state-storage-618";

    private static readonly string[] Paths = ["/webhooks/settlements", "/webhooks/chargebacks", "/webhooks/health"];

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-postgresql-state-").FullName;

    // Walking skeleton of S1_Inès voit sur la réplique B la proposition de payments-team qu'elle a acceptée sur la réplique A
    [Fact]
    public async Task S1_a_proposed_contract_Ines_accepted_on_replica_A_is_listed_accepted_by_Ines_on_replica_B()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var replicaA = Host(secret, "replica-a");
        await using var replicaB = Host(secret, "replica-b");
        var id = await ProposeAsync(replicaA);
        using (await SendAsAsync(replicaA, HttpMethod.Post, "/api/proposed-contracts/" + id + "/accept", "Inès"))
        {
        }

        using var listed = await SendAsAsync(replicaB, HttpMethod.Get, "/api/proposed-contracts", "Inès");

        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var contract = Assert.Single((await listed.JsonAsync()).GetProperty("contracts").EnumerateArray());
        Assert.Equal((id, "accepted", "Inès", DecidedAt), (contract.GetProperty("id").GetString(), contract.GetProperty("state").GetString(),
            contract.GetProperty("decidedBy").GetString(), contract.GetProperty("decidedAt").GetString()));
    }

    // S4_La chaîne de connexion du secret n'apparaît dans aucun journal d'une réplique qui range son état dans PostgreSQL
    // (AC-03). Its red is its precondition: the replica must have read the secret and opened its database with the role of
    // that secret; the absence of the string alone already holds on a skeleton that never reads it (negative property).
    [Fact]
    public async Task S4_the_connection_string_of_the_secret_appears_in_no_log_of_a_replica_keeping_its_state_in_PostgreSQL()
    {
        var database = await postgres.AppliedDatabaseAsync();
        var secret = await postgres.SecretOf(database, LoggedReplicaRole, LoggedReplicaPassword);
        var logs = new Logs();
        var errors = TextWriter.Synchronized(new StringWriter(CultureInfo.InvariantCulture));
        var standardError = Console.Error;
        Console.SetError(errors);
        try
        {
            await using var replica = Host(secret, "replica-a", logs);
            var id = await ProposeAsync(replica);
            using (await SendAsAsync(replica, HttpMethod.Post, "/api/proposed-contracts/" + id + "/accept", "Inès"))
            {
            }

            using (await SendAsAsync(replica, HttpMethod.Get, "/api/proposed-contracts", "Inès"))
            {
            }

            Assert.True(await postgres.ConnectionsOfAsync(database, LoggedReplicaRole) > 0, "the replica never opened its database with the role of the connection secret");
        }
        finally
        {
            Console.SetError(standardError);
        }

        Assert.True(logs.Text().Contains(TraceMarker, StringComparison.Ordinal), "the replica's Trace messages never reached the logs the test reads");
        var written = logs.Text() + errors;
        Assert.DoesNotContain(LoggedReplicaPassword, written, StringComparison.Ordinal);
        Assert.DoesNotContain(await File.ReadAllTextAsync(secret, TestContext.Current.CancellationToken), written, StringComparison.Ordinal);
    }

    // AC-04 : base indisponible, Foundry reste vivant (NFR-003). A replica whose database does not answer starts (Q3: the
    // version is read at the first connection that succeeds), its probes stay green, and Settings says the database is
    // unavailable.
    [Fact]
    public async Task AC04_a_replica_whose_database_is_stopped_stays_alive_and_says_the_database_is_unavailable()
    {
        var stopped = Path.Combine(folder, "stopped", "connection-uri");
        Directory.CreateDirectory(Path.GetDirectoryName(stopped)!);
        await File.WriteAllTextAsync(stopped, "postgresql://foundry:stopped@127.0.0.1:1/foundry?sslmode=disable&connect_timeout=2", TestContext.Current.CancellationToken);
        await using var replica = Host(stopped, "replica-a");

        foreach (var probe in new[] { "/q/health/started", "/q/health/live", "/q/health/ready" })
        {
            using var client = replica.CreateClient();
            using var answer = await client.GetAsync(probe, TestContext.Current.CancellationToken);
            Assert.True(answer.StatusCode == HttpStatusCode.OK, probe + " answered " + answer.StatusCode);
        }

        Assert.Equal("""{"mode":"postgresql","reachable":false}""", await ConnectionAsync(replica));
    }

    // AC-04 : a replica started while its database did not answer reads the schema version at the first connection that
    // answers, and refuses another version there as the start would, creating and changing no table.
    [Fact]
    public async Task AC04_a_replica_started_without_its_database_refuses_it_when_it_answers_at_another_schema_version()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await postgres.ExecuteAsync(database, "ALTER TABLE foundry_schema ALTER COLUMN version SET DEFAULT 3");
        await postgres.ExecuteAsync("foundry", "ALTER DATABASE " + database + " ALLOW_CONNECTIONS false");
        await using var replica = Host(postgres.SecretOf(database), "replica-a");
        using (replica.CreateClient())
        {
        }

        await postgres.ExecuteAsync("foundry", "ALTER DATABASE " + database + " ALLOW_CONNECTIONS true");
        var before = await postgres.TablesOfAsync(database);
        using var listed = await SendAsAsync(replica, HttpMethod.Get, "/api/proposed-contracts", "Inès");

        Assert.Equal(HttpStatusCode.InternalServerError, listed.StatusCode);
        Assert.Equal(before, await postgres.TablesOfAsync(database));
    }

    // AC-04, its other side: the database that answers is said to answer.
    [Fact]
    public async Task AC04_a_replica_whose_database_answers_says_so()
    {
        await using var replica = Host(postgres.SecretOf(await postgres.AppliedDatabaseAsync()), "replica-a");

        Assert.Equal("""{"mode":"postgresql","reachable":true}""", await ConnectionAsync(replica));
    }

    // S6_Les trois répliques projettent le catalogue une seule fois par passe et le servent à l'identique (AC-02)
    [Fact]
    public async Task S6_three_replicas_project_the_catalogue_once_in_a_pass_and_serve_it_the_same()
    {
        // acme-payments v2.3.0 in the shared Microcks, under the name the other tests of the catalogue import it.
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-catalogue/acme-payments-2.3.0-audited.yaml"), "acme-payments-2.3.0.yaml");
        var database = await postgres.AppliedDatabaseAsync();
        var secret = postgres.SecretOf(database);
        await using var replicaA = Host(secret, "replica-a", projection: OneLongInterval);
        await using var replicaB = Host(secret, "replica-b", projection: OneLongInterval);
        await using var replicaC = Host(secret, "replica-c", projection: OneLongInterval);
        PostgresHost[] replicas = [replicaA, replicaB, replicaC];
        await OnceProjectedAsync(replicaA);

        // Beside the pass each start runs, each replica's timer ticks once more within the same interval.
        foreach (var replica in replicas)
        {
            await CatalogueModule.ProjectionPassOf(replica.Services)(PassId.New(), TestContext.Current.CancellationToken);
        }

        Assert.Equal(WritesOfOnePass.ToString(CultureInfo.InvariantCulture), await SettledGenerationAsync(database));
        List<string> served = [];
        foreach (var replica in replicas)
        {
            using var listed = await SendAsAsync(replica, HttpMethod.Get, Catalogue, "Karim");
            served.Add(await listed.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        Assert.Contains("acme-payments", served[0], StringComparison.Ordinal);
        Assert.Equal([served[0], served[0], served[0]], served);
    }

    // S5_Foundry refuse de démarrer en mode postgresql sur une base d'une autre version de schéma, sans créer ni modifier de
    // table (AC-06)
    [Theory]
    [InlineData("CREATE TABLE foundry_schema (version bigint NOT NULL DEFAULT 0)", "0")]
    [InlineData("CREATE TABLE foundry_schema (version bigint NOT NULL DEFAULT 3)", "3")]
    [InlineData("", "none")]
    public async Task S5_Foundry_does_not_start_on_a_PostgreSQL_database_at_another_schema_version_and_creates_or_changes_no_table(string schema, string found)
    {
        var database = await postgres.EmptyDatabaseAsync();
        if (schema.Length > 0)
        {
            await postgres.ExecuteAsync(database, schema);
        }

        var before = await postgres.TablesOfAsync(database);
        await using var replica = Host(postgres.SecretOf(database), "replica-a");

        var refused = Record.Exception(() => replica.CreateClient());

        Assert.Contains("schema version " + found, refused?.Message ?? "(Foundry started)", StringComparison.Ordinal);
        Assert.Contains("expects version 28", refused?.Message ?? "(Foundry started)", StringComparison.Ordinal);
        Assert.Equal(before, await postgres.TablesOfAsync(database));
    }

    // A start refused on another schema version never names the connection string (design D9): neither in the message of
    // the refusal nor on the standard error nor in a log. Its red is its precondition: the start must be refused.
    [Fact]
    public async Task A_start_refused_on_another_schema_version_never_names_the_connection_string_of_the_secret()
    {
        var database = await postgres.EmptyDatabaseAsync();
        await postgres.ExecuteAsync(database, "CREATE TABLE foundry_schema (version bigint NOT NULL DEFAULT 0)");
        var secret = await postgres.SecretOf(database, RefusedRole, RefusedPassword);
        var logs = new Logs();
        var errors = TextWriter.Synchronized(new StringWriter(CultureInfo.InvariantCulture));
        var standardError = Console.Error;
        Console.SetError(errors);
        Exception? refused;
        try
        {
            await using var replica = Host(secret, "replica-a", logs);
            refused = Record.Exception(() => replica.CreateClient());
        }
        finally
        {
            Console.SetError(standardError);
        }

        Assert.NotNull(refused);
        Assert.Contains("schema version 0", refused.Message, StringComparison.Ordinal);
        Assert.True(logs.Text().Contains(TraceMarker, StringComparison.Ordinal), "the refused start's Trace messages never reached the logs the test reads");
        var written = refused.Message + errors + logs.Text();
        Assert.DoesNotContain(RefusedPassword, written, StringComparison.Ordinal);
        Assert.DoesNotContain(await File.ReadAllTextAsync(secret, TestContext.Current.CancellationToken), written, StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private PostgresHost Host(string secret, string replica, Logs? logs = null, string projection = "PT10M") =>
        new(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), Path.Combine(folder, replica, "decisions"), secret, logs, projection);

    /// <summary>
    /// The generation of the catalogue row of that database once no pass of the projection runs on it any more (no advisory
    /// lock held there) and its first pass wrote it whole, failing the test when the patience runs out.
    /// </summary>
    private async Task<string> SettledGenerationAsync(string database)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (true)
        {
            var settled = await postgres.ExecuteAsync("foundry",
                "SELECT count(*) FROM pg_locks WHERE locktype = 'advisory' AND database = (SELECT oid FROM pg_database WHERE datname = '" + database + "')");
            var generation = await postgres.ExecuteAsync(database, "SELECT coalesce(max(generation), 0) FROM catalogue");
            if (settled == "0" && long.Parse(generation, CultureInfo.InvariantCulture) >= WritesOfOnePass)
            {
                return generation;
            }

            if (DateTimeOffset.UtcNow > deadline)
            {
                Assert.Fail("The projection of " + database + " did not settle within 30 s: generation " + generation + ", advisory locks " + settled + ".");
            }

            await Task.Delay(200, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Waits until a pass listed acme-payments in the catalogue, failing the test when the patience runs out.</summary>
    private static async Task OnceProjectedAsync(PostgresHost host)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (DateTimeOffset.UtcNow < deadline)
        {
            using var response = await SendAsAsync(host, HttpMethod.Get, Catalogue, "Karim");
            if ((await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Contains("acme-payments", StringComparison.Ordinal))
            {
                return;
            }

            await Task.Delay(200, TestContext.Current.CancellationToken);
        }

        Assert.Fail("No pass of the projection listed acme-payments within 30 s.");
    }

    /// <summary>Receives the recorded session, confirms the path patterns and previews the flow: the id of the contract it proposed.</summary>
    private static async Task<string> ProposeAsync(PostgresHost host)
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
    private static async Task ReceiveAsync(PostgresHost host, string session)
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

    /// <summary>The state of the database as the Settings screen asks it.</summary>
    private static async Task<string> ConnectionAsync(PostgresHost host)
    {
        using var response = await SendAsAsync(host, HttpMethod.Get, "/api/storage/connection", "Malik");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>A request of payments-team by that person, with that JSON body when one is given.</summary>
    private static async Task<HttpResponseMessage> SendAsAsync(PostgresHost host, HttpMethod method, string path, string subject, object? body = null)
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

    /// <summary>Every message the host logged, of every category and level.</summary>
    private sealed class Logs : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> written = new();

        public string Text() => string.Join('\n', written);

        public ILogger CreateLogger(string categoryName) => new Sink(written);

        public void Dispose()
        {
        }

        private sealed class Sink(ConcurrentQueue<string> written) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                written.Enqueue(formatter(state, exception) + (exception is null ? "" : "\n" + exception));
        }
    }

    /// <summary>
    /// A replica as it runs in <c>postgresql</c> mode on the database of that connection file, with a decisions directory of
    /// its own, reading the shared Microcks as its contract sources; its decisions taken at <see cref="DecidedAt"/>.
    /// </summary>
    private sealed class PostgresHost(string microcks, string decisions, string secret, Logs? logs, string projection) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = decisions,
            ["foundry.storage.mode"] = "postgresql",
            ["foundry.storage.postgresql.connection-path"] = secret,
            ["foundry.catalogue.projection-interval"] = projection,
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            if (logs is not null)
            {
                // Every category at Trace for these logs, whatever the Logging:LogLevel rules of appsettings.json say: a rule
                // of the provider itself outranks the rules of the configuration, which stop at Information.
                builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs).AddFilter<Logs>(null, LogLevel.Trace));
                builder.ConfigureTestServices(services => TraceMarked(services));
            }

            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IDecisionClock>(new FixedClock())));
        }

        /// <summary>
        /// The database of the state of the start, built once the <see cref="TraceMarker"/> is logged: whichever store of the
        /// state is resolved first, the refusal of a start comes after it.
        /// </summary>
        private static void TraceMarked(IServiceCollection services)
        {
            var database = services.Last(descriptor => descriptor.ServiceType == typeof(PostgresStateDatabase));
            services.Replace(ServiceDescriptor.Singleton(provider =>
            {
                provider.GetRequiredService<ILoggerFactory>().CreateLogger("Microsoft.AspNetCore.Hosting")
                    .Log(LogLevel.Trace, default, TraceMarker, null, (message, _) => message);
                return (PostgresStateDatabase)database.ImplementationFactory!(provider);
            }));
        }

        private sealed class FixedClock : IDecisionClock
        {
            public DateTimeOffset Now() => DateTimeOffset.Parse(DecidedAt, CultureInfo.InvariantCulture);
        }
    }
}
