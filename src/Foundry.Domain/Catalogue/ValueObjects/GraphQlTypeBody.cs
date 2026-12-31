using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a GraphQL type holds: its fields, and the names it stands for, the values of an enumeration or the object types of a union or of
/// an interface, each deprecated or not.
/// </summary>
public sealed record GraphQlTypeBody(ValueList<GraphQlField> Fields, ValueList<GraphQlName> Names)
{
    public static GraphQlTypeBody Empty { get; } = new([], []);
}
