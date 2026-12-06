using System.Text;
using System.Text.RegularExpressions;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.HarImport;
using Foundry.Infrastructure.Shared.Yaml;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// The hosts an OpenAPI document's servers name (E2.17): its <c>servers</c> at the root, on each path and on each operation,
/// a <c>{variable}</c> taking its default, without port, lower-case. Reads the document's tree as Jackson's YAML reader does
/// (<see cref="JacksonYaml"/>), never the OpenAPI model: a relative server, or a document it cannot read, gives no host,
/// never a refusal. And the query parameters it declares as API keys, from the same tree. Port of the Java
/// <c>OpenApiServerHosts</c>.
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

    /// <summary>
    /// The <c>name</c> of each <c>apiKey</c> security scheme <c>in: query</c>, in <c>components.securitySchemes</c> (OpenAPI 3) or
    /// <c>securityDefinitions</c> (Swagger 2).
    /// </summary>
    public IReadOnlyList<string> QueryKeysOf(ContractDocument document)
    {
        var root = Tree(document.Content);
        return root is null
            ? []
            :
            [
                .. new[] { root.Path("components").Path("securitySchemes"), root.Path("securityDefinitions") }
                    .SelectMany(Elements)
                    .Where(scheme => scheme.Path("type").AsText(string.Empty) == "apiKey"
                        && scheme.Path("in").AsText(string.Empty) == "query")
                    .Select(scheme => PlainText.Strip(scheme.Path("name").AsText(string.Empty)))
                    .Where(name => name.Length > 0)
                    .Distinct(),
            ];
    }

    /// <summary>The tree of the document; none when it cannot be read.</summary>
    private static JacksonNode? Tree(string content)
    {
        try
        {
            return JacksonYaml.ReadTree(Encoding.UTF8.GetBytes(content));
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Each path item and each of its operations.</summary>
    private static IEnumerable<JacksonNode> Paths(JacksonNode root) =>
        Elements(root.Path("paths")).SelectMany(item => Elements(item).Where(IsObject).Prepend(item));

    private static IEnumerable<JacksonNode> Servers(JacksonNode node) => node.Path("servers").Elements;

    private static IEnumerable<JacksonNode> Elements(JacksonNode node) => IsObject(node) ? node.Elements : [];

    private static bool IsObject(JacksonNode node) => node.Kind == JacksonNodeKind.Object;

    private static string? Host(JacksonNode server)
    {
        var resolved = Variable().Replace(server.Path("url").AsText(string.Empty), variable =>
            server.Path("variables").Path(variable.Groups[1].Value).Path("default").AsText(string.Empty));
        return JavaUri.Parse(resolved)?.Host is { } host ? PlainText.LowerCaseRoot(host) : null;
    }

    [GeneratedRegex(@"\{([^}]*)\}")]
    private static partial Regex Variable();
}
