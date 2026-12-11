using System.Text.RegularExpressions;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// The hosts an OpenAPI document's servers name (E2.17): its <c>servers</c> at the root, on each path and on each operation,
/// a <c>{variable}</c> taking its default, without port, lower-case. A relative server, or a document it cannot read, gives
/// no host, never a refusal. And the query parameters it declares as API keys: the <c>name</c> of each <c>apiKey</c> security
/// scheme <c>in: query</c>. The document is read as a YAML tree and nothing is resolved.
/// </summary>
public sealed partial class OpenApiServerHosts : IContractServers
{
    public IReadOnlyList<string> HostsOf(ContractDocument document)
    {
        var root = Tree(document.Content);
        return root is null
            ? []
            : [.. Paths(root).Prepend(root).SelectMany(Servers).Select(Host).OfType<string>().Distinct()];
    }

    public IReadOnlyList<string> QueryKeysOf(ContractDocument document)
    {
        var root = Tree(document.Content);
        return root is null
            ? []
            :
            [
                .. new[] { Member(Member(root, "components"), "securitySchemes"), Member(root, "securityDefinitions") }
                    .SelectMany(Values)
                    .Where(scheme => Text(Member(scheme, "type")) == "apiKey" && Text(Member(scheme, "in")) == "query")
                    .Select(scheme => Text(Member(scheme, "name")).Trim())
                    .Where(name => name.Length > 0)
                    .Distinct(),
            ];
    }

    private static YamlMappingNode? Tree(string content)
    {
        if (!ContractGuard.IsWithinLimits(content))
        {
            return null;
        }

        try
        {
            var stream = BoundedYamlStream.Create();
            stream.Load(new StringReader(content));
            return stream.Documents.Count == 1 ? stream.Documents[0].RootNode as YamlMappingNode : null;
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Each path item and each of its operations.</summary>
    private static IEnumerable<YamlMappingNode> Paths(YamlMappingNode root) =>
        Values(Member(root, "paths")).SelectMany(item => Values(item).OfType<YamlMappingNode>().Prepend(item));

    private static IEnumerable<YamlMappingNode> Servers(YamlMappingNode node) =>
        Member(node, "servers") is YamlSequenceNode servers ? servers.Children.OfType<YamlMappingNode>() : [];

    private static IEnumerable<YamlMappingNode> Values(YamlNode? node) =>
        node is YamlMappingNode mapping ? mapping.Children.Values.OfType<YamlMappingNode>() : [];

    private static YamlNode? Member(YamlNode? node, string name) =>
        node is YamlMappingNode mapping && mapping.Children.TryGetValue(new YamlScalarNode(name), out var value) ? value : null;

    private static string Text(YamlNode? node) => (node as YamlScalarNode)?.Value ?? string.Empty;

    private static string? Host(YamlMappingNode server)
    {
        var variables = Member(server, "variables");
        var resolved = Variable().Replace(Text(Member(server, "url")), variable => Text(Member(Member(variables, variable.Groups[1].Value), "default")));
        return Uri.TryCreate(resolved, UriKind.Absolute, out var uri) && uri.HostNameType != UriHostNameType.Unknown && uri.Host.Length > 0
            ? uri.IdnHost.ToLowerInvariant()
            : null;
    }

    [GeneratedRegex(@"\{([^}]*)\}")]
    private static partial Regex Variable();
}
