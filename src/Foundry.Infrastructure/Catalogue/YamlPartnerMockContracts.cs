using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IPartnerMockContracts"/> (FR-604, FR-602): writes the contract of a mock anew, as JSON, from the one of
/// the API read as a YAML tree within the reading limits of the other readers (JSON is YAML too). It is a white list: the
/// operations shown, their parameters, their bodies and their schemas, by the keywords that say their shape
/// (<see cref="PartnerMockSchemas"/>); no description, tag, server, security, link, callback, header of a response, example nor
/// extension is copied, so that what the owner team wrote elsewhere never reaches a partner. The title is the name of the mock;
/// a label tells the mocks of the partners from the APIs in Microcks (<see cref="MicrocksPartnerMocks"/>), and the print of the examples is in
/// the contract, so that the print of the contract is that of both. The examples are filtered by the very contract written
/// (<see cref="PartnerMockExamples"/>).
/// </summary>
internal sealed partial class YamlPartnerMockContracts : IPartnerMockContracts
{
    /// <summary>The print of the examples, in <c>info</c>.</summary>
    internal const string ExamplesPrint = "x-foundry-examples";

    /// <summary>The dispatchers whose rules name nothing but parameters, or what a rule that is copied may be searched for.</summary>
    private static readonly string[] Dispatchers = ["URI_PARTS", "URI_PARAMS", "URI_ELEMENTS", "QUERY_ARGS", "JSON_BODY"];

    /// <summary>
    /// How many times the length of the contract the schemas of its mock may take when those whose name is withheld are written
    /// for each place that uses them: enough for the errors and the few schemas the operations of a contract share, not for as
    /// many operations as schemas that all lead to one another. Of the contract, not of the mock: a mask does not change it.
    /// </summary>
    private const int Growth = 3;

    private static readonly JsonWriterOptions Relaxed = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The last contract read: a pass writes the mocks of an API one company after the other.</summary>
    private volatile Reading? last;

    public PartnerMockFiles? Written(PartnerMockSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (RootOf(source.Contract) is not { } root || root.Text("openapi") is not { } version || !Version3().IsMatch(version))
        {
            return null;
        }

        try
        {
            // Which schemas this partner receives is known once they were all written, and so are the names their own may not cite.
            var received = SchemasOf(source, root, PartnerMockTypeNames.Declared());
            if (PathsOf(source, root, received) is null)
            {
                // The operations kept are not those of this text, which is not the one they were read from; or the check of the
                // workflow would refuse a path that does not start with a slash.
                return null;
            }

            received.Components();
            var names = PartnerMockTypeNames.Of(root, source, received);
            return ByPlace(source, root, version, names) ?? Written(source, root, version, SchemasOf(source, root, names));
        }
        catch (PartnerMockTooLargeException)
        {
            return null;
        }
    }

    /// <summary>The mock whose withheld schemas are written for each place that uses them; none when that is too large.</summary>
    private static PartnerMockFiles? ByPlace(PartnerMockSource source, ContractNode root, string version, PartnerMockTypeNames names)
    {
        try
        {
            return Written(source, root, version, SchemasOf(source, root, names, source.Contract.Length * Growth));
        }
        catch (PartnerMockTooLargeException)
        {
            return null;
        }
    }

    private static PartnerMockSchemas SchemasOf(PartnerMockSource source, ContractNode root, PartnerMockTypeNames names, int? room = null) =>
        new(root, text => source.Operations.Any(operation => operation.Tells(text)), source.IsInternal, names, room);

    private static PartnerMockFiles? Written(PartnerMockSource source, ContractNode root, string version, PartnerMockSchemas schemas)
    {
        var (operations, paths) = PathsOf(source, root, schemas)!.Value;
        var components = schemas.Components();
        var examples = new PartnerMockExamples(schemas).Of(operations);
        var served = "operations: " + Json(examples.Operations) + "\n";
        var contract = new JsonObject
        {
            ["openapi"] = version,
            ["info"] = new JsonObject
            {
                ["title"] = source.Name.Value,
                ["version"] = source.Version.Value,
                [ExamplesPrint] = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(served))),
                ["x-microcks"] = new JsonObject { ["labels"] = new JsonObject { [MicrocksPartnerMocks.LabelKey] = MicrocksPartnerMocks.Label } },
            },
            ["paths"] = paths,
            ["components"] = new JsonObject { ["schemas"] = components },
        };
        var text = Json(contract) + "\n";
        return text.Length > ReadingLimits.Characters || served.Length > ReadingLimits.Characters
            ? null
            : new PartnerMockFiles(source.Version, text, HeaderOf(source) + served, new PartnerMockCounts(operations.Count, examples.Count));
    }

    /// <summary>The operations shown, written with these schemas; none when the contract does not hold one of them.</summary>
    private static (IReadOnlyList<PartnerMockOperationWriter> Operations, JsonObject Paths)? PathsOf(PartnerMockSource source, ContractNode root, PartnerMockSchemas schemas)
    {
        var operations = source.Operations.Select(operation => new PartnerMockOperationWriter(root, schemas, operation)).ToList();
        if (operations.Exists(operation => !operation.IsInTheContract || !operation.Path.StartsWith('/')))
        {
            return null;
        }

        var paths = new JsonObject();
        foreach (var operation in operations)
        {
            var item = paths[operation.Path] as JsonObject ?? [];
            paths[operation.Path] = item;
            item[operation.Method] = operation.Written();
            operation.Dispatch(Dispatchers);
        }

        return (operations, paths);
    }

    /// <summary>The header of an APIExamples file of Microcks, which names the service its examples are of.</summary>
    private static string HeaderOf(PartnerMockSource source) =>
        "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata: "
        + Json(new JsonObject { ["name"] = source.Name.Value, ["version"] = source.Version.Value }) + "\n";

    private ContractNode? RootOf(string text)
    {
        if (last is { } kept && ReferenceEquals(kept.Text, text))
        {
            return kept.Root;
        }

        var read = new Reading(text, Read(text));
        last = read;
        return read.Root;
    }

    private static ContractNode? Read(string text)
    {
        if (!ContractGuard.IsWithinLimits(text))
        {
            return null;
        }

        try
        {
            var stream = BoundedYamlStream.Create();
            stream.Load(new StringReader(text));
            return stream.Documents is [{ RootNode: YamlMappingNode root }] && ContractGuard.WithoutAliases(root) is { } plain ? new ContractNode(plain) : null;
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    internal static string Json(JsonNode node)
    {
        using var written = new MemoryStream();
        using (var writer = new Utf8JsonWriter(written, Relaxed))
        {
            node.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(written.GetBuffer(), 0, (int)written.Length);
    }

    [GeneratedRegex(@"\A3\.[0-9]+\.[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex Version3();

    private sealed record Reading(string Text, ContractNode? Root);
}

/// <summary>A contract whose mock would be larger than a contract may be: none is written, rather than a part of it.</summary>
internal sealed class PartnerMockTooLargeException : Exception;

/// <summary>A node of a contract read as a YAML tree, whose reads give nothing for what is not there or not of the expected kind.</summary>
internal sealed record ContractNode(YamlNode Yaml)
{
    private const string Components = "#/components/";

    internal bool IsMapping => Yaml is YamlMappingNode;

    /// <summary>The value under this key; none.</summary>
    internal ContractNode? Child(string key) =>
        Yaml is YamlMappingNode mapping && mapping.Children.TryGetValue(new YamlScalarNode(key), out var child) ? new ContractNode(child) : null;

    /// <summary>The text under this key, as written; none when it is no scalar.</summary>
    internal string? Text(string key) => Child(key)?.Scalar();

    internal string? Scalar() => (Yaml as YamlScalarNode)?.Value;

    /// <summary>The entries with a scalar key, in their order.</summary>
    internal IEnumerable<KeyValuePair<string, ContractNode>> Entries() => Yaml is YamlMappingNode mapping
        ? mapping.Children.Where(entry => entry.Key is YamlScalarNode { Value: not null }).Select(entry => KeyValuePair.Create(((YamlScalarNode)entry.Key).Value!, new ContractNode(entry.Value)))
        : [];

    internal IEnumerable<ContractNode> Items() => Yaml is YamlSequenceNode sequence ? sequence.Children.Select(item => new ContractNode(item)) : [];

    /// <summary>
    /// The component a local reference names, followed along a short chain, when <paramref name="declared"/> is a reference;
    /// none for one that names nothing here, a file or an address included; else the node itself.
    /// </summary>
    internal ContractNode? Resolved(ContractNode? declared, string kind)
    {
        var node = declared;
        var links = 0;
        while (node?.Text("$ref") is { } reference)
        {
            node = links < ReadingLimits.NestedReferences * 3 && NameOf(reference, kind) is { } name ? Child("components")?.Child(kind)?.Child(name) : null;
            links++;
        }

        return node;
    }

    /// <summary>The name of the component a local reference of this kind names; none for any other reference.</summary>
    internal static string? NameOf(string reference, string kind)
    {
        var prefix = Components + kind + "/";
        return reference.StartsWith(prefix, StringComparison.Ordinal)
            ? Uri.UnescapeDataString(reference[prefix.Length..]).Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal)
            : null;
    }

    /// <summary>The JSON of a scalar by the core schema of YAML 1.2; none when it is no scalar, or no value JSON has.</summary>
    internal JsonNode? Json()
    {
        if (Yaml is not YamlScalarNode { Value: { } value } scalar)
        {
            return null;
        }

        return CoreSchemaScalar.TypeOf(scalar) switch
        {
            CoreSchemaType.Boolean => JsonValue.Create(CoreSchemaScalar.Boolean(value) == true),
            CoreSchemaType.Integer when CoreSchemaScalar.JsonNumber(value, whole: true) is { } whole => JsonNode.Parse(whole),
            CoreSchemaType.Float when CoreSchemaScalar.JsonNumber(value, whole: false) is { } number => JsonNode.Parse(number),
            CoreSchemaType.Null => null,
            _ => JsonValue.Create(value),
        };
    }
}
