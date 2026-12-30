using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>
/// The part of a schema one operation reads, unrolled as the schema of what is designed: at most that many levels of types and that
/// many parts. A type that holds itself is not entered again: a list of it is empty, a field that may be empty is, any other is left out and not asked.
/// </summary>
internal sealed class GraphQlWalk(GraphQlTypes types, int levels, int most)
{
    internal const string TypeName = "__typename";

    /// <summary>The place, in the document of the design, of the values of an enumeration: written once however many fields hold it.</summary>
    internal const string Enumerations = "#/components/schemas/";

    private readonly Stack<string> trail = new();
    private readonly List<string> fragments = [];

    /// <summary>The characters of a name that weigh as much as a part.</summary>
    private const int NameOfAPart = 50;

    /// <summary>The parts met.</summary>
    internal int Parts { get; private set; }

    /// <summary>Whether the operation holds more than is read of it: what was unrolled is not whole.</summary>
    internal bool Exceeded => Parts > most;

    /// <summary>The fragments the fields asked use, in the order they are used.</summary>
    internal string Fragments => string.Join(' ', fragments);

    /// <summary>What answers a field of this type, and what is asked of it: every field, in the order of the schema; none for a type that is never empty and is entered already, or too deep.</summary>
    internal (JsonObject Schema, string Asked)? Answer(GraphQlTypeName type)
    {
        Parts++;
        if (type.Item is { } item)
        {
            var element = Answer(item with { Required = true });
            return element is { } told
                ? (new JsonObject { ["type"] = "array", ["items"] = told.Schema }, told.Asked)
                : (new JsonObject { ["type"] = "array" }, "{ " + TypeName + " }");
        }

        if (!types.IsComposite(type.Name))
        {
            return (types.IsEnumeration(type.Name) || type.Required ? Leaf(type.Name, NoRule) : Nullable(Leaf(type.Name, NoRule)), string.Empty);
        }

        var named = types.Named(type.Name)!;
        var entered = GraphQlTypes.IsAbstract(named)
            ? types.Members(named).Where(member => !trail.Contains(member.Name)).Take(1).Select(member => Entered(member, true)).FirstOrDefault()
            : Entered(named, false);
        return entered ?? (type.Required || trail.Count == 0 ? null : (Nullable(new JsonObject { ["type"] = "object" }), "{ " + TypeName + " }"));
    }

    /// <summary>What is sent for an argument, or for a field of an input type; none when it holds itself, or is too deep: one the schema requires is then required without being described, which the design tells to complete.</summary>
    internal JsonObject? Sent(DescribedGraphQlField input)
    {
        var type = GraphQlTypeName.Of(input.Type);
        if (Sent(type, input.Rules) is not { } schema)
        {
            return null;
        }

        return input.Default is { } written && GraphQlDefault.Of(type, written) is { } value
            ? new JsonObject { ["allOf"] = new JsonArray(schema), ["example"] = value }
            : schema;
    }

    internal static bool IsRequired(DescribedGraphQlField input) => input.Type.EndsWith('!') && input.Default is null;

    private static readonly IReadOnlyDictionary<string, string> NoRule = new Dictionary<string, string>();

    private JsonObject Leaf(string name, IReadOnlyDictionary<string, string> rules) =>
        types.IsEnumeration(name) ? new JsonObject { ["$ref"] = Enumerations + name } : GraphQlTypes.Designed(name, rules);

    private (JsonObject Schema, string Asked)? Entered(DescribedGraphQlType type, bool named)
    {
        if (Exceeded || trail.Count == levels || trail.Contains(type.Name))
        {
            return null;
        }

        trail.Push(type.Name);
        Parts += type.Fields.Sum(field => field.Name.Length / NameOfAPart);
        var fields = type.Fields.Where(field => !field.Arguments.Any(IsRequired))
            .Select(field => (field.Name, Told: Answer(GraphQlTypeName.Of(field.Type))))
            .Where(field => field.Told is not null).Select(field => (field.Name, field.Told!.Value.Schema, Asked: Joined(field.Name, field.Told!.Value.Asked))).ToList();
        trail.Pop();
        var properties = new JsonObject(fields.Select(field => KeyValuePair.Create(field.Name, (JsonNode?)field.Schema)));
        var asked = "{ " + string.Join(' ', fields.Select(field => field.Asked)) + " }";
        if (named || fields.Count == 0)
        {
            properties.Insert(0, TypeName, new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(type.Name) });
            asked = fields.Count == 0 ? "{ " + TypeName + " }" : "{ " + TypeName + " ..." + Fragment(type.Name, asked) + " }";
        }

        // Every field is required, whatever the schema says: the answer of a mock is whole, or says what remains to complete.
        return (new JsonObject { ["type"] = "object", ["required"] = Names(properties.Select(property => property.Key)), ["properties"] = properties }, asked);
    }

    private JsonObject? Sent(GraphQlTypeName type, IReadOnlyDictionary<string, string> rules)
    {
        Parts++;
        if (type.Item is { } item)
        {
            var list = new JsonObject { ["type"] = "array" };
            if (Sent(item, NoRule) is { } element)
            {
                list["items"] = element;
                return list;
            }

            return type.Required ? list : null;
        }

        return types.IsComposite(type.Name) ? Entered(types.Named(type.Name)!) : Leaf(type.Name, rules);
    }

    private JsonObject? Entered(DescribedGraphQlType input)
    {
        if (Exceeded || trail.Count == levels || trail.Contains(input.Name))
        {
            return null;
        }

        trail.Push(input.Name);
        var one = input.Kind == DescribedGraphQlKind.OneOfInput;
        var fields = input.Fields.Select(field => (Field: field, Schema: Sent(field))).Where(field => field.Schema is not null).Take(one ? 1 : int.MaxValue).ToList();
        trail.Pop();
        if (one && fields.Count == 0)
        {
            return null;
        }

        return new JsonObject
        {
            ["type"] = "object",
            ["required"] = Names(one ? fields.Select(field => field.Field.Name) : input.Fields.Where(IsRequired).Select(field => field.Name)),
            ["properties"] = new JsonObject(fields.Select(field => KeyValuePair.Create(field.Field.Name, (JsonNode?)field.Schema))),
        };
    }

    private string Fragment(string type, string asked)
    {
        var name = type + "_" + (fragments.Count + 1);
        fragments.Add("fragment " + name + " on " + type + " " + asked);
        return name;
    }

    private static string Joined(string name, string asked) => asked.Length == 0 ? name : name + " " + asked;

    private static JsonObject Nullable(JsonObject schema)
    {
        schema["type"] = new JsonArray(schema["type"]!.DeepClone(), "null");
        return schema;
    }

    internal static JsonArray Names(IEnumerable<string> names) => new([.. names.Select(name => (JsonNode)name)]);
}
