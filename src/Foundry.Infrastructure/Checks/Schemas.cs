using Json.Schema;

namespace Foundry.Infrastructure.Checks;

/// <summary>The JSON schemas the delivery checks read, embedded in the assembly and read once.</summary>
internal static class Schemas
{
    internal static readonly Lazy<JsonSchema> ApiExamples = new(() => SchemaErrors.Schema(Text("schema/APIExamples-v1alpha1-schema.json")));

    /// <summary>Foundry's schema of the APIMetadata files it writes (#626).</summary>
    internal static readonly Lazy<JsonSchema> ApiMetadata = new(() => SchemaErrors.Schema(Text("schema/APIMetadata-v1alpha1-schema.json")));

    internal static readonly Lazy<JsonSchema> Arazzo = new(() => SchemaErrors.Schema(Text("schema/arazzo-1.0-schema-2024-08-01.json")));

    /// <summary>The names of the properties the APIExamples schema declares at its root.</summary>
    internal static readonly Lazy<IReadOnlyList<string>> ApiExamplesRootProperties = new(() =>
        [.. System.Text.Json.Nodes.JsonNode.Parse(Text("schema/APIExamples-v1alpha1-schema.json"))!["properties"]!.AsObject().Select(property => property.Key)]);

    private static string Text(string resource)
    {
        using var stream = typeof(Schemas).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Missing embedded schema " + resource);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
