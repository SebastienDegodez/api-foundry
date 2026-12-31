using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A field of a GraphQL type, or an argument: its name, its type, the arguments it takes and what the schema says of it.</summary>
public sealed record GraphQlField(GraphQlSlot Slot, GraphQlFieldDetail Detail)
{
    /// <summary>A field without argument, of which the schema says nothing.</summary>
    public static GraphQlField Of(string name, string type) => new(new(name, new(type)), new([], GraphQlMeaning.None));

    public string Name() => Slot.Name;

    public GraphQlTypeReference Type() => Slot.Type;

    public ValueList<GraphQlField> Arguments() => Detail.Arguments;

    public GraphQlMeaning Meaning() => Detail.Meaning;

    public bool IsDeprecated() => Meaning().Words.IsDeprecated();

    /// <summary>Whether whoever calls has to give it: never null, and without default value.</summary>
    public bool HasToBeGiven() => Type().IsRequired() && Meaning().Default is null;

    /// <summary>Whether it is asked for by its name alone: none of its arguments has to be given.</summary>
    public bool IsAskedByItsName() => !Arguments().Any(argument => argument.HasToBeGiven());

    /// <summary>The argument as the schema writes it (<c>first: Int = 10</c>).</summary>
    public string Written() => Name() + ": " + Type().Value + (Meaning().Default is { } value ? " = " + value : string.Empty);
}
