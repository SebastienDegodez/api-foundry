namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// The schema of a GraphQL API (FR-101, FR-103), published by Contract governance as plain records: the types a call starts from, and each
/// type it declares, once, its extensions merged.
/// </summary>
public sealed record ContractGraphQl(IReadOnlyList<DescribedGraphQlRoot> Roots, IReadOnlyList<DescribedGraphQlType> Types);

/// <summary>What a call of a GraphQL API does.</summary>
public enum GraphQlVerb
{
    Query,
    Mutation,
    Subscription,
}

/// <summary>The type whose fields are the queries, the modifications or the subscriptions, whatever the schema names it.</summary>
public sealed record DescribedGraphQlRoot(GraphQlVerb Verb, string Type);

/// <summary>The kind of a type of a GraphQL schema.</summary>
public enum DescribedGraphQlKind
{
    Scalar,
    Enumeration,
    Output,
    Interface,
    Union,
    Input,

    /// <summary>An input type of which exactly one field is given (<c>@oneOf</c>).</summary>
    OneOfInput,
}

/// <summary>A type of a GraphQL schema: its fields, and the names it stands for, the values of an enumeration or the object types of a union or of an interface.</summary>
public sealed record DescribedGraphQlType(string Name, DescribedGraphQlKind Kind)
{
    /// <summary>What the schema says of it, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    public IReadOnlyList<DescribedGraphQlField> Fields { get; init; } = [];

    public IReadOnlyList<DescribedGraphQlName> Names { get; init; } = [];

    /// <summary>The interfaces an object type or an interface implements, declared or not.</summary>
    public IReadOnlyList<string> Interfaces { get; init; } = [];
}

/// <summary>A value of an enumeration or an object type, and why it is deprecated, none unless it is.</summary>
public sealed record DescribedGraphQlName(string Name, string? Deprecation)
{
    /// <summary>What the schema says of a value of an enumeration, as written; none when it says nothing, and for an object type.</summary>
    public string? Description { get; init; }
}

/// <summary>A field of a type, or an argument of a field: its name and its type, as the schema writes it (<c>[Film!]!</c>).</summary>
public sealed record DescribedGraphQlField(string Name, string Type)
{
    /// <summary>What the schema says of it, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>Why it is deprecated, as written, empty when the schema gives no reason; none unless it is.</summary>
    public string? Deprecation { get; init; }

    /// <summary>Its default value as GraphQL writes it, its texts as JSON does; none when the schema gives none.</summary>
    public string? Default { get; init; }

    /// <summary>The default value as it is kept and shown, a long one cut.</summary>
    public string? ShownDefault { get; init; }

    /// <summary>The rules of the directive <c>@constraint</c> on an argument or on a field of an input type, by name, as GraphQL writes them (<c>min</c>, <c>pattern</c>); none for any other field.</summary>
    public IReadOnlyDictionary<string, string> Rules { get; init; } = System.Collections.Immutable.ImmutableDictionary<string, string>.Empty;

    /// <summary>The arguments it takes; none for an argument.</summary>
    public IReadOnlyList<DescribedGraphQlField> Arguments { get; init; } = [];
}
