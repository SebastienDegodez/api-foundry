using System.Globalization;
using System.Reflection;
using Testcontainers.PostgreSql;

namespace Foundry.IntegrationTest.AotCheck;

/// <summary>
/// The Native AOT check (tests/Foundry.AotCheck) on the JIT runtime: the checks that <c>scripts/aot-check.sh</c> runs on
/// its Native AOT build (OpenAPI 3.1, gRPC and JwtBearer servers, SQLite and Dapper.AOT, Foundry's adapters and its stores
/// in SQLite and in PostgreSQL) pass here too, so that a check that would fail for a reason other than Native AOT is caught
/// by the test suite. Its PostgreSQL checks run against a PostgreSQL 17 of their own, the server <c>FOUNDRY_AOT_CHECK_POSTGRESQL</c> names.
/// </summary>
public sealed class AotCheckTest : IAsyncLifetime
{
    /// <summary>The variable through which the check is given a PostgreSQL server, as scripts/aot-check.sh gives it one.</summary>
    private const string PostgresqlVariable = "FOUNDRY_AOT_CHECK_POSTGRESQL";

    private const string User = "foundry";
    private const string Password = "aot-check-618";

    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithUsername(User)
        .WithPassword(Password)
        .WithDatabase("foundry")
        .Build();

    public async ValueTask InitializeAsync() => await postgres.StartAsync();

    [Fact]
    public async Task Every_native_check_passes_on_the_JIT_runtime()
    {
        // The check's types are internal: its entry point is reached through its assembly, as the runtime reaches it.
        var entryPoint = Assembly.Load(new AssemblyName("Foundry.AotCheck")).EntryPoint!;
        var given = Environment.GetEnvironmentVariable(PostgresqlVariable);
        Environment.SetEnvironmentVariable(PostgresqlVariable, string.Create(CultureInfo.InvariantCulture,
            $"postgresql://{User}:{Password}@{postgres.Hostname}:{postgres.GetMappedPublicPort(5432)}/foundry?sslmode=disable"));
        int exitCode;
        try
        {
            // Without argument, the check finds the repository root above the test's folder, as it does above its own.
            exitCode = await Task.Run(() => (int)entryPoint.Invoke(null, [Array.Empty<string>()])!);
        }
        finally
        {
            Environment.SetEnvironmentVariable(PostgresqlVariable, given);
        }

        Assert.True(exitCode == 0, "a native check failed: see the FAIL line of the test output, or run scripts/aot-check.sh");
    }

    public async ValueTask DisposeAsync() => await postgres.DisposeAsync();
}
