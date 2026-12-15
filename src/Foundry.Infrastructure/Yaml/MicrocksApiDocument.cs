using Foundry.Application.PipelineGeneration;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Yaml;

/// <summary>
/// What an APIExamples or APIMetadata document of Microcks says of its API: the <c>metadata.name</c> and <c>version</c>
/// it names. Microcks applies the document only to that API, so a merge refuses a file that names another one.
/// </summary>
internal static class MicrocksApiDocument
{
    /// <summary>The API the document names; an empty name or version for one it leaves out.</summary>
    public static ApiIdentity Identity(YamlMappingNode document)
    {
        var metadata = Member(document, "metadata") ?? new YamlMappingNode();
        return ApiIdentity.Of(Scalar(metadata, "name") ?? string.Empty, Scalar(metadata, "version") ?? string.Empty);
    }

    /// <summary>Whether the document names this API: same <c>metadata.name</c> and <c>version</c>.</summary>
    public static bool Names(YamlMappingNode document, ApiIdentity api) => Identity(document) == api;

    /// <summary>The refusal of a file of this kind that does not name the API of the contract.</summary>
    public static ExamplesFileNotMergeableException NotNaming(string kind, ApiIdentity api) =>
        // Stryker disable once String : the reason is for the logs, the command line words the refusal
        new($"it is not the {kind} of {api.DisplayName()}");

    private static YamlMappingNode? Member(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value as YamlMappingNode : null;

    private static string? Scalar(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? (value as YamlScalarNode)?.Value : null;
}
