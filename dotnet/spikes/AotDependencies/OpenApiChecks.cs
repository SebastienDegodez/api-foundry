using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using YamlDotNet.RepresentationModel;

namespace AotDependencies;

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

    /// <summary>The fallback: a YAML tree walked by hand, no reflection, no OpenAPI library.</summary>
    public static Task YamlTree(string root, string file)
    {
        var stream = new YamlStream();
        using var reader = new StringReader(Repository.Read(root, file).Replace("${server}", "http://localhost:1", StringComparison.Ordinal));
        stream.Load(reader);
        var top = (YamlMappingNode)stream.Documents[0].RootNode;
        var version = ((YamlScalarNode)top.Children[new YamlScalarNode("openapi")]).Value ?? "";
        Assert.That(version.StartsWith("3.", StringComparison.Ordinal), "not OpenAPI 3: " + version);
        var paths = (YamlMappingNode)top.Children[new YamlScalarNode("paths")];
        var operations = 0;
        foreach (var path in paths.Children)
        {
            foreach (var entry in ((YamlMappingNode)path.Value).Children)
            {
                if (entry.Key is YamlScalarNode { Value: "get" or "put" or "post" or "delete" or "patch" or "head" or "options" or "trace" })
                {
                    operations++;
                }
            }
        }

        Assert.That(operations > 0, "no operation");
        return Task.CompletedTask;
    }
}
