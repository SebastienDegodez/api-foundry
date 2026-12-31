using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>
/// The types of a GraphQL schema by their name, and its scalars as JSON Schema: the five of GraphQL, those whose usual name says a
/// format or a number, and any other, of which the schema says nothing, as a text. The rules a schema gives a value
/// (<c>@constraint</c>) are the only bounds: none is invented.
/// </summary>
internal sealed class GraphQlTypes(ContractGraphQl schema)
{
    private const string Text = "string";

    /// <summary>The scalars Microcks compares when they are arguments.</summary>
    private static readonly Dictionary<string, string> BuiltIn = new(StringComparer.Ordinal)
    {
        ["String"] = Text,
        ["ID"] = Text,
        ["Int"] = "integer",
        ["Float"] = "number",
        ["Boolean"] = "boolean",
    };

    private static readonly Dictionary<string, string> Formats = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Date"] = "date",
        ["LocalDate"] = "date",
        ["DateTime"] = "date-time",
        ["Timestamp"] = "date-time",
        ["Instant"] = "date-time",
        ["UUID"] = "uuid",
        ["GUID"] = "uuid",
        ["Email"] = "email",
        ["EmailAddress"] = "email",
        ["URL"] = "uri",
        ["URI"] = "uri",
    };

    private static readonly Dictionary<string, string> Numbers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Long"] = "integer",
        ["BigInt"] = "integer",
        ["BigInteger"] = "integer",
        ["Short"] = "integer",
        ["Byte"] = "integer",
        ["PositiveInt"] = "integer",
        ["NonNegativeInt"] = "integer",
        ["Decimal"] = "number",
        ["BigDecimal"] = "number",
        ["Double"] = "number",
    };

    /// <summary>The keyword of JSON Schema each rule of <c>@constraint</c> is.</summary>
    private static readonly Dictionary<string, string> Rules = new(StringComparer.Ordinal)
    {
        ["min"] = "minimum",
        ["max"] = "maximum",
        ["exclusiveMin"] = "exclusiveMinimum",
        ["exclusiveMax"] = "exclusiveMaximum",
        ["multipleOf"] = "multipleOf",
        ["minLength"] = "minLength",
        ["maxLength"] = "maxLength",
        ["pattern"] = "pattern",
        ["format"] = "format",
    };

    private readonly Dictionary<string, DescribedGraphQlType> types = schema.Types.ToDictionary(type => type.Name, StringComparer.Ordinal);

    internal DescribedGraphQlType? Named(string name) => types.GetValueOrDefault(name);

    internal bool IsEnumeration(string name) => Named(name)?.Kind == DescribedGraphQlKind.Enumeration;

    /// <summary>Whether a type holds fields, or stands for types that do.</summary>
    internal bool IsComposite(string name) => Named(name)?.Kind is not (null or DescribedGraphQlKind.Scalar or DescribedGraphQlKind.Enumeration);

    /// <summary>The object types a union or an interface stands for, in the order of the schema.</summary>
    internal IEnumerable<DescribedGraphQlType> Members(DescribedGraphQlType shared) =>
        shared.Names.Select(member => Named(member.Name)).OfType<DescribedGraphQlType>().Where(member => member.Kind == DescribedGraphQlKind.Output);

    internal static bool IsAbstract(DescribedGraphQlType type) => type.Kind is DescribedGraphQlKind.Union or DescribedGraphQlKind.Interface;

    /// <summary>Whether Microcks compares the values of such an argument: a scalar of GraphQL alone, no list, no enumeration, no scalar of the schema.</summary>
    internal static bool IsCompared(GraphQlTypeName type) => !type.IsList && BuiltIn.ContainsKey(type.Name);

    /// <summary>What a value of this scalar is designed as.</summary>
    internal static JsonObject Designed(string scalar, IReadOnlyDictionary<string, string> rules)
    {
        var schema = new JsonObject { ["type"] = BuiltIn.GetValueOrDefault(scalar) ?? Numbers.GetValueOrDefault(scalar) ?? Text };
        if (Formats.TryGetValue(scalar, out var format))
        {
            schema["format"] = format;
        }

        return Ruled(schema, rules);
    }

    /// <summary>What a value of this scalar is held against: nothing for one the schema alone names, as it does not say what it holds.</summary>
    internal static JsonObject Checked(string scalar, bool required, IReadOnlyDictionary<string, string> rules)
    {
        if (!BuiltIn.TryGetValue(scalar, out var type))
        {
            return Ruled([], rules);
        }

        JsonNode[] accepted = [type, .. scalar == "ID" ? ["integer"] : Array.Empty<JsonNode>(), .. required ? [] : new JsonNode[] { "null" }];
        var schema = new JsonObject { ["type"] = accepted.Length == 1 ? type : new JsonArray(accepted) };
        if (scalar == "Int")
        {
            (schema["minimum"], schema["maximum"]) = (int.MinValue, int.MaxValue);
        }

        return Ruled(schema, rules);
    }

    private static JsonObject Ruled(JsonObject schema, IReadOnlyDictionary<string, string> rules)
    {
        foreach (var (rule, keyword) in Rules)
        {
            if (rules.TryGetValue(rule, out var written) && GraphQlSchemaDescriptions.Json(written) is { } value)
            {
                schema[keyword] = value;
            }
        }

        return schema;
    }
}
