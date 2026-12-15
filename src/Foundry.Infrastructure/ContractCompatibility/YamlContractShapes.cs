using Foundry.Application.ContractAudits.Published;
using System.Text;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using YamlDotNet.Core;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the shape of an OpenAPI 3.x contract (E1.14, anti-corruption layer): its <c>info.version</c>, and for each operation, its parameters, request body and responses, the facts <c>diff.classifier v1</c> compares. The text is read as a YAML tree
/// composed from the parser events (<see cref="YamlTree"/>, which reads JSON too and refuses a nesting deeper than 50, aliases that loop or expand, several documents) and no reference is resolved by a library, so a contract never makes Foundry fetch a
/// file or a URL: a local reference (<c>#/components/…</c>) is followed here, a reference to another file or one already being followed (a recursive schema) is left as it is, a local reference that names nothing is a fact of its own. A contract whose
/// shape would hold more facts than four per character of its text, or than a limit whatever its length (a schema referenced again and again, a reference chain deeper than its budget), is refused as too large: its shape is never expanded without bound.
/// </summary>
internal sealed class YamlContractShapes(long factLimit) : IContractShapes
{
    /// <summary>The most facts a shape holds whatever the length of its text, so a contract padded with text cannot buy itself a shape larger than the heap.</summary>
    public const long FactLimit = 250_000;

    /// <summary>The largest text compared, in code points: no YAML beyond 3 MiB is read, so a larger contract is too large, never unreadable.</summary>
    private const int CodePointLimit = 3 * 1024 * 1024;

    private const int FactsPerCharacter = 4;
    private const int FactAllowance = 10_000;

    public YamlContractShapes()
        : this(FactLimit)
    {
    }

    /// <summary>The reader of the host: its fact limit is <c>foundry.compatibility.max-facts</c>, <see cref="FactLimit"/> by default.</summary>
    internal static YamlContractShapes From(IConfiguration configuration) =>
        new(FoundrySettings.LargeNumber(configuration, "foundry.compatibility.max-facts", FactLimit));

    public ContractShape Shape(string content)
    {
        var nodes = new ShapeNodes();
        var root = Bounded(content, nodes);
        var budget = Math.Min((long)FactsPerCharacter * content.Length + FactAllowance, factLimit);
        var version = nodes.Text(nodes.Child(root, "info"), "version") ?? string.Empty;
        return new ContractShape(new ContractVersion(version), new ShapeFacts(new ShapeWalk(root, budget, nodes).Facts()));
    }

    /// <summary>
    /// What the text names (FR-301): its <c>info.title</c>, and each operation of its paths, in the order of the shape,
    /// with its <c>operationId</c>. The text is bounded as for its shape.
    /// </summary>
    public ContractNames Names(string content)
    {
        var nodes = new ShapeNodes();
        var root = Bounded(content, nodes);
        return new ContractNames(nodes.Text(nodes.Child(root, "info"), "title") ?? string.Empty, ShapeWalk.Operations(root, nodes));
    }

    /// <summary>
    /// The root of an OpenAPI 3.x text no larger than the bound of its code points; refused as too large, or as no OpenAPI
    /// 3.x document.
    /// </summary>
    internal static YamlMapping Bounded(string content, ShapeNodes nodes)
    {
        if (content.Length > CodePointLimit && content.EnumerateRunes().Count() > CodePointLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        return Root(content, nodes);
    }

    private static YamlMapping Root(string content, ShapeNodes nodes)
    {
        var root = Parsed(content);
        var version = ShapeNodes.Text(nodes.Child(root, "openapi"));
        return root is YamlMapping mapping && version is not null && version.StartsWith("3.", StringComparison.Ordinal)
            ? mapping
            : throw new ContractNotReadableException(ContractNotReadableReason.NotOpenApi);
    }

    private static YamlNode? Parsed(string content)
    {
        try
        {
            return YamlTree.Compose(content);
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.NotOpenApi, unreadable);
        }
    }
}
