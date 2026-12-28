using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Whether Kiota writes a class of its own for a component of a contract, which an example of it can be read with: an object, of which nothing, at any depth, is a
/// choice between schemas. Kiota writes a choice as a wrapper that reads no value of an undeclared kind, and an <c>allOf</c> of anonymous members as no
/// model of the name of the component.
/// </summary>
internal sealed class ObjectSchema(YamlMappingNode root)
{
    private readonly HashSet<YamlMappingNode> read = new(ReferenceEqualityComparer.Instance);

    public bool Is(YamlMappingNode component) => IsObject(component) && IsNamed(component) && HasNoChoice(component);

    private static bool IsObject(YamlMappingNode component)
    {
        var typed = Member(component, "type") is null or YamlScalarNode { Value: "object" };
        return typed && Members(component).Overlaps(["type", "properties", "allOf", "$ref"]) && !Members(component).Contains("enum");
    }

    /// <summary>A component made of others takes their class, unless one is named or it adds fields of its own; each of them is an object.</summary>
    private bool IsNamed(YamlMappingNode component)
    {
        var parts = Listed(component, "allOf").Select(part => (Named: Member(part, "$ref") is not null, Schema: Resolved(part))).ToList();
        return parts.Count == 0
            || ((Members(component).Contains("properties") || parts.Any(part => part.Named)) && parts.TrueForAll(part => part.Schema is { } schema && IsObject(schema)));
    }

    private bool HasNoChoice(YamlMappingNode schema)
    {
        if (!read.Add(schema))
        {
            return true;
        }

        var several = Member(schema, "type") is YamlSequenceNode types && types.Children.Count(type => type is not YamlScalarNode { Value: "null" }) > 1;
        return !several && !Members(schema).Overlaps(["oneOf", "anyOf"]) && Inner(schema).All(HasNoChoice);
    }

    /// <summary>The schemas this one is made of, each reference followed.</summary>
    private IEnumerable<YamlMappingNode> Inner(YamlMappingNode schema) =>
        new[] { Resolved(schema), Member(schema, "items") as YamlMappingNode, Member(schema, "additionalProperties") as YamlMappingNode }
            .Concat(Listed(schema, "allOf"))
            .Concat((Member(schema, "properties") as YamlMappingNode)?.Children.Values.OfType<YamlMappingNode>() ?? [])
            .OfType<YamlMappingNode>();

    /// <summary>The schema, or the one of the components it names; none when it names one that is not there.</summary>
    private YamlMappingNode? Resolved(YamlMappingNode schema) => Member(schema, "$ref") is YamlScalarNode { Value: { } reference }
        ? ContractNodes.Referred(root, reference) as YamlMappingNode
        : schema;

    private static IEnumerable<YamlMappingNode> Listed(YamlMappingNode schema, string member) => (Member(schema, member) as YamlSequenceNode)?.Children.OfType<YamlMappingNode>() ?? [];

    private static HashSet<string?> Members(YamlMappingNode schema) => [.. schema.Children.Keys.OfType<YamlScalarNode>().Select(key => key.Value)];

    private static YamlNode? Member(YamlMappingNode schema, string name) => ContractNodes.Member(schema, name);
}
