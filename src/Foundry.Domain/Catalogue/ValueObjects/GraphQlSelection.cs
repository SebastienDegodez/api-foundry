namespace Foundry.Domain.Catalogue;

/// <summary>
/// The fields a call asks for: the values of a type, then those of the types its fields give, down to the deepest of three levels that
/// stays short and crosses few types. A deprecated field, one that needs an argument, and a type already crossed are left out. The types an operation gives
/// one of are asked by fragments, whose fields Microcks answers, as it does not those written in place.
/// </summary>
internal sealed class GraphQlSelection(GraphQlTypes types)
{
    private const string TypeName = "__typename";
    private const int Levels = 3;

    /// <summary>The lines beyond which a call asks one level less.</summary>
    private const int Comfortable = 80;

    /// <summary>The types crossed beyond which a call asks one level less: those that give nothing to ask add no line.</summary>
    private const int Crossed = 1000;

    /// <summary>The types of a union or of an interface a call asks for at most.</summary>
    private const int Fragments = 10;

    private readonly GraphQlAskedFields asked = new();

    /// <summary>What stands after the call of this operation: nothing for a value.</summary>
    internal string Of(GraphQlField operation) => types.Of(operation) is { } type && !type.IsLeaf() ? " {\n" + string.Join('\n', Asked(type)) + "\n  }" : string.Empty;

    /// <summary>The fragments the selection of this operation names, each after an empty line; none unless it gives one of several types.</summary>
    internal string FragmentsOf(GraphQlField operation) =>
        string.Concat(Alternatives(types.Of(operation)).Select(type => $"\n\nfragment {NameOf(type.Key)} on {type.Key} {{\n{string.Join('\n', type.Select(name => "  " + name))}\n}}"));

    private static string NameOf(string type) => type + "Fields";

    private static string Indent(GraphQlTrail trail) => new(' ', 4 + (2 * trail.Depth()));

    private List<string> Asked(GraphQlType type) => type.IsOneOfSeveral()
        ? [Indent(GraphQlTrail.From(null)) + TypeName, .. OwnLines(type), .. Alternatives(type).Select(fragment => Indent(GraphQlTrail.From(null)) + "..." + NameOf(fragment.Key))]
        : Deepest(type);

    private List<string> Deepest(GraphQlType type)
    {
        var lines = Enumerable.Range(0, Levels - 1).Select(less => ShortLines(type, Levels - less)).FirstOrDefault(found => found is not null) ?? OwnLines(type);
        return lines.Count == 0 ? [Indent(GraphQlTrail.From(null)) + TypeName] : lines;
    }

    /// <summary>The values of the type itself.</summary>
    private List<string> OwnLines(GraphQlType type) =>
        [.. asked.Of(type).Where(types.GivesLeaf).Select(field => Indent(GraphQlTrail.From(null)) + field.Name())];

    /// <summary>The lines down to so many levels; none when they are too many, or cross too many types.</summary>
    private List<string>? ShortLines(GraphQlType type, int levels)
    {
        var crossing = new ExampleAllowance(Crossed);
        var lines = Lines(type, new GraphQlOpening(types, levels), GraphQlTrail.From(type.Name()), crossing);
        return lines.Count > Comfortable || crossing.IsExceeded() ? null : lines;
    }

    private List<string> Lines(GraphQlType type, GraphQlOpening opening, GraphQlTrail trail, ExampleAllowance crossing) =>
        [.. asked.Of(type).SelectMany(field => types.GivesLeaf(field) ? [Indent(trail) + field.Name()] : Nested(field, opening, trail, crossing)).Take(Comfortable + 1)];

    private IEnumerable<string> Nested(GraphQlField field, GraphQlOpening opening, GraphQlTrail trail, ExampleAllowance crossing)
    {
        if (types.Of(field) is not { } type || !opening.Reaches(type, trail) || !crossing.Takes())
        {
            return [];
        }

        var inner = trail.Into(field, type);
        var lines = type.Kind() == GraphQlKind.Union ? [Indent(inner) + TypeName] : Lines(type, opening, inner, crossing);
        return lines.Count == 0 ? [] : [Indent(trail) + field.Name() + " {", .. lines, Indent(trail) + "}"];
    }

    /// <summary>
    /// The values to ask of each of the types this one stands for, by the name of the type: neither those asked of the type itself, nor one
    /// another type gives under the same name with another type, which a call may not ask together.
    /// </summary>
    private IEnumerable<IGrouping<string, string>> Alternatives(GraphQlType? type)
    {
        if (type is null || !type.IsOneOfSeveral())
        {
            return [];
        }

        var shared = asked.Of(type).Select(field => field.Name()).ToHashSet(StringComparer.Ordinal);
        var values = type.Names().Take(Fragments).Select(name => types.Named(name.Value)).OfType<GraphQlType>()
            .SelectMany(one => asked.Of(one).Where(field => types.GivesLeaf(field) && !shared.Contains(field.Name())).Select(field => (Type: one.Name(), Field: field)))
            .ToList();
        var first = values.DistinctBy(value => value.Field.Name()).ToDictionary(value => value.Field.Name(), value => value.Field.Type(), StringComparer.Ordinal);
        return values.Where(value => first[value.Field.Name()] == value.Field.Type()).GroupBy(value => value.Type, value => value.Field.Name());
    }
}
