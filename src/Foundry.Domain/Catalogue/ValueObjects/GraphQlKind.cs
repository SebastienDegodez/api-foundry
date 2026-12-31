namespace Foundry.Domain.Catalogue;

/// <summary>The kind of a GraphQL type.</summary>
public enum GraphQlKind
{
    /// <summary>A value: one of the five every schema knows, or one the schema declares.</summary>
    Scalar,

    /// <summary>One of the names it lists.</summary>
    Enum,

    /// <summary>Fields to receive: an object type.</summary>
    Output,

    /// <summary>Fields several object types share.</summary>
    Interface,

    /// <summary>One of several object types.</summary>
    Union,

    /// <summary>Fields to send.</summary>
    Input,

    /// <summary>Fields of which exactly one is sent (<c>@oneOf</c>).</summary>
    OneOfInput,
}
