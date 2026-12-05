using System.Text;
using Foundry.Application.Contract;
using Foundry.Domain.Contract;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Contracts;

/// <summary>
/// Reads the shape of an OpenAPI 3.x contract (E1.14, anti-corruption layer): its <c>info.version</c>, and for each
/// operation, its parameters, request body and responses, the facts <c>diff.classifier v1</c> compares. The text is read
/// as a YAML tree (YamlDotNet RepresentationModel, which reads JSON too) and no reference is resolved by a library, so a
/// contract never makes Foundry fetch a file or a URL: a local reference (<c>#/components/…</c>) is followed here, a
/// reference to another file or one already being followed (a recursive schema) is left as it is, a local reference
/// that names nothing is a fact of its own. A contract whose shape would hold more facts than four per character of its
/// text, or than a limit whatever its length (a schema referenced again and again, a reference chain deeper than its
/// budget), is refused as too large: its shape is never expanded without bound.
/// </summary>
public sealed class YamlContractShapes(long factLimit) : IContractShapes
{
    /// <summary>The most facts a shape holds whatever the length of its text, so a contract padded with text cannot buy itself a shape larger than the heap.</summary>
    public const long FactLimit = 250_000;

    /// <summary>The largest text compared, in code points: the Java reader reads no YAML beyond 3 MiB, so a larger contract is too large, never unreadable.</summary>
    private const int CodePointLimit = 3 * 1024 * 1024;

    private const int FactsPerCharacter = 4;
    private const int FactAllowance = 10_000;

    public YamlContractShapes()
        : this(FactLimit)
    {
    }

    public ContractShape Shape(string content)
    {
        if (content.Length > CodePointLimit && content.EnumerateRunes().Count() > CodePointLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        var root = Root(content);
        var budget = Math.Min((long)FactsPerCharacter * content.Length + FactAllowance, factLimit);
        var version = YamlNodes.Text(YamlNodes.Path(root, "info"), "version") ?? string.Empty;
        return new ContractShape(new ContractVersion(version), new ShapeFacts(new ShapeWalk(root, budget).Facts()));
    }

    private static YamlMappingNode Root(string content)
    {
        var root = Parsed(content);
        var version = YamlNodes.Text(root, "openapi");
        return root is YamlMappingNode map && version is not null && version.StartsWith("3.", StringComparison.Ordinal)
            ? map
            : throw new ContractNotReadableException(ContractNotReadableReason.NotOpenApi);
    }

    private static YamlNode? Parsed(string content)
    {
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(content));
            return stream.Documents.Count == 1 ? stream.Documents[0].RootNode : null;
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.NotOpenApi, unreadable);
        }
    }
}
