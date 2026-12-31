using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The types crossed from the one a person reads down to a field, and how that field is named from it (<c>director.</c>): a type already
/// crossed is not opened again, which keeps the reading of a type that holds itself finite.
/// </summary>
public sealed record GraphQlTrail(ValueList<string> Crossed, string Prefix)
{
    /// <summary>The fields of this type, or the arguments of an operation when it names none.</summary>
    public static GraphQlTrail From(string? type) => new(type is null ? [] : [type], string.Empty);

    /// <summary>The name of this field from the start (<c>director.name</c>).</summary>
    public string NameOf(GraphQlField field) => Prefix + field.Name();

    /// <summary>How many fields were opened down to here: none for the fields of the type a person reads.</summary>
    public int Depth() => Prefix.Count(sign => sign == '.');

    /// <summary>The type whose fields these are; none for the arguments of an operation.</summary>
    public string? Holder() => Crossed.Count == 0 ? null : Crossed[^1];

    public bool HasCrossed(GraphQlType type) => Crossed.Contains(type.Name());

    /// <summary>The trail of the fields of this type, which this field gives; those of a list are the ones of an item (<c>reviews[].stars</c>).</summary>
    public GraphQlTrail Into(GraphQlField field, GraphQlType type) =>
        new([.. Crossed, type.Name()], NameOf(field) + (field.Type().IsList() ? "[]." : "."));
}
