namespace Foundry.Domain.Design;

/// <summary>
/// The field a divergence is about: its location and its names, <c>customer</c>, <c>email</c> in a body,
/// <c>x-request-id</c> among headers, none for a status.
/// </summary>
public sealed record DivergenceField(DivergenceLocation Location, FieldPath Names)
{
    /// <summary>The field as written: <c>customer.email</c>, empty for a status.</summary>
    public string Path() => Names.Text();

    /// <summary>The object that holds a body field: the body itself for one at its root.</summary>
    internal FieldPath Parent() => Names.IsRoot() ? Names : new FieldPath([.. Names.Names.Take(Names.Names.Count - 1)]);
}
