using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the shape of a GraphQL schema: each query, mutation and subscription, then each type they lead to, once for what the
/// client sends and once for what it reads, never unrolled in each operation: a schema of types that hold one another is read in time
/// proportional to its text. A type no operation leads to is not read; one the schema names without declaring it is a fact of its own.
/// </summary>
internal sealed class GraphQlShapeWalk
{
    private static readonly HashSet<string> BuiltIn = ["Int", "Float", "String", "Boolean", "ID"];

    private readonly ContractGraphQl schema;
    private readonly ShapeSheet facts;
    private readonly Dictionary<string, DescribedGraphQlType> types;
    private readonly ILookup<string, string> interfaces;
    private readonly HashSet<TypeInUse> met = [];
    private readonly Queue<TypeInUse> next = new();

    internal GraphQlShapeWalk(ContractGraphQl schema, ShapeSheet facts)
    {
        this.schema = schema;
        this.facts = facts;
        // The fields of a root type are the operations: read as them, never once more as those of a type.
        met.UnionWith(schema.Roots.Select(root => new TypeInUse(root.Type, false)));
        types = schema.Types.ToDictionary(type => type.Name, StringComparer.Ordinal);
        interfaces = schema.Types.Where(type => type.Kind == DescribedGraphQlKind.Interface)
            .SelectMany(shared => shared.Names.Select(holder => (Holder: holder.Name, Shared: shared.Name)))
            .ToLookup(held => held.Holder, held => held.Shared, StringComparer.Ordinal);
    }

    internal IReadOnlyList<ShapeFact> Facts()
    {
        foreach (var root in schema.Roots)
        {
            foreach (var operation in types.GetValueOrDefault(root.Type)?.Fields ?? [])
            {
                Operation(FactPlace.Of(new OperationKey(root.Verb.ToString().ToUpperInvariant() + " " + operation.Name)), operation);
            }
        }

        while (next.TryDequeue(out var used))
        {
            Type(used);
        }

        return facts.Facts;
    }

    private void Operation(FactPlace place, DescribedGraphQlField operation)
    {
        facts.Add(place, FacetKind.Operation);
        Deprecation(place, operation.Deprecation);
        Value(place.Read(), operation.Type, sent: false);
        Arguments(place.Sent(), operation);
    }

    private void Type(TypeInUse used)
    {
        var place = FactPlace.OfType(used.Name);
        place = used.Sent ? place.Sent() : place.Read();
        if (!types.TryGetValue(used.Name, out var type))
        {
            facts.Add(place, FacetKind.Undeclared);
            return;
        }

        facts.Add(new ShapeFact(place, new Facet(FacetKind.Nature, Nature(type.Kind))));
        if (type.Kind is DescribedGraphQlKind.OneOfInput)
        {
            facts.Add(place, FacetKind.OnlyOne);
        }

        foreach (var shared in interfaces[type.Name])
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Implements, shared)));
        }

        foreach (var name in type.Names)
        {
            Name(place, type.Kind, name);
        }

        foreach (var field in type.Fields)
        {
            Field(place.Then(field.Name), field, used.Sent);
        }
    }

    /// <summary>A value of an enumeration, or an object type a union or an interface may stand for.</summary>
    private void Name(FactPlace type, DescribedGraphQlKind kind, DescribedGraphQlName name)
    {
        if (kind is DescribedGraphQlKind.Enumeration)
        {
            facts.Add(new ShapeFact(type.Then(name.Name), new Facet(FacetKind.EnumValue, name.Name)));
            Deprecation(type.Then(name.Name), name.Deprecation, name.Name);
            return;
        }

        var member = type.Alternative("oneOf", name.Name);
        facts.Add(new ShapeFact(member, new Facet(FacetKind.Member, name.Name)));
        Use(member, name.Name, sent: false);
    }

    private void Field(FactPlace place, DescribedGraphQlField field, bool sent)
    {
        facts.Add(place, FacetKind.Property);
        if (sent)
        {
            Sent(place, field);
            return;
        }

        Deprecation(place, field.Deprecation);
        Value(place, field.Type, sent: false);
        Arguments(place, field);
    }

    private void Arguments(FactPlace place, DescribedGraphQlField field)
    {
        foreach (var argument in field.Arguments)
        {
            facts.Add(place.Argument(argument.Name), FacetKind.Parameter);
            Sent(place.Argument(argument.Name), argument);
        }
    }

    /// <summary>What a client sends: required when it may be neither null nor left out.</summary>
    private void Sent(FactPlace place, DescribedGraphQlField field)
    {
        if (field.Default is { } value)
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Default, GraphQlSchemaDescriptions.WithoutOrder(value))));
        }
        else if (field.Type.EndsWith('!'))
        {
            facts.Add(place, FacetKind.Required);
        }

        Deprecation(place, field.Deprecation);
        Value(place, field.Type, sent: true);
    }

    private void Deprecation(FactPlace place, string? deprecation, string value = "")
    {
        if (deprecation is not null)
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Deprecated, value)));
        }
    }

    /// <summary>The type of a value (<c>[Film]</c>), whether it may be null, and whether its items may.</summary>
    private void Value(FactPlace place, string written, bool sent)
    {
        facts.Add(new ShapeFact(place, new Facet(FacetKind.Type, written.Replace("!", string.Empty, StringComparison.Ordinal))));
        var (at, type) = (place, written);
        while (NullableOf(at, type) is ['[', .., ']'] list)
        {
            (at, type) = (at.Then("[]"), list[1..^1]);
        }

        Use(place, type.TrimEnd('!'), sent);
    }

    /// <summary>The type without its <c>!</c>, a fact of its own.</summary>
    private string NullableOf(FactPlace place, string type)
    {
        if (!type.EndsWith('!'))
        {
            return type;
        }

        facts.Add(place, FacetKind.NonNull);
        return type[..^1];
    }

    /// <summary>What is at this place names this type, read once wherever it is named.</summary>
    private void Use(FactPlace place, string name, bool sent)
    {
        if (BuiltIn.Contains(name))
        {
            return;
        }

        facts.Add(new ShapeFact(place, new Facet(FacetKind.Named, name)));
        if (met.Add(new TypeInUse(name, sent)))
        {
            next.Enqueue(new TypeInUse(name, sent));
        }
    }

    private static string Nature(DescribedGraphQlKind kind) => kind switch
    {
        DescribedGraphQlKind.Scalar => "scalar",
        DescribedGraphQlKind.Enumeration => "enum",
        DescribedGraphQlKind.Output => "object",
        DescribedGraphQlKind.Interface => "interface",
        DescribedGraphQlKind.Union => "union",
        _ => "input",
    };

    /// <summary>A type, sent by the client or read by it.</summary>
    private sealed record TypeInUse(string Name, bool Sent);
}
