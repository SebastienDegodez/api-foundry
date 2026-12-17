using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace Foundry.AotCheck;

internal static class OpenApiChecks
{
    public static Task MicrosoftOpenApi(string root, string file)
    {
        var settings = new OpenApiReaderSettings();
        settings.AddYamlReader();
        var result = OpenApiDocument.Parse(Repository.Read(root, file).Replace("${server}", "http://localhost:1", StringComparison.Ordinal), "yaml", settings);
        var document = result.Document ?? throw new InvalidOperationException("no document");
        var errors = result.Diagnostic?.Errors ?? [];
        Assert.That(errors.Count == 0, "OpenAPI errors: " + string.Join("; ", errors.Select(e => e.Message)));
        var version = result.Diagnostic?.SpecificationVersion.ToString() ?? "";
        Assert.That(version.StartsWith("OpenApi3_", StringComparison.Ordinal), "not read as OpenAPI 3: " + version);
        Assert.That(document.Paths.Count > 0, "no path");
        var operations = document.Paths.Values.Sum(p => p.Operations?.Count ?? 0);
        Assert.That(operations > 0, "no operation");
        return Task.CompletedTask;
    }
}
