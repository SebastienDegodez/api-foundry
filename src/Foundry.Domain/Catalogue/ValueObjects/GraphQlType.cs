using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A type of a GraphQL schema.</summary>
public sealed record GraphQlType(GraphQlTypeHead Head, GraphQlTypeBody Body)
{
    public string Name() => Head.Name;

    public GraphQlKind Kind() => Head.Nature.Kind;

    public string? Description() => Head.Nature.Description;

    public ValueList<GraphQlField> Fields() => Body.Fields;

    public ValueList<GraphQlName> Names() => Body.Names;

    /// <summary>Whether it is a value, without field: a scalar or an enumeration.</summary>
    public bool IsLeaf() => Kind() is GraphQlKind.Scalar or GraphQlKind.Enum;

    /// <summary>Whether what is received is one of several object types: a union or an interface.</summary>
    public bool IsOneOfSeveral() => Kind() is GraphQlKind.Union or GraphQlKind.Interface;

    /// <summary>Whether its fields are read where a field gives it; those of a union or of an interface are read on their own, once chosen.</summary>
    public bool IsReadInPlace() => Kind() is GraphQlKind.Output or GraphQlKind.Input or GraphQlKind.OneOfInput;

    /// <summary>The types to choose among to read it: itself unless it is a union, then the object types it stands for.</summary>
    public IEnumerable<string> Readable()
    {
        IEnumerable<string> own = Kind() == GraphQlKind.Union ? [] : [Name()];
        return IsOneOfSeveral() ? own.Concat(Names().Select(name => name.Value)) : own;
    }
}
