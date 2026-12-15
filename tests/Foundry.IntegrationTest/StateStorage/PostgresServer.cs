using System.Globalization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Networks;
using Testcontainers.PostgreSql;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The PostgreSQL 17 of a test class (#618, PRD of the portal §12), in its container on a network of its own. The chart's
/// schema project is applied once by Atlas in its container, as the chart's schema Job applies it: the URL read from the
/// file of the connection Secret, a second database of the same server as Atlas' dev database. Each test then takes a
/// database of its own, a copy of that one (<c>CREATE DATABASE … TEMPLATE</c>) or an empty one, and the file of its
/// connection string as the chart mounts it for Foundry: with <see cref="Password"/>, or with a role and a password of the
/// test's own, a marker no concurrent test holds, for the test that looks for it in what Foundry writes.
/// </summary>
public sealed class PostgresServer : IAsyncLifetime
{
    /// <summary>The password of the server's own role, the one of <see cref="SecretOf(string)"/>.</summary>
    public const string Password = "malik-connection-secret-618";

    /// <summary>The PostgreSQL the issue names, the image of the tests (BRIEF, Testcontainers).</summary>
    private const string Image = "postgres:17-alpine";

    /// <summary>Atlas, community edition, the image the chart's schema Job runs.</summary>
    private const string AtlasImage = "arigaio/atlas:1.4.4-community";

    /// <summary>Where the chart mounts the connection Secret, for the schema Job as for Foundry.</summary>
    private const string SecretFile = "/var/run/secrets/foundry/postgresql/connection-uri";

    private const string User = "foundry";
    private const string Alias = "postgres";
    private const string Template = "foundry_template";

    private static readonly string SchemaProject = Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema");

    private readonly INetwork network = new NetworkBuilder().Build();
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-postgresql-").FullName;
    private readonly PostgreSqlContainer postgres;
    private int databases;

    public PostgresServer()
    {
        postgres = new PostgreSqlBuilder(Image)
            .WithNetwork(network)
            .WithNetworkAliases(Alias)
            .WithUsername(User)
            .WithPassword(Password)
            .WithDatabase("foundry")
            .Build();
    }

    public async ValueTask InitializeAsync()
    {
        await network.CreateAsync();
        await postgres.StartAsync();
        await ExecuteAsync("foundry", "CREATE DATABASE atlas_dev");
        await ExecuteAsync("foundry", "CREATE DATABASE " + Template);
        await AppliedByAtlasAsync(Template);
    }

    /// <summary>A new database holding the schema Atlas applied from the chart's schema project: its name.</summary>
    public async Task<string> AppliedDatabaseAsync()
    {
        var name = NextName();
        await ExecuteAsync("foundry", "CREATE DATABASE " + name + " TEMPLATE " + Template);
        return name;
    }

    /// <summary>A new database without any table: its name.</summary>
    public async Task<string> EmptyDatabaseAsync()
    {
        var name = NextName();
        await ExecuteAsync("foundry", "CREATE DATABASE " + name);
        return name;
    }

    /// <summary>
    /// The file of the connection string of that database, as the connection Secret holds it (a libpq URI, the form managed
    /// services give) and as the chart mounts it for Foundry, reached from the tests' host.
    /// </summary>
    public string SecretOf(string database)
    {
        var file = Path.Combine(folder, database, "connection-uri");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, string.Create(CultureInfo.InvariantCulture,
            $"postgresql://{User}:{Password}@{postgres.Hostname}:{postgres.GetMappedPublicPort(5432)}/{database}?sslmode=disable"));
        return file;
    }

    /// <summary>
    /// The file of the connection string of that database for a role of its own, that login and that password, granted
    /// every table of the database: a marker no other test holds in its connection strings.
    /// </summary>
    public async Task<string> SecretOf(string database, string role, string password)
    {
        await ExecuteAsync("foundry", "CREATE ROLE " + role + " LOGIN PASSWORD '" + password + "'");
        await ExecuteAsync("foundry", "GRANT CONNECT ON DATABASE " + database + " TO " + role);
        await ExecuteAsync(database, "GRANT USAGE ON SCHEMA public TO " + role + "; GRANT ALL ON ALL TABLES IN SCHEMA public TO " + role
            + "; GRANT ALL ON ALL SEQUENCES IN SCHEMA public TO " + role);
        var file = Path.Combine(folder, database + "-" + role, "connection-uri");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, string.Create(CultureInfo.InvariantCulture,
            $"postgresql://{role}:{password}@{postgres.Hostname}:{postgres.GetMappedPublicPort(5432)}/{database}?sslmode=disable"));
        return file;
    }

    /// <summary>The connections that role holds open on that database.</summary>
    public async Task<int> ConnectionsOfAsync(string database, string role) => int.Parse(
        await ExecuteAsync("foundry", "SELECT count(*) FROM pg_stat_activity WHERE datname = '" + database + "' AND usename = '" + role + "'"),
        CultureInfo.InvariantCulture);

    /// <summary>Runs that statement on that database with psql, failing the test when psql fails: what psql printed, unaligned.</summary>
    public async Task<string> ExecuteAsync(string database, string sql)
    {
        var result = await postgres.ExecAsync(["psql", "-U", User, "-d", database, "-v", "ON_ERROR_STOP=1", "-tA", "-c", sql]);
        Assert.True(result.ExitCode == 0, "psql failed on " + sql + ": " + result.Stderr);
        return result.Stdout.Trim();
    }

    /// <summary>The tables of that database, in name order, with the default of each column: what a start must leave unchanged.</summary>
    public Task<string> TablesOfAsync(string database) => ExecuteAsync(database,
        "SELECT coalesce(string_agg(table_schema || '.' || table_name || '.' || column_name || '=' || coalesce(column_default, ''), ',' "
        + "ORDER BY table_schema, table_name, column_name), '') FROM information_schema.columns WHERE table_schema NOT IN ('pg_catalog', 'information_schema')");

    public async ValueTask DisposeAsync()
    {
        await postgres.DisposeAsync();
        await network.DisposeAsync();
        Directory.Delete(folder, recursive: true);
    }

    private string NextName() => "foundry_" + Interlocked.Increment(ref databases).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Applies the chart's schema project to that database with Atlas in its container, as the schema Job does: the URL read
    /// from the connection Secret's file (<c>--env postgresql</c>), the server's <c>atlas_dev</c> database as its dev database.
    /// </summary>
    private async Task AppliedByAtlasAsync(string database)
    {
        var url = $"postgresql://{User}:{Password}@{Alias}:5432/";
        await using var atlas = new ContainerBuilder(AtlasImage)
            .WithNetwork(network)
            .WithResourceMapping(new FileInfo(Path.Combine(SchemaProject, "atlas.hcl")), "/schema/")
            .WithResourceMapping(new FileInfo(Path.Combine(SchemaProject, "postgresql", "schema.sql")), "/schema/postgresql/")
            .WithResourceMapping(System.Text.Encoding.UTF8.GetBytes(url + database + "?sslmode=disable"), SecretFile)
            .WithWorkingDirectory("/schema")
            .WithCommand("schema", "apply", "--env", "postgresql", "--dev-url", url + "atlas_dev?sslmode=disable", "--auto-approve")
            .Build();
        await atlas.StartAsync();
        var (stdout, stderr) = await atlas.GetLogsAsync();
        Assert.True(await atlas.GetExitCodeAsync() == 0, "Atlas did not apply the schema: " + stdout + stderr);
    }
}
