using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>
/// The types of a schema as the components a call and its answer are held against: each once where it may be null and once where it may
/// not. A field of an answer that is never null is required when it is a scalar: a type that holds itself is cut somewhere, and
/// one that takes a required argument is not asked.
/// </summary>
internal sealed class GraphQlComponents(GraphQlTypes types)
{
    private const string Place = "#/components/schemas/";

    private readonly Dictionary<string, JsonObject?> written = new(StringComparer.Ordinal);
    private readonly Queue<(string Component, DescribedGraphQlType Type, bool Required)> awaited = new();

    /// <summary>The component of each type the schemas given refer to, those they lead to included.</summary>
    internal JsonObject Complete()
    {
        while (awaited.TryDequeue(out var next))
        {
            written[next.Component] = Component(next.Type, next.Required);
        }

        return new JsonObject(written.Select(component => KeyValuePair.Create(component.Key, (JsonNode?)component.Value)));
    }

    /// <summary>What a value of this type is held against, with the rules the schema gives it.</summary>
    internal JsonObject Of(GraphQlTypeName type, IReadOnlyDictionary<string, string>? rules = null)
    {
        if (type.Item is { } item)
        {
            return new JsonObject { ["type"] = Kind("array", type.Required), ["items"] = Of(item) };
        }

        return types.IsComposite(type.Name) || types.IsEnumeration(type.Name)
            ? Reference(types.Named(type.Name)!, type.Required)
            : GraphQlTypes.Checked(type.Name, type.Required, rules ?? new Dictionary<string, string>());
    }

    /// <summary>The arguments, or the fields of an input type: no other, and those the schema requires.</summary>
    internal JsonObject Sent(IReadOnlyList<DescribedGraphQlField> inputs, bool required = true) => new()
    {
        ["type"] = Kind("object", required),
        ["required"] = GraphQlWalk.Names(inputs.Where(GraphQlWalk.IsRequired).Select(input => input.Name)),
        ["properties"] = new JsonObject(inputs.Select(input => KeyValuePair.Create(input.Name, (JsonNode?)Of(GraphQlTypeName.Of(input.Type), input.Rules)))),
        ["additionalProperties"] = false,
    };

    private JsonObject Reference(DescribedGraphQlType type, bool required)
    {
        var name = (required ? "T_" : "N_") + type.Name;
        if (written.TryAdd(name, null))
        {
            awaited.Enqueue((name, type, required));
        }

        return new JsonObject { ["$ref"] = Place + name };
    }

    private JsonObject Component(DescribedGraphQlType type, bool required) => type.Kind switch
    {
        DescribedGraphQlKind.Enumeration => new JsonObject
        {
            ["type"] = Kind("string", required),
            ["enum"] = new JsonArray([.. type.Names.Select(value => (JsonNode?)value.Name), .. required ? [] : new JsonNode?[] { null }]),
        },
        DescribedGraphQlKind.Input => Sent(type.Fields, required),
        DescribedGraphQlKind.OneOfInput => One(type.Fields, required),
        DescribedGraphQlKind.Output => Answer(type, required, false),
        _ => new JsonObject { ["oneOf"] = new JsonArray([.. types.Members(type).Select(member => Answer(member, true, true)), .. required ? [] : new JsonNode[] { new JsonObject { ["type"] = "null" } }]) },
    };

    private JsonObject One(IReadOnlyList<DescribedGraphQlField> inputs, bool required)
    {
        var one = Sent(inputs, required);
        (one["minProperties"], one["maxProperties"]) = (1, 1);
        return one;
    }

    private JsonObject Answer(DescribedGraphQlType type, bool required, bool named)
    {
        var properties = new JsonObject(type.Fields.Select(field => KeyValuePair.Create(field.Name, (JsonNode?)Of(GraphQlTypeName.Of(field.Type)))))
        {
            [GraphQlWalk.TypeName] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(type.Name) },
        };
        return new JsonObject
        {
            ["type"] = Kind("object", required),
            ["required"] = GraphQlWalk.Names([.. type.Fields.Where(IsAlwaysGiven).Select(field => field.Name), .. named ? [GraphQlWalk.TypeName] : Array.Empty<string>()]),
            ["properties"] = properties,
            ["additionalProperties"] = false,
        };
    }

    private bool IsAlwaysGiven(DescribedGraphQlField field) =>
        GraphQlTypeName.Of(field.Type) is { Required: true, IsList: false } type && !types.IsComposite(type.Name) && !field.Arguments.Any(GraphQlWalk.IsRequired);

    private static JsonNode Kind(string type, bool required) => required ? type : new JsonArray(type, "null");
}
