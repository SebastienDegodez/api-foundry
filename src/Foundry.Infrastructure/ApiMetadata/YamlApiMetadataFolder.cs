using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>
/// Reads the folder the API's examples are written to (#626 AC-07): the names of its files, and the dispatcher each of its
/// APIMetadata files fixes for an operation of the API (same <c>metadata.name</c> and <c>version</c>), with the file's name.
/// A folder that does not exist holds nothing; a file that is no readable YAML, or another kind, fixes nothing.
/// </summary>
internal sealed class YamlApiMetadataFolder(string directory) : IApiMetadataFolderGateway
{
    private static readonly string[] Extensions = [".yaml", ".yml"];

    public async ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(directory))
        {
            return new ApiMetadataFolder([], []);
        }

        var files = Directory.GetFiles(directory).Order(StringComparer.Ordinal).ToList();
        var fixedDispatchers = new List<FixedDispatcher>();
        foreach (var file in files.Where(file => Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)))
        {
            fixedDispatchers.AddRange(Fixed(api, Path.GetFileName(file), await File.ReadAllTextAsync(file, cancellationToken)));
        }

        return new ApiMetadataFolder(fixedDispatchers, [.. files.Select(file => Path.GetFileName(file))]);
    }

    private static IEnumerable<FixedDispatcher> Fixed(ApiIdentity api, string name, string text) =>
        Documents(text)
            .Where(document => Scalar(document, "kind") == "APIMetadata" && Member(document, "metadata") is { } metadata
                && Scalar(metadata, "name") == api.Name.Value && Scalar(metadata, "version") == api.Version.Value)
            .SelectMany(document => (Member(document, "operations") ?? new YamlMappingNode()).Children
                .Where(operation => operation.Value is YamlMappingNode settings && Scalar(settings, "dispatcher") is { Length: > 0 })
                .Select(operation => new FixedDispatcher(new OperationKey(((YamlScalarNode)operation.Key).Value ?? string.Empty), name)));

    private static IEnumerable<YamlMappingNode> Documents(string text)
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

        return stream.Documents.Select(document => document.RootNode).OfType<YamlMappingNode>();
    }

    private static YamlMappingNode? Member(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? value as YamlMappingNode : null;

    private static string? Scalar(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? (value as YamlScalarNode)?.Value : null;
}
