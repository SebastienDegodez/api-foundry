using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The facts a schema gives at its place, the same for an OpenAPI contract and for the messages of an AsyncAPI one: its types,
/// its enumeration, its properties and those required, its items, its alternatives. It follows the references its contract
/// knows (<see cref="SchemaReferences"/>), a schema being followed left as it is, and stops, as too large, when a place or a chain of
/// references is deeper than <see cref="DepthLimit"/>, or beyond the budget of the sheet.
/// </summary>
internal sealed class SchemaShape(ShapeNodes nodes, ShapeSheet facts, SchemaReferences references)
{
    private const int DepthLimit = 64;
    private const string Null = "null";

    private readonly List<string> following = [];
    private readonly Dictionary<YamlNode, HashSet<string>> requiredOf = new(ReferenceEqualityComparer.Instance);

    /// <summary>The facts of a schema at its place; none for no schema.</summary>
    internal void Describe(FactPlace place, YamlNode? schema) => Schema(place, schema, new HashSet<string>());

    /// <summary>The facts of a schema at its place; <paramref name="required"/> names the properties the schema holding this one through <c>allOf</c> requires.</summary>
    private void Schema(FactPlace place, YamlNode? schema, IReadOnlySet<string> required)
    {
        if (schema is not YamlMapping)
        {
            return;
        }

        facts.Step(1);
        if (place.Segments.Count > DepthLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        var reference = references.Of(schema);
        if (reference is not null)
        {
            Referenced(place, reference, required);
            return;
        }

        Described(place, schema, RequiredHere(schema, required));
    }

    private void Described(FactPlace place, YamlNode schema, HashSet<string> requiredHere)
    {
        facts.Step(requiredHere.Count);
        var types = Types(schema);
        if (types.Any(type => type != Null))
        {
            facts.Add(place, FacetKind.Typed);
        }

        types.ForEach(type => AddType(place, type));
        Enumeration(place, nodes.Child(schema, "enum"));
        Properties(place, nodes.Child(schema, "properties"), requiredHere);
        Schema(place.Then("[]"), nodes.Child(schema, "items"), new HashSet<string>());
        ShapeNodes.Items(nodes.Child(schema, "allOf")).ToList().ForEach(member => Schema(place, member, requiredHere));
        Alternatives(place, "oneOf", nodes.Child(schema, "oneOf"));
        Alternatives(place, "anyOf", nodes.Child(schema, "anyOf"));
    }

    private void Enumeration(FactPlace place, YamlNode? values)
    {
        if (values is not YamlSequence sequence)
        {
            return;
        }

        facts.Add(place, FacetKind.Enumeration);
        sequence.Items.ToList().ForEach(value => facts.Add(new ShapeFact(place, new Facet(FacetKind.EnumValue, EnumText(value)))));
    }

    /// <summary>An enum value as text: a plain <c>~</c>, <c>null</c> or empty scalar is the null of YAML, written <c>null</c>.</summary>
    private static string EnumText(YamlNode value) =>
        value is YamlScalar { Plain: true, Value: "" or "~" or "null" or "Null" or "NULL" } or not YamlScalar ? Null : ((YamlScalar)value).Value;

    private void Properties(FactPlace place, YamlNode? properties, HashSet<string> requiredHere)
    {
        foreach (var (name, property) in nodes.Entries(properties))
        {
            facts.Add(place.Then(name), FacetKind.Property);
            AddRequired(requiredHere.Contains(name), place.Then(name));
            Schema(place.Then(name), property, new HashSet<string>());
        }
    }

    /// <summary>
    /// Each alternative of <c>oneOf</c> or <c>anyOf</c> at a place of its own (<c>[oneOf]</c> › <c>Paypal</c>), named by
    /// the schema it references or its rank, so an alternative removed or added holds its facts.
    /// </summary>
    private void Alternatives(FactPlace place, string keyword, YamlNode? alternatives)
    {
        var listed = ShapeNodes.Items(alternatives).Where(member => member is YamlMapping).ToList();
        for (var rank = 0; rank < listed.Count; rank++)
        {
            var reference = references.Of(listed[rank]);
            var name = reference is null ? "#" + rank : Named(reference);
            facts.Add(new ShapeFact(place.Alternative(keyword, name), new Facet(FacetKind.Alternative, name)));
            Schema(place.Alternative(keyword, name), listed[rank], new HashSet<string>());
        }
    }

    private HashSet<string> RequiredHere(YamlNode schema, IReadOnlySet<string> required)
    {
        if (!requiredOf.TryGetValue(schema, out var own))
        {
            own = RequiredOf(schema);
            requiredOf[schema] = own;
        }

        return [.. required, .. own];
    }

    /// <summary>The properties a schema requires, itself or by the members of its <c>allOf</c>, theirs included and through their references too; one several combine, or that holds itself, is read once.</summary>
    private HashSet<string> RequiredOf(YamlNode schema)
    {
        var names = new HashSet<string>();
        var seen = new HashSet<YamlNode>(ReferenceEqualityComparer.Instance);
        var parts = new Queue<YamlNode>([schema]);
        while (parts.TryDequeue(out var part))
        {
            if (!seen.Add(part))
            {
                continue;
            }

            if (references.Of(part) is { } reference && references.Target(reference) is { } target)
            {
                parts.Enqueue(target);
                continue;
            }

            names.UnionWith(ShapeNodes.Items(nodes.Child(part, "required")).Select(ShapeNodes.Text).OfType<string>());
            ShapeNodes.Items(nodes.Child(part, "allOf")).ToList().ForEach(parts.Enqueue);
        }

        return names;
    }

    private void Referenced(FactPlace place, string reference, IReadOnlySet<string> required)
    {
        if (references.Target(reference) is not { } target)
        {
            Unresolved(place, references.Unresolved(reference));
            return;
        }

        facts.Add(new ShapeFact(place, new Facet(FacetKind.Named, Named(reference))));
        if (following.Contains(reference))
        {
            return;
        }

        if (following.Count >= DepthLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        following.Add(reference);
        Schema(place, target, required);
        following.RemoveAt(following.Count - 1);
    }

    private void Unresolved(FactPlace place, Facet? facet)
    {
        if (facet is not null)
        {
            facts.Add(new ShapeFact(place, facet));
        }
    }

    private void AddRequired(bool required, FactPlace place)
    {
        if (required)
        {
            facts.Add(place, FacetKind.Required);
        }
    }

    /// <summary>A type; <c>null</c> (3.1) or <c>nullable</c> (3.0) is the nullable fact.</summary>
    private void AddType(FactPlace place, string type) =>
        facts.Add(new ShapeFact(place, type == Null ? Facet.Of(FacetKind.Nullable) : new Facet(FacetKind.Type, type)));

    /// <summary>The name a reference gives its schema: <c>Order</c>.</summary>
    private static string Named(string reference) => reference[(reference.LastIndexOf('/') + 1)..];

    private List<string> Types(YamlNode schema)
    {
        var type = nodes.Child(schema, "type");
        var types = type is YamlSequence sequence ? sequence.Items.Select(ShapeNodes.Text).OfType<string>() : new[] { ShapeNodes.Text(type) }.OfType<string>();
        return [.. types, .. ShapeNodes.IsTrue(nodes.Child(schema, "nullable")) ? new[] { Null } : []];
    }
}
