using System.Text.Json;
using Json.Schema;

namespace Foundry.IntegrationTest.Cli;

/// <summary>A document the command line wrote with <c>--json</c>, held against its schema in <c>schemas/</c>.</summary>
internal static class PublishedDocument
{
    /// <summary>The document, on one line of ASCII, valid against this schema, with every key it publishes and in its order.</summary>
    public static async Task<JsonElement> ReadAsync(string schema, string output)
    {
        Assert.All(output[..^1], character => Assert.InRange(character, ' ', '~'));
        var published = await File.ReadAllTextAsync(Path.Combine(CliRun.Workspace, schema + ".v1.json"), TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(output);
        Assert.True(JsonSchema.FromText(published, new BuildOptions { SchemaRegistry = new SchemaRegistry() }).Evaluate(document.RootElement).IsValid, output);
        using var described = JsonDocument.Parse(published);
        Assert.Equal(
            described.RootElement.GetProperty("required").EnumerateArray().Select(name => name.GetString()),
            document.RootElement.EnumerateObject().Select(member => member.Name));
        return document.RootElement.Clone();
    }
}
