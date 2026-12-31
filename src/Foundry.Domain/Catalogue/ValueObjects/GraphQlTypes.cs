namespace Foundry.Domain.Catalogue;

/// <summary>The types of a GraphQL schema by their name, first-class collection: the five scalars every schema knows, then those it declares.</summary>
public sealed class GraphQlTypes
{
    private static readonly string[] BuiltIn = ["String", "ID", "Int", "Float", "Boolean"];

    private readonly Dictionary<string, GraphQlType> types;

    /// <summary>The characters a page writes of what each type stands for, counted once.</summary>
    private readonly Dictionary<string, long> weights = [];

    public GraphQlTypes(IEnumerable<GraphQlType> declared)
    {
        types = BuiltIn.Select(name => new GraphQlType(new(name, GraphQlKind.Scalar), GraphQlTypeBody.Empty)).Concat(declared)
            .GroupBy(type => type.Name(), StringComparer.Ordinal)
            .ToDictionary(named => named.Key, named => named.Last(), StringComparer.Ordinal);
    }

    /// <summary>Whether every schema knows the type of that name: it says nothing of this one.</summary>
    public static bool IsBuiltIn(string name) => BuiltIn.Contains(name);

    /// <summary>The type of that name; none when the schema declares none.</summary>
    public GraphQlType? Named(string name) => types.GetValueOrDefault(name);

    /// <summary>The type of this field, whatever wraps it.</summary>
    public GraphQlType? Of(GraphQlField field) => Named(field.Type().Named());

    /// <summary>The characters of what the type of this field stands for, an enumeration many fields give being written by each.</summary>
    internal long WeightOfNames(GraphQlField field)
    {
        var name = field.Type().Named();
        if (!weights.TryGetValue(name, out var weight))
        {
            weight = Named(name)?.Weight() ?? 0;
            weights[name] = weight;
        }

        return weight;
    }

    /// <summary>Whether this field gives a value, without field of its own.</summary>
    public bool GivesLeaf(GraphQlField field) => Of(field)?.IsLeaf() is true;
}
