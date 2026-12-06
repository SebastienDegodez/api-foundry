using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using AotDependencies;

// Usage: AotDependencies [repository-root]. Prints "OK <name>" or "FAIL <name>: reason" and exits non-zero on any FAIL.
var root = args.Length > 0 ? args[0] : Repository.FindRoot();
var checks = new (string Name, Func<Task> Run)[]
{
    ("Microsoft.OpenApi 3.0", () => OpenApiChecks.MicrosoftOpenApi(root, "foundry-application/src/test/resources/reference/order-api-1.3-compatibility/openapi.yaml")),
    ("Microsoft.OpenApi 3.1", () => OpenApiChecks.MicrosoftOpenApi(root, "foundry-infrastructure/src/test/resources/openapi/hostile/F.yaml")),
    ("YamlDotNet OpenAPI 3.0", () => OpenApiChecks.YamlTree(root, "foundry-application/src/test/resources/reference/order-api-1.3-compatibility/openapi.yaml")),
    ("YamlDotNet OpenAPI 3.1", () => OpenApiChecks.YamlTree(root, "foundry-infrastructure/src/test/resources/openapi/hostile/F.yaml")),
    ("JsonSchema.Net 2020-12", () => JsonSchemaChecks.Validate(root)),
    ("Gherkin", () => GherkinChecks.Parse(root)),
    ("Grpc.AspNetCore + Google.Protobuf OTLP", () => ServerChecks.Run(ServerChecks.Otlp)),
    ("JwtBearer", () => ServerChecks.Run(ServerChecks.Jwt)),
    ("System.CommandLine", () => CommandLineChecks.Parse()),
    ("Foundry OpenAPI reader 3.0", () => AdapterChecks.Reader(root, "foundry-application/src/test/resources/reference/order-api-1.3-compatibility/openapi.yaml")),
    ("Foundry OpenAPI reader 3.1", () => AdapterChecks.Reader(root, "foundry-infrastructure/src/test/resources/openapi/hostile/F.yaml")),
    ("Foundry OpenAPI reader refuses a reference that leaves the document", () => AdapterChecks.ReaderRefuses()),
    ("Foundry digest draws and examples writer", () => AdapterChecks.DrawsAndWriter()),
};

var failed = 0;
foreach (var (name, run) in checks)
{
    try
    {
        await run();
        Console.Out.WriteLine($"OK {name}");
    }
    catch (Exception e)
    {
        failed++;
        Console.Out.WriteLine($"FAIL {name}: {e.GetType().Name} {e.Message.ReplaceLineEndings(" ")}");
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
                    if (Directory.Exists(Path.Combine(dir.FullName, "foundry-application")))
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
