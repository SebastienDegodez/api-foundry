using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>
/// Reads APIMetadata documents of Microcks (#626): the API each one names and the operations whose dispatcher it fixes. A
/// text that is no readable YAML, or a document of another kind, fixes nothing.
/// </summary>
internal static class ApiMetadataYaml
{
    private const string Kind = "APIMetadata";

    /// <summary>The APIMetadata documents of this text, in order.</summary>
    public static IEnumerable<YamlMappingNode> Documents(string text)
    {
        var stream = BoundedYamlStream.Create();
        try
        {
            stream.Load(new StringReader(text));
        }
        catch (YamlException)
        {
            return [];
        }

        return stream.Documents.Select(document => document.RootNode).OfType<YamlMappingNode>().Where(document => Scalar(document, "kind") == Kind);
    }

    /// <summary>Whether the document is the APIMetadata of this API: same <c>metadata.name</c> and <c>version</c>.</summary>
    public static bool Names(YamlMappingNode document, ApiIdentity api) =>
        Member(document, "metadata") is { } metadata && Scalar(metadata, "name") == api.Name.Value && Scalar(metadata, "version") == api.Version.Value;

    /// <summary>The operations whose dispatcher the document fixes: those with a <c>dispatcher</c>.</summary>
    public static IEnumerable<OperationKey> FixedOperations(YamlMappingNode document) =>
        (Member(document, "operations") ?? new YamlMappingNode()).Children
            .Where(operation => operation.Value is YamlMappingNode settings && Scalar(settings, "dispatcher") is { Length: > 0 })
            .Select(operation => new OperationKey(((YamlScalarNode)operation.Key).Value ?? string.Empty));

    private static YamlMappingNode? Member(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value as YamlMappingNode : null;

    private static string? Scalar(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? (value as YamlScalarNode)?.Value : null;
}
