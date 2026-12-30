using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The schema of a GraphQL API as the catalogue keeps it: whether Foundry could read it, the types a call starts from, and each type it
/// declares, once, so that what is kept never grows beyond the schema whatever refers to whatever. The shape is the one stored: its
/// property names and their order are the stored JSON, which must not change.
/// </summary>
public sealed record CatalogueGraphQl(bool Readable, IReadOnlyList<CatalogueGraphQlRoot> Roots, IReadOnlyList<CatalogueGraphQlType> Types)
{
    /// <summary>Microcks holds no schema of the API, or one Foundry cannot read.</summary>
    public static CatalogueGraphQl Unreadable { get; } = new(false, [], []);

    /// <summary>The mock of each operation, whether the schema was read or not; none when it was kept before the examples were, or when Microcks told nothing of them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatalogueGraphQlMock>? Mocks { get; init; }

    /// <summary>The schema of the domain; a type of a kind Foundry does not know, kept by a later version, is left out.</summary>
    internal GraphQlSchema ToSchema() => new(
        [.. Roots.Select(root => new GraphQlRoot(root.Verb, root.Type))],
        new GraphQlTypes(Types.Select(type => type.ToType()).OfType<GraphQlType>()));
}

/// <summary>The type whose fields are the queries, the modifications or the subscriptions: its verb as Microcks writes it (<c>QUERY</c>), and its name.</summary>
public sealed record CatalogueGraphQlRoot(string Verb, string Type);

/// <summary>
/// A type of a GraphQL schema: its name, its kind (<c>scalar</c>, <c>enum</c>, <c>object</c>, <c>interface</c>, <c>union</c>, <c>input</c>,
/// <c>oneOfInput</c>), its fields and the names it stands for, each none when it has none.
/// </summary>
public sealed record CatalogueGraphQlType(string Name, string Kind)
{
    /// <summary>The kinds as they are kept.</summary>
    internal static readonly IReadOnlyDictionary<string, GraphQlKind> Kinds = new Dictionary<string, GraphQlKind>(StringComparer.Ordinal)
    {
        ["scalar"] = GraphQlKind.Scalar,
        ["enum"] = GraphQlKind.Enum,
        ["object"] = GraphQlKind.Output,
        ["interface"] = GraphQlKind.Interface,
        ["union"] = GraphQlKind.Union,
        ["input"] = GraphQlKind.Input,
        ["oneOfInput"] = GraphQlKind.OneOfInput,
    };

    /// <summary>What the schema says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatalogueGraphQlField>? Fields { get; init; }

    /// <summary>The values of an enumeration, or the object types of a union or of an interface.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatalogueGraphQlName>? Names { get; init; }

    internal GraphQlType? ToType() => Kinds.TryGetValue(Kind, out var kind)
        ? new GraphQlType(new(Name, new GraphQlNature(kind, Description)), new([.. (Fields ?? []).Select(field => field.ToField())], [.. (Names ?? []).Select(name => new GraphQlName(name.Name, new(name.Description, name.Deprecation)))]))
        : null;
}

/// <summary>A value of an enumeration or an object type.</summary>
public sealed record CatalogueGraphQlName(string Name)
{
    /// <summary>Why it is deprecated, empty when the schema gives no reason; none unless it is.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Deprecation { get; init; }

    /// <summary>What the schema says of a value of an enumeration, as written; none when it says nothing, or when it was kept before this was read.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }
}

/// <summary>A field of a type or an argument: its name and its type, as the schema writes it (<c>[Film!]!</c>).</summary>
public sealed record CatalogueGraphQlField(string Name, string Type)
{
    /// <summary>What the schema says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>Why it is deprecated, empty when the schema gives no reason; none unless it is.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Deprecation { get; init; }

    /// <summary>Its default value as GraphQL writes it; none when the schema gives none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Default { get; init; }

    /// <summary>The arguments it takes; none when it takes none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatalogueGraphQlField>? Arguments { get; init; }

    internal GraphQlField ToField() =>
        new(new(Name, new(Type)), new([.. (Arguments ?? []).Select(argument => argument.ToField())], new(Default, new(Description, Deprecation))));
}
