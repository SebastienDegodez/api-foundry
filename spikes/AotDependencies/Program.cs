using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using AotDependencies;

// Usage: AotDependencies [repository-root]. Prints "OK <name>" or "FAIL <name>: reason" and exits non-zero on any FAIL.
var root = args.Length > 0 ? args[0] : Repository.FindRoot();
var checks = new (string Name, Func<Task> Run)[]
{
    ("Microsoft.OpenApi 3.0", () => OpenApiChecks.MicrosoftOpenApi(root, "tests/Resources/reference/order-api-1.3-compatibility/openapi.yaml")),
    ("Microsoft.OpenApi 3.1", () => OpenApiChecks.MicrosoftOpenApi(root, "tests/Resources/openapi/hostile/F.yaml")),
    ("YamlDotNet OpenAPI 3.0", () => OpenApiChecks.YamlTree(root, "tests/Resources/reference/order-api-1.3-compatibility/openapi.yaml")),
    ("YamlDotNet OpenAPI 3.1", () => OpenApiChecks.YamlTree(root, "tests/Resources/openapi/hostile/F.yaml")),
    ("Foundry design adapters", () => DesignAdapterChecks.Run(root)),
    ("Foundry proposal adapters", () => ProposalAdapterChecks.Run(root)),
    ("Foundry AI adapters", AiAdapterChecks.Run),
    ("JsonSchema.Net 2020-12", () => JsonSchemaChecks.Validate(root)),
    ("Gherkin", () => GherkinChecks.Parse(root)),
    ("Grpc.AspNetCore + Google.Protobuf OTLP", () => ServerChecks.Run(ServerChecks.Otlp)),
    ("JwtBearer", () => ServerChecks.Run(ServerChecks.Jwt)),
    ("System.CommandLine", () => CommandLineChecks.Parse()),
    ("Microsoft.Data.Sqlite WAL + FTS5", SqliteChecks.WalAndFullText),
    ("Dapper.AOT on SQLite", SqliteChecks.DapperAot),
    ("Foundry state in SQLite", () => StateStorageChecks.Run(root)),
    ("Foundry stores in SQLite", () => StoresInSqliteChecks.Run(root)),
    ("Foundry team context and AI in SQLite", () => TeamContextInSqliteChecks.Run(root)),
};
// PostgreSQL (#618): run natively against the server FOUNDRY_SPIKE_POSTGRESQL names; without one, the publication alone.
if (PostgresChecks.Given)
{
    checks = [.. checks, ("Npgsql slim and Dapper.AOT on PostgreSQL", PostgresChecks.NpgsqlAndDapperAot),
        ("Foundry state in PostgreSQL", () => PostgresChecks.FoundryState(root))];
}
else
{
    await Console.Out.WriteLineAsync($"SKIP PostgreSQL: {PostgresChecks.Variable} names no server, the publication alone is checked");
}

using var timeout = SpikeToken.Start();
var failed = 0;
foreach (var (name, run) in checks)
{
    try
    {
        await run();
        await Console.Out.WriteLineAsync($"OK {name}");
    }
    catch (Exception e)
    {
        failed++;
        await Console.Out.WriteLineAsync($"FAIL {name}: {e.GetType().Name} {e.Message.ReplaceLineEndings(" ")}");
    }
}

return failed == 0 ? 0 : 1;

namespace AotDependencies
{
    internal static class Repository
    {
        public static string FindRoot()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "Foundry.slnx")))
                    {
                        return dir.FullName;
                    }
                }
            }

            throw new DirectoryNotFoundException("repository root not found, pass it as first argument");
        }

        public static string Read(string root, string relative) => File.ReadAllText(Path.Combine(root, relative));
    }

    internal static class Assert
    {
        public static void That(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
