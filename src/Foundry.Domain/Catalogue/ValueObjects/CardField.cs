using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A place of the card of an agent and what is declared there.</summary>
internal sealed record CardField(CardPlace Place, CardValue Value)
{
    /// <summary>The field of this name; the last one when the object repeats it, as JSON readers do.</summary>
    internal CardField Field(string name) => new(Place.Field(name), Members().LastOrDefault(member => member.Name == name)?.Value ?? CardValue.Other);

    /// <summary>The elements of a list, in their order; none of anything else.</summary>
    internal IReadOnlyList<CardField> Elements() => Value is CardValue.Items list
        ? [.. list.Values.Select((value, index) => new CardField(Place.Element(index), value))]
        : [];

    /// <summary>The fields of an object, each with its name, the last one when the object repeats it; none of anything else.</summary>
    internal IReadOnlyList<(string Name, CardField Field)> Fields() =>
        [.. Members().Reverse().DistinctBy(member => member.Name).Reverse().Select(member => (member.Name, new CardField(Place.Field(member.Name), member.Value)))];

    /// <summary>The text declared there; empty when it is none.</summary>
    internal string Text() => Value is CardValue.Text text ? text.Written : string.Empty;

    internal bool IsObject() => Value is CardValue.Members;

    internal bool IsList() => Value is CardValue.Items;

    internal bool IsDeclared() => Value != CardValue.Other;

    internal CardFault Expects(CardExpectation expected) => new(Place.Written(), expected);

    private ValueList<CardMember> Members() => Value is CardValue.Members declared ? declared.Fields : [];
}

/// <summary>
/// Where a field is in the card, as its team finds it in the file: <c>skills[0].name</c>, empty for the whole card. It is written only when a
/// fault tells it: a card may hold thousands of fields under a name as long as the file.
/// </summary>
internal sealed record CardPlace(CardPlace? Holder, string Step)
{
    internal static readonly CardPlace Whole = new(null, string.Empty);

    internal CardPlace Field(string name) => new(this, Holder is null ? name : "." + name);

    internal CardPlace Element(int index) => new(this, "[" + index.ToString(CultureInfo.InvariantCulture) + "]");

    internal string Written() => Holder?.Written() + Step;
}
